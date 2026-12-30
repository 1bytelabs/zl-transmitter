using System.Runtime.InteropServices;
using ZLTransmitter.Native;

namespace ZLTransmitter.Services;

// Envio de vídeo NDI a partir de quadros BGRX (32 bits, sem alfa).
public sealed class NdiSender : IDisposable
{
    private IntPtr _instance;
    private IntPtr _name;

    public bool IsOpen => _instance != IntPtr.Zero;

    public static bool InitializeRuntime() => NdiNative.NDIlib_initialize();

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
