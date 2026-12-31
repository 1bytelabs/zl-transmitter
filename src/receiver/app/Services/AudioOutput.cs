using NAudio.Wave;

namespace ZLReceiver.Services;

// Toca o áudio recebido na saída padrão do Windows.
// Chamado pela thread de recepção e pela interface, por isso tudo passa por um lock.
public sealed class AudioOutput : IDisposable
{
    private readonly object _lock = new object();
    private WaveOutEvent _out;
    private BufferedWaveProvider _buffer;
    private int _rate;
    private int _channels;

    // Volume do áudio tocado neste computador (0 a 1). Não altera a transmissão.
    public float Volume { get; set; } = 0.8f;

    public void Feed(int sampleRate, int channels, float[] interleaved)
    {
        lock (_lock)
        {
            if (_buffer is null || _rate != sampleRate || _channels != channels)
                Restart(sampleRate, channels);

            var volume = Volume;
            var scaled = new float[interleaved.Length];
            for (int i = 0; i < scaled.Length; i++) scaled[i] = interleaved[i] * volume;
            var bytes = new byte[scaled.Length * sizeof(float)];
            Buffer.BlockCopy(scaled, 0, bytes, 0, bytes.Length);
            // Buffer cheio (atraso acumulado): descarta o excedente em vez de atrasar o som.
            if (_buffer.BufferedBytes + bytes.Length < _buffer.BufferLength)
                _buffer.AddSamples(bytes, 0, bytes.Length);
        }
    }

    public void Stop()
    {
        lock (_lock) StopUnlocked();
    }

    private void StopUnlocked()
    {
        _out?.Stop();
        _out?.Dispose();
        _out = null;
        _buffer = null;
    }

    private void Restart(int sampleRate, int channels)
    {
        StopUnlocked();
        _rate = sampleRate;
        _channels = channels;
        var format = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, channels);
        _buffer = new BufferedWaveProvider(format)
        {
            BufferDuration = TimeSpan.FromSeconds(1),
            DiscardOnBufferOverflow = true,
        };
        _out = new WaveOutEvent { DesiredLatency = 120 };
        _out.Init(_buffer);
        _out.Play();
    }

    public void Dispose() => Stop();
}
