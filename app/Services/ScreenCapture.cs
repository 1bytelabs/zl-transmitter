using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using ZLTransmitter.Native;

namespace ZLTransmitter.Services;

public enum CaptureKind { Monitor, Window }

// Captura de um monitor inteiro ou de uma janela, sempre na resolução nativa (sem reduzir).
public sealed class ScreenCapture : IDisposable
{
    private Bitmap _bitmap;
    private Graphics _graphics;

    public CaptureKind Kind { get; private set; }
    public IntPtr WindowHandle { get; private set; }
    public Rectangle Bounds { get; private set; }
    public bool ShowCursor { get; set; }

    public void SetMonitor(Screen screen)
    {
        Kind = CaptureKind.Monitor;
        WindowHandle = IntPtr.Zero;
        Bounds = screen.Bounds;
        Reallocate(Bounds.Width, Bounds.Height);
    }

    public void SetWindow(IntPtr hwnd)
    {
        Kind = CaptureKind.Window;
        WindowHandle = hwnd;
        if (!Win32.GetWindowRect(hwnd, out var r)) return;
        Bounds = new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        Reallocate(Bounds.Width, Bounds.Height);
    }

    // Captura um quadro e entrega os pixels BGRX ao 'send' enquanto o bitmap está travado.
    // Retorna false se a fonte sumiu (janela fechada, monitor desligado).
    public bool Grab(Action<IntPtr, int, int> send)
    {
        if (_bitmap is null) return false;

        if (Kind == CaptureKind.Monitor)
        {
            _graphics.CopyFromScreen(Bounds.Left, Bounds.Top, 0, 0, Bounds.Size, CopyPixelOperation.SourceCopy);
            if (ShowCursor) DrawCursor();
        }
        else
        {
            if (WindowHandle == IntPtr.Zero || (!Win32.IsWindowVisible(WindowHandle) && !IsIconic(WindowHandle)))
                return false;
            var hdc = _graphics.GetHdc();
            try { Win32.PrintWindow(WindowHandle, hdc, 2 /* PW_RENDERFULLCONTENT */); }
            finally { _graphics.ReleaseHdc(hdc); }
        }

        var data = _bitmap.LockBits(new Rectangle(0, 0, _bitmap.Width, _bitmap.Height),
            ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try { send(data.Scan0, _bitmap.Width, _bitmap.Height); }
        finally { _bitmap.UnlockBits(data); }
        return true;
    }

    private void DrawCursor()
    {
        if (!GetCursorPos(out var p)) return;
        var rel = new Point(p.X - Bounds.Left, p.Y - Bounds.Top);
        if (rel.X < 0 || rel.Y < 0 || rel.X >= Bounds.Width || rel.Y >= Bounds.Height) return;
        Cursors.Arrow.Draw(_graphics, new Rectangle(rel.X, rel.Y, Cursors.Arrow.Size.Width, Cursors.Arrow.Size.Height));
    }

    private void Reallocate(int width, int height)
    {
        width = Math.Max(2, width);
        height = Math.Max(2, height);
        if (_bitmap is not null && _bitmap.Width == width && _bitmap.Height == height) return;
        _graphics?.Dispose();
        _bitmap?.Dispose();
        _bitmap = new Bitmap(width, height, PixelFormat.Format32bppRgb);
        _graphics = Graphics.FromImage(_bitmap);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out System.Drawing.Point point);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hwnd);

    public void Dispose()
    {
        _graphics?.Dispose();
        _bitmap?.Dispose();
    }
}
