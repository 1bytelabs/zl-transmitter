using System.Diagnostics;
using System.Drawing;
using System.Text;
using ZLTransmitter.Native;

namespace ZLTransmitter.Services;

// Detecta janelas de apps privados (WhatsApp, Telegram) visíveis dentro da área capturada.
public static class PrivacyGuard
{
    private static readonly string[] PrivateNames = { "whatsapp", "telegram" };

    public static bool IsPrivateAppVisible(Rectangle captured, bool allowWhatsApp, bool allowTelegram)
    {
        var found = false;
        Win32.EnumWindows((hwnd, _) =>
        {
            if (!Win32.IsWindowVisible(hwnd)) return true;
            if (!Win32.GetWindowRect(hwnd, out var r)) return true;
            var rect = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            if (rect.Width <= 0 || rect.Height <= 0 || !rect.IntersectsWith(captured)) return true;

            var name = ProcessName(hwnd) + " " + WindowTitle(hwnd);
            foreach (var key in PrivateNames)
            {
                if (!name.Contains(key, StringComparison.OrdinalIgnoreCase)) continue;
                var allowed = key == "whatsapp" ? allowWhatsApp : allowTelegram;
                if (!allowed) { found = true; return false; }
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    private static string ProcessName(IntPtr hwnd)
    {
        Win32.GetWindowThreadProcessId(hwnd, out var pid);
        try { return Process.GetProcessById((int)pid).ProcessName; }
        catch { return string.Empty; }
    }

    private static string WindowTitle(IntPtr hwnd)
    {
        var len = Win32.GetWindowTextLength(hwnd);
        if (len <= 0) return string.Empty;
        var sb = new StringBuilder(len + 1);
        Win32.GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }
}
