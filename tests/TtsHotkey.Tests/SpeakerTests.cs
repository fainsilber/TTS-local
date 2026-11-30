using System.Net;
using System.Text.Json;

namespace TtsHotkey.Tests;

public class SpeakerTests
{
    private static (Speaker speaker, FakeAudioSink sink) Create(FakeHandler handler)
    {
        var sink = new FakeAudioSink();
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://kokoro.test:8880") };
        return (new Speaker(http, () => sink), sink);
    }

    [Fact]
    public async Task Sends_openai_compatible_streaming_pcm_request()
    {
        var handler = FakeHandler.Returning(new MemoryStream(new byte[4]));
        var (speaker, _) = Create(handler);

        await speaker.SpeakAsync("Hello world", "af_bella", 1.25);

        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("http://kokoro.test:8880/v1/audio/speech", handler.Request.RequestUri!.ToString());

        using var json = JsonDocument.Parse(handler.RequestBody!);
        var root = json.RootElement;
        Assert.Equal("kokoro", root.GetProperty("model").GetString());
        Assert.Equal("Hello world", root.GetProperty("input").GetString());
        Assert.Equal("af_bella", root.GetProperty("voice").GetString());
        Assert.Equal(1.25, root.GetProperty("speed").GetDouble());
        Assert.Equal("pcm", root.GetProperty("response_format").GetString());
        Assert.True(root.GetProperty("stream").GetBoolean());
    }

    [Fact]
    public async Task Odd_sized_network_chunks_are_written_as_whole_samples()
    {
        var audio = Enumerable.Range(0, 10_000).Select(i => (byte)i).ToArray();
        var handler = FakeHandler.Returning(new ChunkedStream(audio, 1, 3, 7, 4096, 5));
        var (speaker, sink) = Create(handler);

        await speaker.SpeakAsync("x", "af_heart", 1.0);

        Assert.All(sink.WriteSizes, n => Assert.True(n % 2 == 0, $"write of {n} bytes splits a sample"));
        Assert.Equal(audio, sink.Data);
    }

    [Fact]
    public async Task Plays_and_cleans_up_even_for_short_audio()
    {
        var (speaker, sink) = Create(FakeHandler.Returning(new MemoryStream(new byte[100])));

        await speaker.SpeakAsync("Hi", "af_heart", 1.0);

        Assert.True(sink.Played);
        Assert.True(sink.Stopped);
        Assert.True(sink.Disposed);
        Assert.False(speaker.IsSpeaking);
    }

    [Fact]
    public async Task Stop_cancels_an_in_flight_utterance()
    {
        var body = new HangingStream();
        var (speaker, sink) = Create(FakeHandler.Returning(body));

        var speaking = speaker.SpeakAsync("A long document", "af_heart", 1.0);
        await body.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(speaker.IsSpeaking);

        speaker.Stop();
        await speaking.WaitAsync(TimeSpan.FromSeconds(5)); // completes without throwing

        Assert.False(speaker.IsSpeaking);
        Assert.True(sink.Stopped);
    }

    [Fact]
    public async Task Server_error_surfaces_as_HttpRequestException()
    {
        var (speaker, sink) = Create(FakeHandler.Returning(new MemoryStream(), HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<HttpRequestException>(() => speaker.SpeakAsync("x", "af_heart", 1.0));
        Assert.False(sink.Played);
        Assert.False(speaker.IsSpeaking);
    }
}
