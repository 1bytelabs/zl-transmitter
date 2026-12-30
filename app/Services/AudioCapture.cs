using System.Collections.Concurrent;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace ZLTransmitter.Services;

// Um bloco de áudio já separado por canal (float32 planar), pronto para o NDI.
public sealed record AudioChunk(float[] Planar, int Channels, int Samples, int SampleRate);

// Captura o som de uma saída de áudio do Windows (loopback WASAPI), o que o computador está tocando.
public sealed class AudioCapture : IDisposable
{
    private WasapiLoopbackCapture _capture;
    public ConcurrentQueue<AudioChunk> Chunks { get; } = new();
    private const int MaxQueued = 60; // evita acumular áudio se o envio atrasar

    public static List<(string Id, string Name)> OutputDevices()
    {
        var list = new List<(string, string)>();
        using var enumerator = new MMDeviceEnumerator();
        foreach (var d in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            list.Add((d.ID, d.FriendlyName));
        return list;
    }

    public static string DefaultOutputId()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            return enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).ID;
        }
        catch
        {
            return "";
        }
    }

    // Começa a captura da saída escolhida. Retorna false se o formato não for suportado.
    public bool Start(string deviceId)
    {
        Stop();
        using var enumerator = new MMDeviceEnumerator();
        MMDevice device;
        try
        {
            device = string.IsNullOrEmpty(deviceId)
                ? enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)
                : enumerator.GetDevice(deviceId);
        }
        catch
        {
            device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        }

        _capture = new WasapiLoopbackCapture(device);
        var format = _capture.WaveFormat;
        if (format.Encoding != WaveFormatEncoding.IeeeFloat && format.BitsPerSample != 32)
        {
            _capture.Dispose();
            _capture = null;
            return false;
        }

        _capture.DataAvailable += (_, e) => OnData(e.Buffer, e.BytesRecorded, format.Channels, format.SampleRate);
        _capture.StartRecording();
        return true;
    }

    private void OnData(byte[] buffer, int bytes, int channels, int sampleRate)
    {
        var frameCount = bytes / (sizeof(float) * channels);
        if (frameCount <= 0) return;

        var planar = new float[channels * frameCount];
        for (var f = 0; f < frameCount; f++)
        {
            for (var c = 0; c < channels; c++)
            {
                var offset = (f * channels + c) * sizeof(float);
                planar[c * frameCount + f] = BitConverter.ToSingle(buffer, offset);
            }
        }

        if (Chunks.Count >= MaxQueued) Chunks.TryDequeue(out _);
        Chunks.Enqueue(new AudioChunk(planar, channels, frameCount, sampleRate));
    }

    public void Stop()
    {
        if (_capture is null) return;
        _capture.StopRecording();
        _capture.Dispose();
        _capture = null;
        while (Chunks.TryDequeue(out _)) { }
    }

    public void Dispose() => Stop();
}
