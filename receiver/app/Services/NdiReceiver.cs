using System.IO;
using System.Runtime.InteropServices;
using ZLReceiver.Native;

namespace ZLReceiver.Services;

// Recepção NDI: procura as fontes na rede, conecta em uma delas e entrega quadros de vídeo e áudio.
public sealed class NdiReceiver : IDisposable
{
    public const string RuntimeFile = "Processing.NDI.Lib.x64.dll";
    // Página da última release no GitHub, com o passo a passo para instalar o NDI Runtime.
    public const string GuideUrl = "https://github.com/1bytelabs/zl-transmitter/releases/latest";

    public sealed record SourceInfo(string Name, string Url);
    public delegate void VideoHandler(int width, int height, byte[] bgra);
    public delegate void AudioHandler(int sampleRate, int channels, float[] interleaved);

    private IntPtr _find;
    private IntPtr _recv;
    private volatile bool _running;
    private Thread _worker;
    private IntPtr _nameMem, _urlMem;
    private string _sourceName = "";
    private string _sourceUrl = "";

    public event VideoHandler VideoReceived;
    public event AudioHandler AudioReceived;
    public event Action<bool> ConnectionChanged;

    public bool IsConnected => _recv != IntPtr.Zero;
    public string SourceName => _sourceName;

    // ---------- runtime ----------

    // Runtime disponível: instalado no computador ou na pasta do programa.
    public static bool RuntimeInstalled() => RuntimeDirectory() is not null || File.Exists(Path.Combine(AppContext.BaseDirectory, RuntimeFile));

    public static string RuntimeDirectory()
    {
        foreach (var variable in new[] { "NDI_RUNTIME_DIR_V6", "NDI_RUNTIME_DIR_V5" })
        {
            var dir = Environment.GetEnvironmentVariable(variable);
            if (!string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, RuntimeFile))) return dir;
        }
        const string standard = @"C:\Program Files\NDI\NDI 6 Runtime\v6";
        return File.Exists(Path.Combine(standard, RuntimeFile)) ? standard : null;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetDllDirectory(string lpPathName);

    public static bool Initialize()
    {
        var dir = RuntimeDirectory();
        if (dir is not null) SetDllDirectory(dir);
        try { return NdiRecv.NDIlib_initialize(); }
        catch (DllNotFoundException) { return false; }
        catch (EntryPointNotFoundException) { return false; }
    }

    // ---------- fontes ----------

    public List<SourceInfo> FindSources(uint waitMs = 1500)
    {
        if (_find == IntPtr.Zero)
        {
            var settings = new NdiRecv.FindCreate { ShowLocalSources = true, Groups = IntPtr.Zero, ExtraIps = IntPtr.Zero };
            _find = NdiRecv.NDIlib_find_create_v2(ref settings);
            if (_find == IntPtr.Zero) return new List<SourceInfo>();
        }
        NdiRecv.NDIlib_find_wait_for_sources(_find, waitMs);
        var list = new List<SourceInfo>();
        var ptr = NdiRecv.NDIlib_find_get_current_sources(_find, out uint count);
        var size = Marshal.SizeOf<NdiRecv.Source>();
        for (var i = 0; i < count; i++)
        {
            var s = Marshal.PtrToStructure<NdiRecv.Source>(ptr + i * size);
            list.Add(new SourceInfo(Utf8(s.Name), Utf8(s.Url)));
        }
        return list;
    }

    // ---------- conexão ----------

    public bool Connect(SourceInfo source)
    {
        Disconnect();
        _sourceName = source.Name;
        _sourceUrl = source.Url;
        _nameMem = Marshal.StringToCoTaskMemUTF8(source.Name);
        _urlMem = string.IsNullOrEmpty(source.Url) ? IntPtr.Zero : Marshal.StringToCoTaskMemUTF8(source.Url);

        var create = new NdiRecv.RecvCreateV3
        {
            SourceToConnectTo = new NdiRecv.Source { Name = _nameMem, Url = _urlMem },
            ColorFormat = NdiRecv.ColorBgrxBgra,
            Bandwidth = NdiRecv.BandwidthHighest,
            AllowVideoFields = false,
            RecvName = IntPtr.Zero,
        };
        _recv = NdiRecv.NDIlib_recv_create_v3(ref create);
        if (_recv == IntPtr.Zero) { FreeNames(); return false; }

        _running = true;
        _worker = new Thread(ReceiveLoop) { IsBackground = true, Name = "NDI receive" };
        _worker.Start();
        return true;
    }

    // Tenta reconectar na mesma fonte depois que o sinal cai.
    public void Reconnect()
    {
        if (_recv == IntPtr.Zero || _nameMem == IntPtr.Zero) return;
        var src = new NdiRecv.Source { Name = _nameMem, Url = _urlMem };
        NdiRecv.NDIlib_recv_connect(_recv, ref src);
    }

    public void Disconnect()
    {
        _running = false;
        if (_worker is not null && _worker.IsAlive && Thread.CurrentThread != _worker) _worker.Join(1500);
        _worker = null;
        if (_recv != IntPtr.Zero) { NdiRecv.NDIlib_recv_destroy(_recv); _recv = IntPtr.Zero; }
        FreeNames();
    }

    private void FreeNames()
    {
        if (_nameMem != IntPtr.Zero) { Marshal.FreeCoTaskMem(_nameMem); _nameMem = IntPtr.Zero; }
        if (_urlMem != IntPtr.Zero) { Marshal.FreeCoTaskMem(_urlMem); _urlMem = IntPtr.Zero; }
    }

    // ---------- recepção ----------

    private void ReceiveLoop()
    {
        var lastConnected = false;
        while (_running)
        {
            var type = NdiRecv.NDIlib_recv_capture_v3(_recv, out var video, out var audio, IntPtr.Zero, 100);
            if (!_running) break;

            var connected = NdiRecv.NDIlib_recv_get_no_connections(_recv) > 0;
            if (connected != lastConnected)
            {
                lastConnected = connected;
                ConnectionChanged?.Invoke(connected);
            }

            switch (type)
            {
                case NdiRecv.FrameVideo:
                    HandleVideo(video);
                    NdiRecv.NDIlib_recv_free_video_v2(_recv, ref video);
                    break;
                case NdiRecv.FrameAudio:
                    HandleAudio(audio);
                    NdiRecv.NDIlib_recv_free_audio_v3(_recv, ref audio);
                    break;
            }
        }
    }

    private void HandleVideo(NdiRecv.VideoFrameV2 f)
    {
        if (f.Data == IntPtr.Zero || f.Xres <= 0 || f.Yres <= 0) return;
        var w = f.Xres;
        var h = f.Yres;
        var rowBytes = w * 4;
        var pixels = new byte[rowBytes * h];
        for (var y = 0; y < h; y++)
            Marshal.Copy(f.Data + y * f.LineStrideInBytes, pixels, y * rowBytes, rowBytes);
        VideoReceived?.Invoke(w, h, pixels);
    }

    private void HandleAudio(NdiRecv.AudioFrameV3 a)
    {
        if (a.Data == IntPtr.Zero || a.NoSamples <= 0 || a.NoChannels <= 0) return;
        var ch = a.NoChannels;
        var n = a.NoSamples;
        // Planar (canal 0 inteiro, depois o canal 1...) → intercalado (L,R,L,R...) para tocar.
        var interleaved = new float[n * ch];
        var plane = new float[n];
        for (var c = 0; c < ch; c++)
        {
            Marshal.Copy(a.Data + c * a.ChannelStrideInBytes, plane, 0, n);
            for (var i = 0; i < n; i++) interleaved[i * ch + c] = plane[i];
        }
        AudioReceived?.Invoke(a.SampleRate, ch, interleaved);
    }

    private static string Utf8(IntPtr p) => p == IntPtr.Zero ? "" : Marshal.PtrToStringUTF8(p) ?? "";

    public void Dispose()
    {
        Disconnect();
        if (_find != IntPtr.Zero) { NdiRecv.NDIlib_find_destroy(_find); _find = IntPtr.Zero; }
    }
}
