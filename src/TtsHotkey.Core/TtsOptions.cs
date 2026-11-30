namespace TtsHotkey;

public sealed class TtsOptions
{
    public string BaseUrl { get; set; } = "http://localhost:8880";
    public string Voice { get; set; } = "af_heart";
    public double Speed { get; set; } = 1.0;
    public string SpeakHotkey { get; set; } = "Ctrl+Alt+S";
    public string StopHotkey { get; set; } = "Ctrl+Alt+X";
    public List<string> Voices { get; set; } = new();
}
