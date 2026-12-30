using System.Threading;
using System.Windows;
using ZLTransmitter.Services;

namespace ZLTransmitter;

public partial class App : System.Windows.Application
{
    // Códigos de saída usados pelos modos de linha de comando (o instalador lê estes valores).
    private const int ExitOk = 0;
    private const int ExitReboot = 3010;
    private const int ExitFailed = 1;

    private const string SingleInstanceName = "ZLTransmitter.SingleInstance";
    private const string ShowEventName = "ZLTransmitter.ShowWindow";

    private Mutex _singleInstance;
    private EventWaitHandle _showEvent;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Modos elevados (chamados pelo instalador ou pelos botões da tela virtual): rodam e saem.
        var elevated = ElevatedAction(e.Args);
        if (elevated is not null)
        {
            Shutdown(elevated.Value);
            return;
        }

        // Só uma instância: a segunda abertura apenas pede para a primeira mostrar a janela.
        _singleInstance = new Mutex(true, SingleInstanceName, out var first);
        if (!first)
        {
            try
            {
                EventWaitHandle.OpenExisting(ShowEventName).Set();
            }
            catch
            {
                // a instância anterior ainda não criou o evento
            }
            Shutdown(ExitOk);
            return;
        }

        base.OnStartup(e);
        var window = new MainWindow();
        MainWindow = window;

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        var listener = new Thread(() =>
        {
            while (_showEvent.WaitOne())
            {
                Dispatcher.BeginInvoke(() => window.ShowFromExternal());
            }
        }) { IsBackground = true, Name = "single-instance" };
        listener.Start();

        // Com --tray (início com o Windows) abre só o ícone da bandeja.
        if (!e.Args.Contains("--tray")) window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _showEvent?.Dispose();
        _singleInstance?.ReleaseMutex();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    // Retorna o código de saída quando o argumento é um modo elevado; null para abrir a janela.
    private static int? ElevatedAction(string[] args)
    {
        if (args.Contains("--install-virtual-driver")) return ToExit(VirtualDisplay.Install());
        if (args.Contains("--remove-virtual-driver")) return ToExit(VirtualDisplay.Remove());
        if (args.Contains("--enable-virtual-driver")) return ToExit(VirtualDisplay.SetEnabled(true));
        if (args.Contains("--disable-virtual-driver")) return ToExit(VirtualDisplay.SetEnabled(false));
        return null;
    }

    private static int ToExit(VirtualDisplay.Result result) => result switch
    {
        VirtualDisplay.Result.Ok => ExitOk,
        VirtualDisplay.Result.Reboot => ExitReboot,
        _ => ExitFailed,
    };
}
