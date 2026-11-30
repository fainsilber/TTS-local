using System.Net.Http.Json;
using NAudio.Wave;

namespace TtsHotkey;

/// <summary>Streams raw PCM from Kokoro-FastAPI and plays it as it arrives.</summary>
internal sealed class Speaker : IDisposable
{
    // Kokoro-FastAPI "pcm" output: 24 kHz, 16-bit, mono
    private static readonly WaveFormat Format = new(24000, 16, 1);

    private readonly HttpClient _http;
    private CancellationTokenSource? _cts;

    public Speaker(string baseUrl) =>
        _http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = Timeout.InfiniteTimeSpan };

    public bool IsSpeaking => _cts is { IsCancellationRequested: false };

    public async Task SpeakAsync(string text, string voice, double speed)
    {
        Stop();
        var cts = _cts = new CancellationTokenSource();
        var ct = cts.Token;

        var buffer = new BufferedWaveProvider(Format)
        {
            BufferDuration = TimeSpan.FromMinutes(30), // long docs: let the server run ahead
            DiscardOnBufferOverflow = false,
            ReadFully = true,
        };
        using var output = new WaveOutEvent();
        output.Init(buffer);

        try
        {
            var request = new { model = "kokoro", input = text, voice, speed, response_format = "pcm", stream = true };
            using var msg = new HttpRequestMessage(HttpMethod.Post, "/v1/audio/speech") { Content = JsonContent.Create(request) };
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
                buffer.AddSamples(chunk, 0, even);
                pending = total - even;
                if (pending > 0) chunk[0] = chunk[even];

                if (!started && buffer.BufferedDuration > TimeSpan.FromMilliseconds(200))
                {
                    output.Play();
                    started = true;
                }
            }
            if (!started) output.Play();

            // drain what is left
            while (buffer.BufferedBytes > 0 && !ct.IsCancellationRequested)
                await Task.Delay(50, ct);
        }
        catch (OperationCanceledException) { /* stopped by user */ }
        finally
        {
            output.Stop();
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
