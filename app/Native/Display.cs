using System.Runtime.InteropServices;

namespace ZLTransmitter.Native;

// Ativar/desativar o monitor virtual e mover janelas entre monitores.
internal static class Display
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }

    public const int DISPLAY_DEVICE_ATTACHED_TO_DESKTOP = 0x1;
    public const int DM_POSITION = 0x20;
    public const int DM_PELSWIDTH = 0x80000;
    public const int DM_PELSHEIGHT = 0x100000;
    public const int DM_BITSPERPEL = 0x40000;
    public const int CDS_UPDATEREGISTRY = 0x1;
    public const int CDS_NORESET = 0x10000000;
    public const int DISP_CHANGE_SUCCESSFUL = 0;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool EnumDisplayDevicesW(string device, uint devNum, ref DISPLAY_DEVICE displayDevice, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int ChangeDisplaySettingsExW(string deviceName, ref DEVMODE devMode, IntPtr hwnd, int flags, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int ChangeDisplaySettingsExW(string deviceName, IntPtr devMode, IntPtr hwnd, int flags, IntPtr lParam);

    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hwnd);

    public const int SW_RESTORE = 9;
    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_SHOWWINDOW = 0x0040;

    // Procura o dispositivo do driver de tela virtual (MttVDD). Retorna o nome do dispositivo de exibição e se está ativo.
    public static bool TryFindVirtual(out string deviceName, out bool active)
    {
        deviceName = null;
        active = false;
        for (uint i = 0; ; i++)
        {
            var d = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
            if (!EnumDisplayDevicesW(null, i, ref d, 0)) return false;
            var isVirtual = (d.DeviceString ?? "").Contains("Virtual Display", StringComparison.OrdinalIgnoreCase)
                            || (d.DeviceID ?? "").Contains("MttVDD", StringComparison.OrdinalIgnoreCase);
            if (!isVirtual) continue;
            deviceName = d.DeviceName;
            active = (d.StateFlags & DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) != 0;
            return true;
        }
    }

    // Ativa o monitor virtual à direita do monitor principal, em 1920×1080.
    public static bool Activate(int primaryWidth)
    {
        if (!TryFindVirtual(out var name, out _)) return false;
        var mode = new DEVMODE
        {
            dmDeviceName = name,
            dmSize = (short)Marshal.SizeOf<DEVMODE>(),
            dmFields = DM_POSITION | DM_PELSWIDTH | DM_PELSHEIGHT | DM_BITSPERPEL,
            dmPositionX = primaryWidth,
            dmPositionY = 0,
            dmPelsWidth = 1920,
            dmPelsHeight = 1080,
            dmBitsPerPel = 32,
        };
        var first = ChangeDisplaySettingsExW(name, ref mode, IntPtr.Zero, CDS_UPDATEREGISTRY | CDS_NORESET, IntPtr.Zero);
        var second = ChangeDisplaySettingsExW(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
        return first == DISP_CHANGE_SUCCESSFUL && second == DISP_CHANGE_SUCCESSFUL;
    }

    // Desativa o monitor virtual (tamanho zero tira o monitor da área de trabalho, sem remover o driver).
    public static bool Deactivate()
    {
        if (!TryFindVirtual(out var name, out _)) return false;
        var mode = new DEVMODE
        {
            dmDeviceName = name,
            dmSize = (short)Marshal.SizeOf<DEVMODE>(),
            dmFields = DM_POSITION | DM_PELSWIDTH | DM_PELSHEIGHT,
            dmPelsWidth = 0,
            dmPelsHeight = 0,
        };
        var first = ChangeDisplaySettingsExW(name, ref mode, IntPtr.Zero, CDS_UPDATEREGISTRY | CDS_NORESET, IntPtr.Zero);
        var second = ChangeDisplaySettingsExW(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
        return first == DISP_CHANGE_SUCCESSFUL && second == DISP_CHANGE_SUCCESSFUL;
    }
}
