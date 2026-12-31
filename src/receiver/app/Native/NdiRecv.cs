using System.Runtime.InteropServices;

namespace ZLReceiver.Native;

// Chamadas à Processing.NDI.Lib.x64.dll do NDI Runtime instalado no computador (não vem com o programa).
// Os nomes e as estruturas seguem o cabeçalho Processing.NDI.Lib.h do SDK (versão 6).
internal static class NdiRecv
{
    private const string Dll = "Processing.NDI.Lib.x64.dll";

    [StructLayout(LayoutKind.Sequential)]
    public struct FindCreate
    {
        [MarshalAs(UnmanagedType.I1)] public bool ShowLocalSources;
        public IntPtr Groups;
        public IntPtr ExtraIps;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Source
    {
        public IntPtr Name;   // const char*, UTF-8
        public IntPtr Url;    // const char*, UTF-8 (pode ser nulo)
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RecvCreateV3
    {
        public Source SourceToConnectTo;
        public int ColorFormat;        // BGRX_BGRA = 0
        public int Bandwidth;          // highest = 100, lowest = -10
        [MarshalAs(UnmanagedType.I1)] public bool AllowVideoFields;
        public IntPtr RecvName;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct VideoFrameV2
    {
        public int Xres;
        public int Yres;
        public uint FourCC;
        public int FrameRateN;
        public int FrameRateD;
        public float PictureAspectRatio;
        public int FrameFormatType;
        public long Timecode;
        public IntPtr Data;
        public int LineStrideInBytes;
        public IntPtr Metadata;
        public long Timestamp;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AudioFrameV3
    {
        public int SampleRate;
        public int NoChannels;
        public int NoSamples;
        public long Timecode;
        public uint FourCC;             // 'FLTp' = áudio float32 planar
        public IntPtr Data;             // canal 0 inteiro, depois canal 1...
        public int ChannelStrideInBytes;
        public IntPtr Metadata;
        public long Timestamp;
    }

    public const int FrameNone = 0;
    public const int FrameVideo = 1;
    public const int FrameAudio = 2;
    public const uint FourCCFloatPlanar = 0x70544C46; // 'F','L','T','p' em little-endian
    public const int ColorBgrxBgra = 0;
    public const int BandwidthHighest = 100;
    public const int BandwidthLowest = -10;

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool NDIlib_initialize();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_destroy();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr NDIlib_find_create_v2(ref FindCreate settings);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_find_destroy(IntPtr instance);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool NDIlib_find_wait_for_sources(IntPtr instance, uint timeoutMs);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr NDIlib_find_get_current_sources(IntPtr instance, out uint count);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr NDIlib_recv_create_v3(ref RecvCreateV3 settings);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_recv_destroy(IntPtr instance);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_recv_connect(IntPtr instance, ref Source source);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int NDIlib_recv_capture_v3(IntPtr instance, out VideoFrameV2 video, out AudioFrameV3 audio, IntPtr metadata, uint timeoutMs);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_recv_free_video_v2(IntPtr instance, ref VideoFrameV2 video);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void NDIlib_recv_free_audio_v3(IntPtr instance, ref AudioFrameV3 audio);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int NDIlib_recv_get_no_connections(IntPtr instance);
}
