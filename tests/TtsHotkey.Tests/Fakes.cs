using System.Net;

namespace TtsHotkey.Tests;

/// <summary>Records everything written; "plays" instantly.</summary>
internal sealed class FakeAudioSink : IAudioSink
{
    private readonly MemoryStream _data = new();

    public List<int> WriteSizes { get; } = new();
    public bool Played { get; private set; }
    public bool Stopped { get; private set; }
    public bool Disposed { get; private set; }
    public byte[] Data => _data.ToArray();

    public TimeSpan BufferedDuration =>
        TimeSpan.FromSeconds(_data.Length / (double)(Speaker.SampleRate * Speaker.BitsPerSample / 8 * Speaker.Channels));

    public void Write(byte[] buffer, int offset, int count)
    {
        WriteSizes.Add(count);
        _data.Write(buffer, offset, count);
    }

    public void Play() => Played = true;
    public void Stop() => Stopped = true;
    public Task WaitForDrainAsync(CancellationToken ct) => Task.CompletedTask;
    public void Dispose() => Disposed = true;
}

/// <summary>Returns a canned response and captures the request.</summary>
internal sealed class FakeHandler : HttpMessageHandler
{
    private readonly Func<HttpResponseMessage> _respond;

    public FakeHandler(Func<HttpResponseMessage> respond) => _respond = respond;

    public HttpRequestMessage? Request { get; private set; }
    public string? RequestBody { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Request = request;
        RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
        return _respond();
    }

    public static FakeHandler Returning(Stream body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(() => new HttpResponseMessage(status) { Content = new StreamContent(body) });
}

/// <summary>Serves bytes in fixed, deliberately awkward chunk sizes.</summary>
internal sealed class ChunkedStream : Stream
{
    private readonly byte[] _data;
    private readonly int[] _sizes;
    private int _pos, _call;

    public ChunkedStream(byte[] data, params int[] sizes) { _data = data; _sizes = sizes; }

    public override int Read(byte[] buffer, int offset, int count)
    {
        int n = Math.Min(Math.Min(count, _sizes[_call++ % _sizes.Length]), _data.Length - _pos);
        Array.Copy(_data, _pos, buffer, offset, n);
        _pos += n;
        return n;
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => _data.Length;
    public override long Position { get => _pos; set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

/// <summary>Never returns data until cancelled; simulates a long utterance.</summary>
internal sealed class HangingStream : Stream
{
    public TaskCompletionSource ReadStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
    {
        ReadStarted.TrySetResult();
        await Task.Delay(Timeout.Infinite, ct);
        return 0;
    }

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => 0; set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
