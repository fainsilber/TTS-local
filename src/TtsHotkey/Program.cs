using Microsoft.Extensions.Configuration;

namespace TtsHotkey;

internal static class Program
{
    [STAThread] // Clipboard access requires STA
    private static void Main()
    {
        using var mutex = new Mutex(true, "TtsHotkey.SingleInstance", out bool isFirst);
        if (!isFirst) return;

        var options = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .Build()
            .GetSection("Tts")
            .Get<TtsOptions>() ?? new TtsOptions();

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp(options));
    }
}
