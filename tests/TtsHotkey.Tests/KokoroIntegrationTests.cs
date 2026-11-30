using System.Text.Json;

namespace TtsHotkey.Tests;

/// <summary>Runs only when KOKORO_URL is set, e.g. KOKORO_URL=http://localhost:8880 after `docker compose up -d`.</summary>
public sealed class KokoroFactAttribute : FactAttribute
{
    public static readonly string? Url = Environment.GetEnvironmentVariable("KOKORO_URL");

    public KokoroFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Url)) Skip = "Set KOKORO_URL to run integration tests against a live Kokoro-FastAPI server.";
    }
}

[Trait("Category", "Integration")]
public class KokoroIntegrationTests
{
    private static HttpClient Client() =>
        new() { BaseAddress = new Uri(KokoroFactAttribute.Url!), Timeout = TimeSpan.FromMinutes(5) };

    [KokoroFact]
    public async Task Default_voice_from_appsettings_exists_on_server()
    {
        using var http = Client();
        var json = await http.GetStringAsync("v1/audio/voices");

        using var doc = JsonDocument.Parse(json);
        // Older servers return ["af_heart", ...]; newer ones return [{ "id": "af_heart", ... }, ...].
        var voices = doc.RootElement.GetProperty("voices").EnumerateArray()
            .SelectMany(v => v.ValueKind == JsonValueKind.String
                ? new[] { v.GetString() }
                : v.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String).Select(p => p.Value.GetString()))
            .ToList();
        Assert.Contains(new TtsOptions().Voice, voices);
    }

    [KokoroFact]
    public async Task Speaker_streams_real_pcm_audio()
    {
        var sink = new FakeAudioSink();
        using var speaker = new Speaker(Client(), () => sink);

        await speaker.SpeakAsync(TextCleaner.Clean("Hello from the **integration** test. See https://example.com."), "af_heart", 1.0);

        Assert.True(sink.Played);
        Assert.All(sink.WriteSizes, n => Assert.True(n % 2 == 0));
        // A two-sentence utterance should be well over half a second of 24 kHz 16-bit mono audio.
        Assert.True(sink.BufferedDuration > TimeSpan.FromSeconds(0.5), $"only got {sink.BufferedDuration.TotalSeconds:0.00}s of audio");
        // And it should not be silence.
        Assert.Contains(sink.Data, b => b != 0);
    }
}
