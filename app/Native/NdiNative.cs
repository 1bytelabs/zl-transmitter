using System.Runtime.InteropServices;

namespace ZLTransmitter.Native;

// Chamadas diretas à Processing.NDI.Lib.x64.dll (SDK NDI, uso livre com aviso de licença).
internal static class NdiNative
{
    private const string Dll = "Processing.NDI.Lib.x64.dll";

    [StructLayout(LayoutKind.Sequential)]
    public struct SendCreate
    {
        public IntPtr NdiName;     // const char*, UTF-8
        public IntPtr Groups;      // const char*
        [MarshalAs(UnmanagedType.I1)] public bool ClockVideo;
        [MarshalAs(UnmanagedType.I1)] public bool ClockAudio;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct VideoFrameV2
    {
        public int Xres;
        public int Yres;
        public uint FourCC;             // 'BGRX'
        public int FrameRateN;
        public int FrameRateD;
        public float PictureAspectRatio;
        public int FrameFormatType;     // progressive = 1
        public long Timecode;           // synthesize = long.MaxValue
        public IntPtr Data;
        public int LineStrideInBytes;
        public IntPtr Metadata;
        public long Timestamp;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AudioFrameV2
    {
        public int SampleRate;
        public int NoChannels;
        public int NoSamples;
        public long Timecode;
        public IntPtr Data;             // float32 planar: canal 0 inteiro, depois canal 1...
        public int ChannelStrideInBytes;
        public IntPtr Metadata;
        public long Timestamp;
    }

    public const uint FourCCBgrx = 0x58524742; // 'B','G','R','X' em little-endian
    public const int FrameFormatProgressive = 1;
    public const long TimecodeSynthesize = long.MaxValue;

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool NDIlib_initialize();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_destroy();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr NDIlib_send_create(ref SendCreate settings);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_send_destroy(IntPtr instance);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_send_send_video_v2(IntPtr instance, ref VideoFrameV2 frame);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_send_send_audio_v2(IntPtr instance, ref AudioFrameV2 frame);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int NDIlib_send_get_no_connections(IntPtr instance, uint timeoutMs);
}
