using System.Net.Http.Json;

namespace TtsHotkey;

/// <summary>Streams raw PCM from Kokoro-FastAPI and hands it to an audio sink as it arrives.</summary>
public sealed class Speaker : IDisposable
{
    /// <summary>Kokoro-FastAPI "pcm" output format.</summary>
    public const int SampleRate = 24000, BitsPerSample = 16, Channels = 1;

    private static readonly TimeSpan PrebufferBeforePlay = TimeSpan.FromMilliseconds(200);

    private readonly HttpClient _http;
    private readonly Func<IAudioSink> _sinkFactory;
    private CancellationTokenSource? _cts;

    /// <param name="http">Client whose BaseAddress points at the Kokoro server, e.g. http://localhost:8880/.</param>
    /// <param name="sinkFactory">Creates a fresh sink for each utterance.</param>
    public Speaker(HttpClient http, Func<IAudioSink> sinkFactory)
    {
        _http = http;
        _sinkFactory = sinkFactory;
    }

    public bool IsSpeaking => _cts is { IsCancellationRequested: false };

    public async Task SpeakAsync(string text, string voice, double speed)
    {
        Stop();
        var cts = _cts = new CancellationTokenSource();
        var ct = cts.Token;

        using var sink = _sinkFactory();
        try
        {
            var request = new { model = "kokoro", input = text, voice, speed, response_format = "pcm", stream = true };
            using var msg = new HttpRequestMessage(HttpMethod.Post, "v1/audio/speech") { Content = JsonContent.Create(request) };
            using var response = await _http.SendAsync(msg, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            var chunk = new byte[8192];
            int read, pending = 0;
            bool started = false;
            while ((read = await stream.ReadAsync(chunk.AsMemory(pending), ct)) > 0)
            {
                int total = pending + read;
                int even = total & ~1; // keep 16-bit samples whole
                if (even > 0) sink.Write(chunk, 0, even);
                pending = total - even;
                if (pending > 0) chunk[0] = chunk[even];

                if (!started && sink.BufferedDuration >= PrebufferBeforePlay)
                {
                    sink.Play();
                    started = true;
                }
            }
            if (!started) sink.Play();

            await sink.WaitForDrainAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // stopped by user
        }
        finally
        {
            sink.Stop();
            if (ReferenceEquals(_cts, cts)) _cts = null;
            cts.Dispose();
        }
    }

    public void Stop()
    {
        try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
    }

    public void Dispose()
    {
        Stop();
        _http.Dispose();
    }
}
