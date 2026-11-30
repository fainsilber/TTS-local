namespace TtsHotkey;

/// <summary>Tray icon + hotkeys. Copy text (Ctrl+C), press the speak hotkey, listen.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private readonly TtsOptions _options;
    private readonly NotifyIcon _tray;
    private readonly HotkeyWindow _hotkeys = new();
    private readonly Speaker _speaker;

    public TrayApp(TtsOptions options)
    {
        _options = options;
        _speaker = new Speaker(
            new HttpClient { BaseAddress = new Uri(options.BaseUrl), Timeout = Timeout.InfiniteTimeSpan },
            () => new NAudioSink());

        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Information,
            Text = "TTS Hotkey",
            Visible = true,
            ContextMenuStrip = BuildMenu(),
        };
        _tray.DoubleClick += (_, _) => SpeakClipboard();

        Register(options.SpeakHotkey, SpeakClipboard);
        Register(options.StopHotkey, _speaker.Stop);
    }

    private void Register(string hotkey, Action action)
    {
        try
        {
            if (!_hotkeys.Register(hotkey, action))
                Notify($"Hotkey {hotkey} is already used by another app. Change it in appsettings.json.", ToolTipIcon.Warning);
        }
        catch (FormatException ex)
        {
            Notify($"Invalid hotkey in appsettings.json: {ex.Message}", ToolTipIcon.Error);
        }
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add($"Speak clipboard ({_options.SpeakHotkey})", null, (_, _) => SpeakClipboard());
        menu.Items.Add($"Stop ({_options.StopHotkey})", null, (_, _) => _speaker.Stop());
        menu.Items.Add(new ToolStripSeparator());

        var voices = new ToolStripMenuItem("Voice");
        foreach (var v in _options.Voices.DefaultIfEmpty(_options.Voice).Distinct())
        {
            var item = new ToolStripMenuItem(v) { Checked = v == _options.Voice };
            item.Click += (_, _) =>
            {
                _options.Voice = v;
                foreach (ToolStripMenuItem i in voices.DropDownItems) i.Checked = i == item;
            };
            voices.DropDownItems.Add(item);
        }
        menu.Items.Add(voices);

        var speed = new ToolStripMenuItem("Speed");
        foreach (var s in new[] { 0.8, 1.0, 1.2, 1.4, 1.6 })
        {
            var item = new ToolStripMenuItem($"{s:0.0}x") { Checked = Math.Abs(s - _options.Speed) < 0.01 };
            item.Click += (_, _) =>
            {
                _options.Speed = s;
                foreach (ToolStripMenuItem i in speed.DropDownItems) i.Checked = i == item;
            };
            speed.DropDownItems.Add(item);
        }
        menu.Items.Add(speed);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        return menu;
    }

    private async void SpeakClipboard()
    {
        // Pressing speak while already speaking acts as stop
        if (_speaker.IsSpeaking) { _speaker.Stop(); return; }

        string text = Clipboard.ContainsText() ? TextCleaner.Clean(Clipboard.GetText()) : "";
        if (text.Length == 0) { Notify("Clipboard has no text. Copy something first (Ctrl+C).", ToolTipIcon.Info); return; }

        try
        {
            await _speaker.SpeakAsync(text, _options.Voice, _options.Speed);
        }
        catch (HttpRequestException ex)
        {
            Notify($"Can't reach Kokoro at {_options.BaseUrl}. Is it running? ({ex.Message})", ToolTipIcon.Error);
        }
    }

    private void Notify(string message, ToolTipIcon icon) =>
        _tray.ShowBalloonTip(4000, "TTS Hotkey", message, icon);

    protected override void ExitThreadCore()
    {
        _speaker.Dispose();
        _hotkeys.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        base.ExitThreadCore();
    }
}
