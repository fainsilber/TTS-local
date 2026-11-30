using NAudio.Wave;

namespace TtsHotkey;

/// <summary>IAudioSink backed by NAudio's WaveOutEvent and a growable PCM buffer.</summary>
internal sealed class NAudioSink : IAudioSink
{
    private readonly BufferedWaveProvider _buffer;
    private readonly WaveOutEvent _output = new();

    public NAudioSink()
    {
        _buffer = new BufferedWaveProvider(new WaveFormat(Speaker.SampleRate, Speaker.BitsPerSample, Speaker.Channels))
        {
            BufferDuration = TimeSpan.FromMinutes(30), // long docs: let the server run ahead
            DiscardOnBufferOverflow = false,
            ReadFully = true,
        };
        _output.Init(_buffer);
    }

    public TimeSpan BufferedDuration => _buffer.BufferedDuration;

    public void Write(byte[] buffer, int offset, int count) => _buffer.AddSamples(buffer, offset, count);

    public void Play() => _output.Play();

    public void Stop() => _output.Stop();

    public async Task WaitForDrainAsync(CancellationToken ct)
    {
        while (_buffer.BufferedBytes > 0)
            await Task.Delay(50, ct);
    }

    public void Dispose() => _output.Dispose();
}
