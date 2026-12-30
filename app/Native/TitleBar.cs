using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ZLTransmitter.Native;

// Pinta a barra de título do Windows (botões minimizar, maximizar e fechar) no mesmo tema do programa.
internal static class TitleBar
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static void Apply(Window window, bool light)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        int dark = light ? 0 : 1;
        // Windows 10 1809 usa o atributo 19; Windows 11 usa o 20. Tenta os dois.
        if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref dark, sizeof(int));
    }
}
