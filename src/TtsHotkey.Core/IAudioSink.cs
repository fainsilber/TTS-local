namespace TtsHotkey;

/// <summary>Plays raw PCM (24 kHz, 16-bit, mono). Abstracted so Speaker can be tested without a sound card.</summary>
public interface IAudioSink : IDisposable
{
    /// <summary>Appends PCM bytes. Always called with a whole number of 16-bit samples.</summary>
    void Write(byte[] buffer, int offset, int count);

    /// <summary>How much audio is queued and not yet played.</summary>
    TimeSpan BufferedDuration { get; }

    void Play();

    void Stop();

    /// <summary>Completes when everything written has been played.</summary>
    Task WaitForDrainAsync(CancellationToken ct);
}
