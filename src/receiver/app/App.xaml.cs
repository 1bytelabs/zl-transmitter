using System.Threading;
using System.Windows;

namespace ZLReceiver;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceName = "ZLReceiver.SingleInstance";
    private Mutex _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Só uma janela do receiver por vez: a segunda abertura só traz a primeira para frente.
        _singleInstance = new Mutex(true, SingleInstanceName, out var created);
        if (!created)
        {
            Shutdown(0);
            return;
        }
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _singleInstance?.ReleaseMutex(); } catch { }
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
