using System.IO;
using System.Runtime.InteropServices;
using ZLTransmitter.Native;

namespace ZLTransmitter.Services;

// Envio de vídeo NDI a partir de quadros BGRX (32 bits, sem alfa).
public sealed class NdiSender : IDisposable
{
    private IntPtr _instance;
    private IntPtr _name;

    public bool IsOpen => _instance != IntPtr.Zero;

    // Página da última release no GitHub, que traz o passo a passo de instalação (com o link do NDI Runtime).
    public const string GuideUrl = "https://github.com/1bytelabs/zl-transmitter/releases/latest";
    private const string RuntimeFile = "Processing.NDI.Lib.x64.dll";

    // Procura o NDI Runtime instalado no computador (não vem junto com o programa).
    // Ordem: variáveis NDI_RUNTIME_DIR_V6 / V5 e, por último, a pasta padrão da instalação.
    // Runtime disponível: instalado no computador ou ainda na pasta do programa (versões antigas).
    public static bool RuntimeInstalled() =>
        RuntimeDirectory() is not null || File.Exists(Path.Combine(AppContext.BaseDirectory, RuntimeFile));

    public static string? RuntimeDirectory()
    {
        foreach (var variable in new[] { "NDI_RUNTIME_DIR_V6", "NDI_RUNTIME_DIR_V5" })
        {
            var dir = Environment.GetEnvironmentVariable(variable);
            if (!string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, RuntimeFile))) return dir;
        }
        const string standard = @"C:\Program Files\NDI\NDI 6 Runtime\v6";
        return File.Exists(Path.Combine(standard, RuntimeFile)) ? standard : null;
    }

    public static bool InitializeRuntime()
    {
        var dir = RuntimeDirectory();
        if (dir is not null) SetDllDirectory(dir);
        try { return NdiNative.NDIlib_initialize(); }
        catch (DllNotFoundException) { return false; }
        catch (EntryPointNotFoundException) { return false; }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetDllDirectory(string lpPathName);

    public bool Open(string sourceName)
    {
        Close();
        _name = Marshal.StringToCoTaskMemUTF8(sourceName);
        var settings = new NdiNative.SendCreate
        {
            NdiName = _name,
            Groups = IntPtr.Zero,
            ClockVideo = true,
            ClockAudio = false,
        };
        _instance = NdiNative.NDIlib_send_create(ref settings);
        if (_instance == IntPtr.Zero)
        {
            Marshal.FreeCoTaskMem(_name);
            _name = IntPtr.Zero;
            return false;
        }
        return true;
    }

    // Envia um quadro. A área do quadro precisa ser BGRX de width x height (stride = width * 4).
    public void SendFrame(IntPtr pixels, int width, int height, int fps)
    {
        if (!IsOpen) return;
        var frame = new NdiNative.VideoFrameV2
        {
            Xres = width,
            Yres = height,
            FourCC = NdiNative.FourCCBgrx,
            FrameRateN = fps * 1000,
            FrameRateD = 1000,
            PictureAspectRatio = (float)width / height,
            FrameFormatType = NdiNative.FrameFormatProgressive,
            Timecode = NdiNative.TimecodeSynthesize,
            Data = pixels,
            LineStrideInBytes = width * 4,
            Metadata = IntPtr.Zero,
            Timestamp = 0,
        };
        NdiNative.NDIlib_send_send_video_v2(_instance, ref frame);
    }

    // Envia áudio em float32 planar (canal 0 inteiro, depois canal 1, ...).
    public void SendAudio(float[] planar, int channels, int samples, int sampleRate)
    {
        if (!IsOpen || samples <= 0 || channels <= 0) return;
        var handle = System.Runtime.InteropServices.GCHandle.Alloc(planar, System.Runtime.InteropServices.GCHandleType.Pinned);
        try
        {
            var frame = new NdiNative.AudioFrameV2
            {
                SampleRate = sampleRate,
                NoChannels = channels,
                NoSamples = samples,
                Timecode = NdiNative.TimecodeSynthesize,
                Data = handle.AddrOfPinnedObject(),
                ChannelStrideInBytes = samples * sizeof(float),
                Metadata = IntPtr.Zero,
                Timestamp = 0,
            };
            NdiNative.NDIlib_send_send_audio_v2(_instance, ref frame);
        }
        finally
        {
            handle.Free();
        }
    }

    public int Connections()
    {
        if (!IsOpen) return 0;
        return Math.Max(0, NdiNative.NDIlib_send_get_no_connections(_instance, 0));
    }

    public void Close()
    {
        if (_instance != IntPtr.Zero)
        {
            NdiNative.NDIlib_send_destroy(_instance);
            _instance = IntPtr.Zero;
        }
        if (_name != IntPtr.Zero)
        {
            Marshal.FreeCoTaskMem(_name);
            _name = IntPtr.Zero;
        }
    }

    public void Dispose() => Close();
}
