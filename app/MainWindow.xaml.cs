using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Rectangle = System.Drawing.Rectangle;
using Brush = System.Windows.Media.Brush;
using ZLTransmitter.Native;
using ZLTransmitter.Services;
using Screen = System.Windows.Forms.Screen;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using MessageBoxResult = System.Windows.MessageBoxResult;

namespace ZLTransmitter;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly ScreenCapture _capture = new();
    private readonly NdiSender _sender = new();
    private readonly List<(IntPtr Hwnd, string Title)> _windows = new();

    private Thread _worker;
    private volatile bool _running;
    private volatile bool _released;             // modo protegido: imagem liberada
    private volatile bool _manualHidden;         // "Ocultar imagem"
    private volatile bool _additionalLock;       // outro IP tentou receber
    private volatile bool _authorizedConnected;  // o IP autorizado está conectado
    private volatile int _connections;
    private System.Windows.Forms.NotifyIcon _tray;
    private Task<bool> _ndiReady;
    private readonly AudioCapture _audio = new();
    private List<(string Id, string Name)> _audioDevices = new();
    private bool _exiting;
    private IntPtr _black = IntPtr.Zero;
    private int _blackSize;
    private string _updateUrl = "";
    private bool _loading = true;

    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = UpdateService.CurrentVersion;
        // A inicialização do NDI pode demorar; roda fora da thread da janela para não travar a barra de tarefas.
        _ndiReady = Task.Run(NdiSender.InitializeRuntime);

        LoadSettings();
        ThemeService.Apply(_settings.Theme);
        ApplyLanguage();
        SourceInitialized += (_, _) => TitleBar.Apply(this, ThemeService.IsLight(_settings.Theme));
        SetupTray();

        // Enter (ou sair do campo) salva o nome da fonte e o IP autorizado.
        SourceNameBox.KeyDown += TextField_KeyDown;
        AuthorizedIpBox.KeyDown += TextField_KeyDown;
        SourceNameBox.LostFocus += (_, _) => SaveSettings();
        AuthorizedIpBox.LostFocus += (_, _) => SaveSettings();
        Loaded += (_, _) =>
        {
            // Opção "ativar ao abrir": só age se o driver estiver instalado e a tela ainda não estiver ativa.
            if (_settings.ActivateVirtualOnStart && VirtualDisplay.IsInstalled())
            {
                var on = Display.TryFindVirtual(out _, out var active) && active;
                if (!on) RunElevated("--enable-virtual-driver");
                RefreshVirtualState();
            }
        };
        RefreshTargets();
        RefreshVirtualState();
        SetStatus("Pronto para transmitir", "Nenhum receptor conectado.");
        _loading = false;

        if (_settings.CheckUpdatesOnStart) _ = CheckUpdateAsync(manual: false);
        // Ao abrir a janela (não no construtor), para o aviso aparecer depois que ela estiver na tela.
        Loaded += (_, _) => { if (!NdiSender.RuntimeInstalled()) ShowMissingRuntime(askOnOpen: true); };
    }

    // Aviso do NDI Runtime: ao abrir o programa e, de novo, ao tentar transmitir sem ele.
    private void ShowMissingRuntime(bool askOnOpen)
    {
        SetStatus("NDI Runtime não encontrado", "Instale o NDI Runtime (gratuito) para transmitir.");
        if (!askOnOpen) return;
        if (MessageBox.Show(this, Loc.T("Para transmitir, instale o NDI Runtime (gratuito). Ver o passo a passo no GitHub?"),
                "ZL Transmitter", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            OpenGuide();
    }

    private static void OpenGuide() => Process.Start(new ProcessStartInfo(NdiSender.GuideUrl) { UseShellExecute = true });

    // ---------- idioma ----------
    // Textos da tela guardados no português original, para poder traduzir de novo a qualquer momento.
    private readonly Dictionary<object, string> _originals = new();
    private readonly Dictionary<object, string> _tipOriginals = new();
    private static readonly HashSet<string> DynamicNames = new()
    {
        "VersionText", "AboutVersionText", "UpdateText", "DetailText", "StatusText", "VirtualStateText",
        "VirtualViewStatus", "VirtualMainButton", "HideButton", "StartButton", "ReleaseButton",
    };
    private string _statusKey = "Pronto para transmitir";
    private string _detailKey = "Nenhum receptor conectado.";
    private object[] _detailArgs = Array.Empty<object>();
    private string _updateKey = "";
    private object[] _updateArgs = Array.Empty<object>();

    private void ApplyLanguage()
    {
        Loc.Lang = _settings.Language;
        Localize(this);
        RefreshLocalizedState();
    }

    private void Localize(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            var dynamic = child is FrameworkElement fe && !string.IsNullOrEmpty(fe.Name) && DynamicNames.Contains(fe.Name);
            if (!dynamic) TranslateElement(child);
            Localize(child);
        }
    }

    private void TranslateElement(DependencyObject child)
    {
        // Um TextBlock com Text="..." no XAML tem 1 Run em Inlines; só pulamos os que têm texto em vários trechos.
        if (child is TextBlock tb && tb.Inlines.Count <= 1 && tb.Text.Length > 0)
            tb.Text = Loc.T(Original(_originals, tb, tb.Text));
        else if (child is ContentControl cc && cc.Content is string s && s.Length > 0)
            cc.Content = Loc.T(Original(_originals, cc, s));

        if (child is FrameworkElement el && el.ToolTip is string tip && tip.Length > 0)
            el.ToolTip = Loc.T(Original(_tipOriginals, el, tip));
    }

    private static string Original(Dictionary<object, string> store, object key, string current)
    {
        if (!store.TryGetValue(key, out var pt)) store[key] = pt = current;
        return pt;
    }

    private void RefreshLocalizedState()
    {
        AboutVersionText.Text = Loc.T("Versão {0}", UpdateService.CurrentVersion);
        RefreshButtonLabels();
        RefreshVirtualState();
        SetStatus(_statusKey, _detailKey, _detailArgs);
        UpdateText.Text = _updateKey.Length > 0
            ? Loc.T(_updateKey, _updateArgs)
            : Loc.T("Você está usando a versão {0}.", UpdateService.CurrentVersion);
        RebuildTrayMenu();
    }

    private void RefreshButtonLabels()
    {
        StartButton.Content = Loc.T(_running ? "Parar transmissão" : "Iniciar transmissão");
        ReleaseButton.Content = Loc.T(_released ? "Bloquear imagem" : "Liberar imagem");
        HideButton.Content = Loc.T(_manualHidden ? "Mostrar imagem" : "Ocultar imagem");
    }

    private void SetUpdateText(string key, params object[] args)
    {
        _updateKey = key;
        _updateArgs = args;
        UpdateText.Text = Loc.T(key, args);
    }

    private void Lang_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.Language = LangEn.IsChecked == true ? "en" : LangEs.IsChecked == true ? "es" : "pt";
        SaveSettings();
        ApplyLanguage();
    }

    // ---------- navegação entre telas ----------
    private void ShowView(UIElement view)
    {
        MainView.Visibility = view == MainView ? Visibility.Visible : Visibility.Collapsed;
        HelpView.Visibility = view == HelpView ? Visibility.Visible : Visibility.Collapsed;
        VirtualView.Visibility = view == VirtualView ? Visibility.Visible : Visibility.Collapsed;
        AboutView.Visibility = view == AboutView ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowHelp_Click(object sender, RoutedEventArgs e) => ShowView(HelpView);
    private void ShowAbout_Click(object sender, RoutedEventArgs e) => ShowView(AboutView);
    private void BackToMain_Click(object sender, RoutedEventArgs e) => ShowView(MainView);

    // ---------- tema ----------
    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.Theme = ThemeDark.IsChecked == true ? "dark" : ThemeLight.IsChecked == true ? "light" : "system";
        ThemeService.Apply(_settings.Theme);
        TitleBar.Apply(this, ThemeService.IsLight(_settings.Theme));
        SaveSettings();
    }

    // ---------- configurações ----------
    private void LoadSettings()
    {
        SourceNameBox.Text = _settings.SourceName;
        CaptureKindBox.SelectedIndex = _settings.CaptureKind == "Janela" ? 1 : 0;
        FpsBox.SelectedIndex = _settings.Fps == 30 ? 0 : 1;
        CursorBox.IsChecked = _settings.ShowCursor;
        ProtectedModeBox.IsChecked = _settings.ProtectedMode;
        QuickModeBox.IsChecked = !_settings.ProtectedMode;
        AllowWhatsAppBox.IsChecked = _settings.AllowWhatsApp;
        AllowTelegramBox.IsChecked = _settings.AllowTelegram;
        AuthorizedIpBox.Text = _settings.AuthorizedIp;
        DisableOnExitBox.IsChecked = _settings.DisableVirtualOnExit;
        ActivateOnStartBox.IsChecked = _settings.ActivateVirtualOnStart;
        AudioEnabledBox.IsChecked = _settings.AudioEnabled;
        RefreshAudioDevices();
        CheckOnOpenBox.IsChecked = _settings.CheckUpdatesOnStart;
        StartWithWindowsBox.IsChecked = Autostart.IsEnabled();
        LangPt.IsChecked = _settings.Language == "pt";
        LangEn.IsChecked = _settings.Language == "en";
        LangEs.IsChecked = _settings.Language == "es";
        ThemeDark.IsChecked = _settings.Theme == "dark";
        ThemeLight.IsChecked = _settings.Theme == "light";
        ThemeSystem.IsChecked = _settings.Theme == "system";
        ReleaseButton.IsEnabled = _settings.ProtectedMode && _running;
        IpPanel.Visibility = _settings.ProtectedMode ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SaveSettings()
    {
        if (_loading) return;
        _settings.SourceName = SourceNameBox.Text.Trim();
        _settings.CaptureKind = CaptureKindBox.SelectedIndex == 1 ? "Janela" : "Monitor";
        _settings.Fps = FpsBox.SelectedIndex == 0 ? 30 : 60;
        _settings.ShowCursor = CursorBox.IsChecked == true;
        _settings.ProtectedMode = ProtectedModeBox.IsChecked == true;
        _settings.AllowWhatsApp = AllowWhatsAppBox.IsChecked == true;
        _settings.AllowTelegram = AllowTelegramBox.IsChecked == true;
        _settings.AuthorizedIp = AuthorizedIpBox.Text.Trim();
        _settings.DisableVirtualOnExit = DisableOnExitBox.IsChecked == true;
        _settings.ActivateVirtualOnStart = ActivateOnStartBox.IsChecked == true;
        _settings.AudioEnabled = AudioEnabledBox.IsChecked == true;
        var audioIndex = AudioDeviceBox.SelectedIndex;
        if (audioIndex >= 0 && audioIndex < _audioDevices.Count) _settings.AudioDeviceId = _audioDevices[audioIndex].Id;
        _settings.CheckUpdatesOnStart = CheckOnOpenBox.IsChecked == true;
        try { _settings.Save(); } catch { /* pasta sem permissão: segue sem salvar */ }
    }

    private void ModeBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || ProtectedModeBox is null) return;
        var protectedOn = ProtectedModeBox.IsChecked == true;
        IpPanel.Visibility = protectedOn ? Visibility.Visible : Visibility.Collapsed;
        ReleaseButton.IsEnabled = protectedOn && _running;
    }

    private void CheckOnOpenBox_Changed(object sender, RoutedEventArgs e) { if (!_loading) SaveSettings(); }

    private void StartWithWindows_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.StartWithWindows = StartWithWindowsBox.IsChecked == true;
        try { Autostart.Set(_settings.StartWithWindows); }
        catch { SetStatus("Não foi possível alterar a inicialização", "Tente de novo ou verifique as permissões do Windows."); }
        SaveSettings();
    }
    private void DisableOnExitBox_Changed(object sender, RoutedEventArgs e) { if (!_loading) SaveSettings(); }
    private void ActivateOnStartBox_Changed(object sender, RoutedEventArgs e) { if (!_loading) SaveSettings(); }

    // ---------- áudio ----------
    private void RefreshAudioDevices()
    {
        _audioDevices = AudioCapture.OutputDevices();
        AudioDeviceBox.Items.Clear();
        foreach (var d in _audioDevices) AudioDeviceBox.Items.Add(d.Name);
        var index = _audioDevices.FindIndex(d => d.Id == _settings.AudioDeviceId);
        if (index < 0) index = _audioDevices.FindIndex(d => d.Id == AudioCapture.DefaultOutputId());
        AudioDeviceBox.SelectedIndex = index;
    }

    private void Audio_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        RestartAudioIfRunning();
    }

    private void AudioDeviceBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        SaveSettings();
        RestartAudioIfRunning();
    }

    // Troca de saída ou de opção enquanto transmite: recomeça a captura de áudio.
    private void RestartAudioIfRunning()
    {
        if (!_running) return;
        if (AudioEnabledBox.IsChecked == true) StartAudioCapture();
        else _audio.Stop();
    }

    private void StartAudioCapture()
    {
        var index = AudioDeviceBox.SelectedIndex;
        var id = index >= 0 && index < _audioDevices.Count ? _audioDevices[index].Id : "";
        if (!_audio.Start(id))
            SetStatus("Áudio não disponível nesta saída", "O formato de áudio desta saída não é suportado. O vídeo continua sendo enviado.");
    }

    private void TextField_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter) return;
        SaveSettings();
        e.Handled = true;
        // Tira o foco do campo, para a pessoa ver que foi salvo.
        System.Windows.Input.Keyboard.ClearFocus();
    }

    // ---------- fontes ----------
    private void RefreshTargets()
    {
        TargetBox.Items.Clear();
        _windows.Clear();
        if (CaptureKindBox.SelectedIndex == 1)
        {
            Win32.EnumWindows((hwnd, _) =>
            {
                if (!Win32.IsWindowVisible(hwnd)) return true;
                var len = Win32.GetWindowTextLength(hwnd);
                if (len <= 0) return true;
                var sb = new System.Text.StringBuilder(len + 1);
                Win32.GetWindowText(hwnd, sb, sb.Capacity);
                var title = sb.ToString();
                if (title == "ZL Transmitter") return true;
                _windows.Add((hwnd, title));
                return true;
            }, IntPtr.Zero);
            foreach (var w in _windows) TargetBox.Items.Add(w.Title);
        }
        else
        {
            var screens = Screen.AllScreens;
            for (var i = 0; i < screens.Length; i++)
            {
                var b = screens[i].Bounds;
                var primary = screens[i].Primary ? " " + Loc.T("(principal)") : "";
                TargetBox.Items.Add(Loc.T("Monitor {0} · {1}×{2}{3}", i + 1, b.Width, b.Height, primary));
            }
        }
        if (TargetBox.Items.Count > 0) TargetBox.SelectedIndex = 0;
        RefreshVirtualState();
    }

    private void CaptureKindBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_loading) RefreshTargets();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e) => RefreshTargets();

    private bool ApplySelectedTarget()
    {
        if (TargetBox.SelectedIndex < 0) return false;
        if (CaptureKindBox.SelectedIndex == 1)
        {
            if (TargetBox.SelectedIndex >= _windows.Count) return false;
            _capture.SetWindow(_windows[TargetBox.SelectedIndex].Hwnd);
        }
        else
        {
            var screens = Screen.AllScreens;
            if (TargetBox.SelectedIndex >= screens.Length) return false;
            _capture.SetMonitor(screens[TargetBox.SelectedIndex]);
        }
        _capture.ShowCursor = CursorBox.IsChecked == true;
        return true;
    }

    // ---------- transmissão ----------
    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        if (_running) { StopTransmission(); return; }
        StartTransmission();
    }

    private void StartTransmission()
    {
        if (ProtectedModeBox.IsChecked == true && !System.Net.IPAddress.TryParse(AuthorizedIpBox.Text.Trim(), out _))
        {
            MessageBox.Show(this, Loc.T("No modo protegido, informe o IP do computador que pode receber."), "ZL Transmitter");
            return;
        }
        SaveSettings();
        var name = SourceNameBox.Text.Trim();
        if (name.Length == 0) { MessageBox.Show(this, Loc.T("Informe um nome para a fonte NDI."), "ZL Transmitter"); return; }
        if (!ApplySelectedTarget()) { MessageBox.Show(this, Loc.T("Selecione uma fonte de captura válida."), "ZL Transmitter"); return; }
        if (!_ndiReady.GetAwaiter().GetResult() || !_sender.Open(name))
        {
            if (!NdiSender.RuntimeInstalled())
            {
                ShowMissingRuntime(askOnOpen: true);
            }
            else
            {
                SetStatus("Erro ao iniciar o envio NDI", "Verifique se o NDI Runtime está instalado e tente de novo.");
            }
            return;
        }

        _released = false;
        _additionalLock = false;
        _running = true;
        if (AudioEnabledBox.IsChecked == true) StartAudioCapture();
        RefreshButtonLabels();
        ReleaseButton.IsEnabled = _settings.ProtectedMode;
        CaptureKindBox.IsEnabled = FpsBox.IsEnabled = TargetBox.IsEnabled = SourceNameBox.IsEnabled = false;

        _worker = new Thread(SendLoop) { IsBackground = true, Name = "NDI send" };
        _worker.Start();
    }

    private void StopTransmission()
    {
        _running = false;
        _worker?.Join(2000);
        _audio.Stop();
        _sender.Close();
        _released = false;
        RefreshButtonLabels();
        ReleaseButton.IsEnabled = false;
        CaptureKindBox.IsEnabled = FpsBox.IsEnabled = TargetBox.IsEnabled = SourceNameBox.IsEnabled = true;
        SetStatus("Pronto para transmitir", "Nenhum receptor conectado.");
    }

    private void ReleaseButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_running || !_settings.ProtectedMode) return;
        if (!_released && (_additionalLock || !_authorizedConnected))
        {
            MessageBox.Show(this, _additionalLock
                ? "Outro computador está conectado. Desconecte-o antes de liberar."
                : "O receptor do IP autorizado ainda não está conectado.", "ZL Transmitter");
            return;
        }
        _released = !_released;
        ReleaseButton.Content = _released ? "Bloquear imagem" : "Liberar imagem";
    }

    private void HideButton_Click(object sender, RoutedEventArgs e)
    {
        _manualHidden = !_manualHidden;
        HideButton.Content = _manualHidden ? "Mostrar imagem" : "Ocultar imagem";
        if (!_running) return;
        SetStatus(_manualHidden ? "Privacidade manual · imagem oculta" : "Transmitindo", "");
    }

    private void SendLoop()
    {
        var clock = Stopwatch.StartNew();
        var connectionsAt = TimeSpan.Zero;
        var fps = _settings.Fps <= 0 ? 60 : _settings.Fps;
        var frameTime = TimeSpan.FromSeconds(1.0 / fps);
        var next = TimeSpan.Zero;
        var allowWa = false;
        var allowTg = false;

        while (_running)
        {
            if (clock.Elapsed - connectionsAt > TimeSpan.FromSeconds(1))
            {
                _connections = _sender.Connections();
                connectionsAt = clock.Elapsed;
                CheckReceivers();
                Dispatcher.Invoke(() =>
                {
                    allowWa = AllowWhatsAppBox.IsChecked == true;
                    allowTg = AllowTelegramBox.IsChecked == true;
                });
                if (_settings.ProtectedMode && _additionalLock)
                {
                    _released = false;
                    Dispatch(RefreshButtonLabels);
                }
            }

            // Áudio: envia o que a captura juntou desde o último quadro.
            while (_audio.Chunks.TryDequeue(out var chunk))
                _sender.SendAudio(chunk.Planar, chunk.Channels, chunk.Samples, chunk.SampleRate);

            var bounds = _capture.Bounds;
            var sendBlack = _manualHidden;
            var locked = false;
            string status;
            string detail;
            object[] detailArgs = Array.Empty<object>();

            if (sendBlack)
            {
                status = "Privacidade manual · imagem oculta";
                detail = "A imagem não está sendo enviada.";
            }
            else if (_capture.Kind == CaptureKind.Monitor && PrivacyGuard.IsPrivateAppVisible(bounds, allowWa, allowTg))
            {
                sendBlack = true;
                locked = true;
                status = "Conteúdo protegido";
                detail = "Um app privado está aberto no monitor. Envio bloqueado.";
            }
            else if (_settings.ProtectedMode && (!_released || !_authorizedConnected))
            {
                sendBlack = true;
                locked = true;
                status = _additionalLock ? "Bloqueada · outro IP conectado"
                    : !_authorizedConnected ? "Aguardando o IP autorizado"
                    : "Aguardando liberação";
                if (_additionalLock) detail = "Outro computador tentou receber. Remova-o e clique em Liberar imagem.";
                else if (!_authorizedConnected)
                {
                    detail = "Conecte o receptor do IP {0}.";
                    detailArgs = new object[] { _settings.AuthorizedIp };
                }
                else detail = "Clique em Liberar imagem para enviar.";
            }
            else
            {
                status = "Transmitindo";
                if (_connections > 0)
                {
                    detail = "{0} receptor(es) conectado(s).";
                    detailArgs = new object[] { _connections };
                }
                else detail = "Ativa · sem receptor.";
            }

            if (sendBlack)
            {
                if (locked) SendLocked(bounds);
                else SendBlack(bounds);
            }
            else
            {
                var sent = _capture.Grab((pixels, w, h) => _sender.SendFrame(pixels, w, h, fps));
                if (!sent)
                {
                    status = "Fonte indisponível";
                    detail = "A janela ou o monitor escolhido não está mais disponível.";
                }
            }

            var s = status;
            var d = detail;
            var da = detailArgs;
            Dispatch(() => SetStatus(s, d, da));

            next += frameTime;
            var wait = next - clock.Elapsed;
            if (wait > TimeSpan.Zero) Thread.Sleep(wait);
            else if (wait < -TimeSpan.FromSeconds(1)) next = clock.Elapsed;
        }
    }

    // Verifica a cada segundo quais computadores estão conectados às portas NDI (5960–5999).
    // Detecta um IP diferente do autorizado e para o envio. Não bloqueia no firewall.
    private void CheckReceivers()
    {
        if (!_settings.ProtectedMode || !System.Net.IPAddress.TryParse(_settings.AuthorizedIp, out var authorized))
        {
            _authorizedConnected = false;
            _additionalLock = false;
            return;
        }

        var connections = System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties()
            .GetActiveTcpConnections()
            .Where(c => c.State == System.Net.NetworkInformation.TcpState.Established
                        && c.LocalEndPoint.Port >= 5960 && c.LocalEndPoint.Port <= 5999)
            .ToList();

        _authorizedConnected = connections.Any(c => c.RemoteEndPoint.Address.Equals(authorized));
        var other = connections.Any(c => !c.RemoteEndPoint.Address.Equals(authorized));
        if (other)
        {
            _additionalLock = true;
            _released = false;
        }
        else
        {
            _additionalLock = false;
        }
    }

    // Quadro de "Tela bloqueada" (privacidade ou modo protegido). Gerado uma vez por tamanho.
    private IntPtr _locked = IntPtr.Zero;
    private int _lockedSize;
    private string _lockedLang = "";

    private void SendLocked(Rectangle bounds)
    {
        var w = Math.Max(2, bounds.Width);
        var h = Math.Max(2, bounds.Height);
        var size = w * h * 4;
        if (_locked == IntPtr.Zero || _lockedSize != size || _lockedLang != Loc.Lang)
        {
            if (_locked != IntPtr.Zero) Marshal.FreeHGlobal(_locked);
            _locked = Marshal.AllocHGlobal(size);
            _lockedSize = size;
            _lockedLang = Loc.Lang;
            RenderLockedFrame(_locked, w, h);
        }
        _sender.SendFrame(_locked, w, h, _settings.Fps <= 0 ? 60 : _settings.Fps);
    }

    private static void RenderLockedFrame(IntPtr dest, int w, int h)
    {
        using var bmp = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.Clear(System.Drawing.Color.FromArgb(0x0B, 0x11, 0x18));
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using var title = new System.Drawing.Font("Segoe UI", Math.Max(20f, h / 16f), System.Drawing.FontStyle.Bold);
            using var sub = new System.Drawing.Font("Segoe UI", Math.Max(11f, h / 45f));
            var titleText = Loc.T("Tela bloqueada");
            var subText = Loc.T("Conteúdo protegido. O envio está pausado.");
            var titleSize = g.MeasureString(titleText, title);
            var subSize = g.MeasureString(subText, sub);
            var y = (h - titleSize.Height - subSize.Height) / 2f;
            g.DrawString(titleText, title, System.Drawing.Brushes.White, (w - titleSize.Width) / 2f, y);
            g.DrawString(subText, sub, System.Drawing.Brushes.Silver,
                (w - subSize.Width) / 2f, y + titleSize.Height + 8);
        }

        var data = bmp.LockBits(new System.Drawing.Rectangle(0, 0, w, h),
            System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        try
        {
            var row = new byte[w * 4];
            for (var y = 0; y < h; y++)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, w * 4);
                Marshal.Copy(row, 0, IntPtr.Add(dest, y * w * 4), w * 4);
            }
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    private void SendBlack(Rectangle bounds)
    {
        var w = Math.Max(2, bounds.Width);
        var h = Math.Max(2, bounds.Height);
        var size = w * h * 4;
        if (_black == IntPtr.Zero || _blackSize != size)
        {
            if (_black != IntPtr.Zero) Marshal.FreeHGlobal(_black);
            _black = Marshal.AllocHGlobal(size);
            Marshal.Copy(new byte[size], 0, _black, size);
            _blackSize = size;
        }
        _sender.SendFrame(_black, w, h, _settings.Fps <= 0 ? 60 : _settings.Fps);
    }

    private void Dispatch(Action action) => Dispatcher.BeginInvoke(action);


    // Recebe os textos em português (chaves) e traduz para o idioma atual; guarda as chaves para trocar de idioma depois.
    private void SetStatus(string status, string detail, params object[] args)
    {
        _statusKey = status;
        _detailKey = detail;
        _detailArgs = args;
        StatusText.Text = Loc.T(status);
        DetailText.Text = Loc.T(detail, args);
        StatusLed.Fill = (Brush)FindResource(_running && status == "Transmitindo" ? "OkBrush" : "MutBrush");
    }

    // ---------- tela virtual ----------
    private void RefreshVirtualState()
    {
        if (VirtualStateText is null) return;
        var installed = VirtualDisplay.IsInstalled();
        var found = Display.TryFindVirtual(out _, out var active);

        var on = found && active;
        string text;
        if (!installed)
        {
            text = Loc.T("Driver não instalado");
            VirtualMainButton.Content = Loc.T("Instalar driver");
        }
        else
        {
            text = Loc.T(on ? "Tela virtual ativada" : "Tela virtual desativada");
            VirtualMainButton.Content = Loc.T("Configurar tela virtual");
        }
        VirtualStateText.Text = text;
        VirtualLed.Fill = (Brush)FindResource(on ? "OkBrush" : "MutBrush");

        // Mesmo estado, na aba de configuração.
        VirtualViewStatus.Text = text;
        VirtualViewLed.Fill = (Brush)FindResource(on ? "OkBrush" : "MutBrush");
        ActivateVirtualButton.IsEnabled = installed && !on;
        DeactivateVirtualButton.IsEnabled = installed && on;
        WindowSendPanel.Visibility = CaptureKindBox.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void VirtualMainButton_Click(object sender, RoutedEventArgs e)
    {
        if (!VirtualDisplay.IsInstalled())
        {
            var code = RunElevated("--install-virtual-driver");
            RefreshVirtualState();
            if (code is null) return;
            MessageBox.Show(this, code switch
            {
                0 => "Driver instalado. Agora você pode ativar a tela virtual.",
                3010 => "Reinicie o Windows para concluir a instalação da tela virtual.",
                _ => "Não foi possível instalar a tela virtual. O motivo está registrado em:\n" + VirtualDisplay.LogPath,
            }, "Tela virtual");
            return;
        }
        ShowView(VirtualView);
    }

    private void ActivateVirtual_Click(object sender, RoutedEventArgs e)
    {
        var code = RunElevated("--enable-virtual-driver");
        RefreshVirtualState();
        if (code != 0)
            MessageBox.Show(this, Loc.T("Não foi possível ativar a tela virtual. Os detalhes estão em:\n{0}", VirtualDisplay.LogPath), "Tela virtual");
    }

    private void DeactivateVirtual_Click(object sender, RoutedEventArgs e)
    {
        var code = RunElevated("--disable-virtual-driver");
        RefreshVirtualState();
        if (code != 0)
            MessageBox.Show(this, Loc.T("Não foi possível desativar a tela virtual. Os detalhes estão em:\n{0}", VirtualDisplay.LogPath), "Tela virtual");
    }

    // Chamado quando outra abertura do programa tenta iniciar: mostra esta janela.
    public void ShowFromExternal() => ShowFromTray();

    private void RemoveVirtual_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this,
                "Remover o driver? A tela virtual deixará de aparecer para o Windows e para outros aplicativos.",
                "Tela virtual", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var code = RunElevated("--remove-virtual-driver");
        RefreshVirtualState();
        if (code == 0) MessageBox.Show(this, Loc.T("Driver removido."), "Tela virtual");
    }

    // Envia a janela escolhida para o monitor virtual.
    private void SendWindowButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedWindow(out var hwnd)) return;
        if (!Display.TryFindVirtual(out var name, out var active) || !active)
        {
            MessageBox.Show(this, Loc.T("Ative a tela virtual antes de enviar a janela."), "Tela virtual");
            return;
        }
        var screen = Screen.AllScreens.FirstOrDefault(s => s.DeviceName == name);
        if (screen is null) return;
        MoveWindowTo(hwnd, screen.Bounds);
    }

    // Traz a janela escolhida de volta para o monitor principal.
    private void BackWindowButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedWindow(out var hwnd)) return;
        var primary = Screen.PrimaryScreen;
        if (primary is null) return;
        MoveWindowTo(hwnd, primary.Bounds);
    }

    private bool TryGetSelectedWindow(out IntPtr hwnd)
    {
        hwnd = IntPtr.Zero;
        if (CaptureKindBox.SelectedIndex != 1 || TargetBox.SelectedIndex < 0 || TargetBox.SelectedIndex >= _windows.Count)
        {
            MessageBox.Show(this, Loc.T("Escolha uma janela em Fonte (modo Janela)."), "ZL Transmitter");
            return false;
        }
        hwnd = _windows[TargetBox.SelectedIndex].Hwnd;
        return true;
    }

    private static void MoveWindowTo(IntPtr hwnd, Rectangle area)
    {
        if (Display.IsZoomed(hwnd)) Display.ShowWindow(hwnd, Display.SW_RESTORE);
        if (!Win32.GetWindowRect(hwnd, out var r)) return;
        var width = Math.Min(r.Right - r.Left, area.Width);
        var height = Math.Min(r.Bottom - r.Top, area.Height);
        Display.SetWindowPos(hwnd, IntPtr.Zero, area.Left + 40, area.Top + 40, width, height,
            Display.SWP_NOZORDER | Display.SWP_SHOWWINDOW);
    }

    // Chama este mesmo programa com permissão de administrador (UAC) e devolve o código de saída.
    private static int? RunElevated(string argument)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = Environment.ProcessPath,
                Arguments = argument,
                Verb = "runas",
                UseShellExecute = true,
            });
            if (p is null) return null;
            p.WaitForExit();
            return p.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null; // o usuário recusou o UAC
        }
    }

    // ---------- atualizações ----------
    private void CheckUpdate_Click(object sender, RoutedEventArgs e) => _ = CheckUpdateAsync(manual: true);

    private async Task CheckUpdateAsync(bool manual)
    {
        if (manual)
        {
            CheckUpdateButton.IsEnabled = false;
            SetUpdateText("Procurando…");
        }
        var result = await UpdateService.CheckAsync();
        CheckUpdateButton.IsEnabled = true;

        switch (result.State)
        {
            case UpdateState.Available:
                _updateUrl = result.Url;
                SetUpdateText("Versão nova disponível: {0} (você está usando a {1}).", result.LatestVersion, UpdateService.CurrentVersion);
                UpdateNowButton.Visibility = Visibility.Visible;
                DetailText.Text = Loc.T("Nova versão disponível: {0}. Veja em Sobre.", result.LatestVersion);
                break;
            case UpdateState.UpToDate:
                UpdateNowButton.Visibility = Visibility.Collapsed;
                if (manual) SetUpdateText("Você está na versão mais recente.");
                break;
            case UpdateState.NoConnection:
                if (manual) SetUpdateText("Sem conexão com a internet. Conecte-se e tente de novo.");
                break;
            case UpdateState.NoReleases:
                UpdateNowButton.Visibility = Visibility.Collapsed;
                if (manual) SetUpdateText("Ainda não há versões publicadas para verificar.");
                break;
            case UpdateState.Failed:
                if (manual) SetUpdateText("Não foi possível procurar agora. Tente de novo mais tarde.");
                break;
        }
    }

    private void UpdateNow_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_updateUrl)) return;
        Process.Start(new ProcessStartInfo(_updateUrl) { UseShellExecute = true });
    }

    // ---------- links e licenças ----------
    private void Site_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("https://1bytelabs.com.br") { UseShellExecute = true });

    private void Support_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("https://livepix.gg/1bytelabs") { UseShellExecute = true });

    private void Licenses_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            Loc.T("ZL Transmitter\n\nNDI® é uma tecnologia da Vizrt NDI AB, usada sob o SDK NDI. NDI® é uma marca registrada da Vizrt NDI AB. Este programa não tem parceria nem é afiliado à Vizrt NDI AB.\n\nTela virtual: VirtualDrivers Virtual-Display-Driver (MttVDD), licença MIT.\n\nO NDI Runtime não vem com o programa: ele é instalado à parte, pelo link oficial da Vizrt NDI AB."),
            Loc.T("Licenças"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ---------- bandeja ----------
    private void SetupTray()
    {
        _tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? ""),
            Text = "ZL Transmitter",
            Visible = true,
        };
        _tray.ContextMenuStrip = BuildTrayMenu();
        _tray.DoubleClick += (_, _) => Dispatch(ShowFromTray);
    }

    // Menu da bandeja no idioma atual.
    private System.Windows.Forms.ContextMenuStrip BuildTrayMenu()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add(Loc.T("Mostrar"), null, (_, _) => Dispatch(ShowFromTray));
        menu.Items.Add(Loc.T("Ocultar"), null, (_, _) => Dispatch(HideToTray));
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add(Loc.T("Sair"), null, (_, _) => Dispatch(ExitFromTray));
        return menu;
    }

    private void RebuildTrayMenu()
    {
        if (_tray is null) return;
        var old = _tray.ContextMenuStrip;
        _tray.ContextMenuStrip = BuildTrayMenu();
        old?.Dispose();
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void HideToTray() => Hide();

    private void ExitFromTray()
    {
        _exiting = true;
        Close();
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        // Fechar a janela só esconde o programa na bandeja. A transmissão continua.
        // Para encerrar de verdade, use Sair no menu da bandeja.
        if (!_exiting)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        if (_running) StopTransmission();
        SaveSettings();
        if (_settings.DisableVirtualOnExit) RunElevated("--disable-virtual-driver");
        _tray?.Dispose();
        _audio.Dispose();
        _capture.Dispose();
        _sender.Dispose();
        if (_black != IntPtr.Zero) Marshal.FreeHGlobal(_black);
        NdiNative.NDIlib_destroy();
    }
}
