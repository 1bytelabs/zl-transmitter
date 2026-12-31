using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ZLReceiver.Native;
using ZLReceiver.Services;
using WinForms = System.Windows.Forms;

namespace ZLReceiver;

public partial class MainWindow : Window
{
    private const string AppVersion = "0.1.0";

    private readonly ReceiverSettings _settings = ReceiverSettings.Load();
    private readonly NdiReceiver _rx = new NdiReceiver();
    private readonly AudioOutput _audio = new AudioOutput();
    private readonly List<NdiReceiver.SourceInfo> _sources = new List<NdiReceiver.SourceInfo>();
    private readonly System.Windows.Media.Brush _warn = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xD2, 0x99, 0x22));

    private OutputWindow _out;
    private WriteableBitmap _bmp;
    private bool _ready;          // falso até a janela carregar (ignora eventos da montagem)
    private bool _runtimeOk;
    private bool _connected;
    private volatile bool _playAudio = true;
    private volatile float _peak;          // maior amplitude desde a última atualização do medidor
    private long _lastLoudTick;            // último momento com áudio audível
    private int _frameCount;               // quadros recebidos desde a última medição de fps
    private readonly Stopwatch _fpsClock = Stopwatch.StartNew();
    private readonly DispatcherTimer _meterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };

    // Último status, guardado para ser retraduzido ao trocar de idioma.
    private string _statusKey = "Desconectado";
    private string _statusDot = "mut";
    private object[] _statusArgs = Array.Empty<object>();

    public MainWindow()
    {
        Loc.Lang = _settings.Language;
        InitializeComponent();
        _rx.VideoReceived += OnVideo;
        _rx.AudioReceived += OnAudio;
        _rx.ConnectionChanged += OnConnectionChanged;
        Loaded += OnLoaded;
        CropLayer.SizeChanged += (_, __) => UpdateCropOverlay();
        _meterTimer.Tick += (_, __) => UpdateMeter();
        _meterTimer.Start();
    }

    // ---------- inicialização ----------

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Cabe na área útil da tela (sem a barra de tarefas), inclusive em notebooks 1366×768.
        var work = SystemParameters.WorkArea;
        Width = Math.Min(Width, work.Width - 16);
        Height = Math.Min(Height, work.Height - 16);
        Left = work.Left + (work.Width - Width) / 2;
        Top = work.Top + (work.Height - Height) / 2;

        ThemeService.Apply(_settings.Theme);
        TitleBar.Apply(this, ThemeService.IsLight(_settings.Theme));

        LangPt.IsChecked = _settings.Language == "pt";
        LangEn.IsChecked = _settings.Language == "en";
        LangEs.IsChecked = _settings.Language == "es";
        ThemeDark.IsChecked = _settings.Theme == "dark";
        ThemeLight.IsChecked = _settings.Theme == "light";
        ThemeSystem.IsChecked = _settings.Theme == "system";

        AudioBox.IsChecked = _settings.PlayAudio;
        _playAudio = _settings.PlayAudio;
        CropLeft.Value = _settings.CropLeft;
        CropRight.Value = _settings.CropRight;
        CropTop.Value = _settings.CropTop;
        CropBottom.Value = _settings.CropBottom;
        ModeCut.IsChecked = _settings.CropMode != "shape";
        ModeShape.IsChecked = _settings.CropMode == "shape";
        FitStretchBox.IsChecked = _settings.ShapeFit == "stretch";
        VersionPill.Text = AppVersion;
        VolumeSlider.Value = _settings.Volume;
        _audio.Volume = _settings.Volume / 100f;
        ZoomSlider.ValueChanged += Zoom_Changed;
        VolumeSlider.ValueChanged += Volume_Changed;
        SelectRatio(_settings.ShapeRatio);
        ApplyCropMode();

        PopulateMonitors();
        ApplyLanguage();
        _ready = true;

        // O NDI Runtime não vem com o programa: se não estiver instalado, mostra o aviso na janela.
        _runtimeOk = NdiReceiver.RuntimeInstalled() && NdiReceiver.Initialize();
        ShowRuntimeState();
        if (_runtimeOk) RefreshSources();
    }

    private void ShowRuntimeState()
    {
        RuntimeNotice.Visibility = _runtimeOk ? Visibility.Collapsed : Visibility.Visible;
        if (_runtimeOk) SetStatus("Pronto para receber", "mut");
        else SetStatus("NDI Runtime não encontrado", "warn");
        RefreshButtons();
    }

    private void PopulateMonitors()
    {
        var screens = WinForms.Screen.AllScreens;
        MonitorBox.Items.Clear();
        for (var i = 0; i < screens.Length; i++)
            MonitorBox.Items.Add($"{i + 1} · {screens[i].Bounds.Width}×{screens[i].Bounds.Height}");
        if (screens.Length > 0)
            MonitorBox.SelectedIndex = Math.Clamp(_settings.MonitorIndex, 0, screens.Length - 1);
    }

    // ---------- textos e estado ----------

    private void ApplyLanguage()
    {
        SubText.Text = Loc.T("Recepção NDI");
        SupportBtn.Content = Loc.T("Apoiar projeto");
        HowBtn.Content = Loc.T("Como usar");
        AboutBtn.Content = Loc.T("Sobre");

        NoticeTitle.Text = Loc.T("NDI Runtime não encontrado");
        NoticeText.Text = Loc.T("Instale o NDI Runtime (gratuito) para receber.");
        NoticeBtn.Content = Loc.T("Ver como instalar");

        PreviewTitle.Text = Loc.T("Prévia");
        if (_bmp == null) PreviewText.Text = Loc.T("Selecione uma fonte NDI para iniciar");
        LostText.Text = Loc.T("Sinal interrompido · reconectando…");

        ConnTitle.Text = Loc.T("Conexão");
        SourceLabel.Text = Loc.T("Fonte NDI");
        MeterLabel.Text = Loc.T("Nível de áudio");
        CropTitle.Text = Loc.T("Recorte");
        CropLeftLabel.Text = Loc.T("Esquerda");
        CropRightLabel.Text = Loc.T("Direita");
        CropTopLabel.Text = Loc.T("Topo");
        CropBottomLabel.Text = Loc.T("Base");
        CropResetBtn.Content = Loc.T("Restaurar recorte");
        ModeCut.Content = Loc.T("Cortar partes");
        ModeShape.Content = Loc.T("Mudar formato");
        FitStretchBox.Content = Loc.T("Achatar imagem");
        FitHint.Text = Loc.T("Desligado: mantém a proporção, com faixas pretas. Ligado: estica para preencher.");
        ShapeFormatLbl.Text = Loc.T("Formato do telão");
        ChipManual.Content = Loc.T("Manual");
        ZoomResetBtn.Content = Loc.T("Restaurar");
        ZoomLbl.Text = $"{Loc.T("Zoom")} {(int)ZoomSlider.Value}%";
        VolLabel.Text = Loc.T("Volume");
        SearchHint.Text = _sources.Count == 0 ? Loc.T("Procurando fontes na rede local") : "";
        RefreshBtn.Content = Loc.T("Atualizar");

        OutTitle.Text = Loc.T("Saída para o telão");
        MonitorLabel.Text = Loc.T("Monitor de saída");
        AudioBox.Content = Loc.T("Reproduzir áudio");

        HowTitle.Text = Loc.T("COMO USAR");
        H1.Text = "1 · " + Loc.T("Instale o NDI Runtime");
        H1t.Text = Loc.T("Abra a página da última versão no GitHub e baixe o NDI Runtime gratuito. Ele é necessário para receber.");
        H2.Text = "2 · " + Loc.T("Abra o transmissor");
        H2t.Text = Loc.T("No outro computador, abra o ZL Transmitter e inicie a transmissão.");
        H3.Text = "3 · " + Loc.T("Escolha a fonte");
        H3t.Text = Loc.T("Clique em Atualizar e aguarde a fonte aparecer. Selecione e clique em Conectar.");
        H4.Text = "4 · " + Loc.T("Exiba no telão");
        H4t.Text = Loc.T("Escolha o monitor de saída e clique em Exibir telão. Para sair, pressione Esc.");
        HowBack.Content = Loc.T("Voltar");
        AboutBack.Content = Loc.T("Voltar");

        AboutVersion.Text = Loc.T("Versão {0}", AppVersion);
        AboutDesc.Text = Loc.T("Recebe a imagem por NDI na rede local e mostra em tela cheia no telão. Gratuito e de código aberto.");
        AboutTm.Text = Loc.T("NDI® é uma marca registrada da Vizrt NDI AB. Este programa não tem parceria nem é afiliado à Vizrt NDI AB.");
        UpdTitle.Text = Loc.T("Atualizações");
        UpdText.Text = Loc.T("Você está usando a versão {0}.", AppVersion);
        UpdBtn.Content = Loc.T("Procurar atualização");
        AutoTitle.Text = Loc.T("Procurar ao abrir o programa");
        AutoText.Text = Loc.T("Só avisa; nada é instalado sem você mandar.");
        SiteTitle.Text = Loc.T("Site");
        SupportTitle.Text = Loc.T("Apoiar o projeto");
        SupportSub.Text = Loc.T("Contribua pelo LivePix");
        LicTitle.Text = Loc.T("Licenças");
        LicSub.Text = Loc.T("Componentes usados");
        AboutFooter.Text = Loc.T("Um produto 1Byte Labs");

        SetStatus(_statusKey, _statusDot, _statusArgs);
        RefreshButtons();
    }

    // kind: "ok", "mut" ou "warn"
    private void SetStatus(string key, string kind, params object[] args)
    {
        _statusKey = key;
        _statusDot = kind;
        _statusArgs = args;
        StatusText.Text = Loc.T(key, args);
        StatusDot.Fill = Dot(kind);
    }

    private System.Windows.Media.Brush Dot(string kind)
    {
        if (kind == "warn") return _warn;
        return (System.Windows.Media.Brush)FindResource(kind == "ok" ? "OkBrush" : "MutBrush");
    }

    private void RefreshButtons()
    {
        ConnectBtn.Content = Loc.T(_connected ? "Desconectar" : "Conectar");
        ConnectBtn.IsEnabled = _runtimeOk && (_connected || _sources.Count > 0);
        RefreshBtn.IsEnabled = _runtimeOk && !_connected;
        ShowBtn.Content = Loc.T(_out != null ? "Fechar telão" : "Exibir telão");
        // "Exibir telão" só fica ativo depois de conectar; com o telão aberto, o botão serve para fechar.
        ShowBtn.IsEnabled = _connected || _out != null;
    }

    // ---------- fontes e conexão ----------

    private async void RefreshSources()
    {
        if (!_runtimeOk) return;
        RefreshBtn.IsEnabled = false;
        var previous = _settings.LastSource;
        var found = await Task.Run(() => _rx.FindSources(1500));

        _sources.Clear();
        _sources.AddRange(found);
        SourceBox.Items.Clear();
        foreach (var s in found) SourceBox.Items.Add(s.Name);

        if (found.Count > 0)
        {
            var idx = found.FindIndex(s => s.Name == previous);
            SourceBox.SelectedIndex = idx >= 0 ? idx : 0;
        }
        SearchHint.Text = found.Count == 0 ? Loc.T("Procurando fontes na rede local") : "";
        RefreshButtons();
    }

    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (_connected) { Disconnect(); return; }

        var i = SourceBox.SelectedIndex;
        if (i < 0 || i >= _sources.Count) return;
        var src = _sources[i];

        SetStatus("Conectando", "mut");
        if (!_rx.Connect(src))
        {
            SetStatus("Falha ao conectar", "warn");
            return;
        }

        _connected = true;
        _settings.LastSource = src.Name;
        _settings.Save();
        FonteText.Text = src.Name;
        SetStatus("Aguardando o primeiro quadro", "mut");
        RefreshButtons();
    }

    private void Disconnect()
    {
        _rx.Disconnect();
        _audio.Stop();
        _connected = false;
        _bmp = null;
        PreviewImage.Source = null;
        PreviewText.Visibility = Visibility.Visible;
        LostBanner.Visibility = Visibility.Collapsed;
        FonteText.Text = "";
        if (_out != null) _out.Close();
        SetStatus("Desconectado", "mut");
        RefreshButtons();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshSources();

    private void SourceBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_ready) RefreshButtons();
    }

    // ---------- quadros, áudio e sinal (chamados pela thread de recepção) ----------

    private void OnVideo(int w, int h, byte[] px)
    {
        System.Threading.Interlocked.Increment(ref _frameCount);
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_connected) return;
            if (_bmp == null || _bmp.PixelWidth != w || _bmp.PixelHeight != h)
            {
                _bmp = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr32, null);
            }
            _bmp.WritePixels(new Int32Rect(0, 0, w, h), px, w * 4, 0);
            RefreshFrame();
            PreviewText.Visibility = Visibility.Collapsed;
            if (LostBanner.Visibility != Visibility.Visible && _statusKey != "Conectado")
                SetStatus("Conectado", "ok");
        }));
    }

    private void OnAudio(int rate, int channels, float[] samples)
    {
        // O medidor sempre recebe o áudio, mesmo com "Reproduzir áudio" desmarcado.
        var peak = 0f;
        foreach (var v in samples) { var a = v < 0 ? -v : v; if (a > peak) peak = a; }
        if (peak > _peak) _peak = peak;
        if (_playAudio) _audio.Feed(rate, channels, samples);
    }

    // Atualiza a barra de nível e o aviso "Chegando áudio" / "Sem áudio".
    private void UpdateMeter()
    {
        // fps recebido: quadros contados no último segundo
        if (_fpsClock.ElapsedMilliseconds >= 1000)
        {
            var fps = System.Threading.Interlocked.Exchange(ref _frameCount, 0) / _fpsClock.Elapsed.TotalSeconds;
            FpsText.Text = _connected ? $"{Math.Round(fps)} fps" : "— fps";
            _fpsClock.Restart();
        }
        var peak = _peak;
        _peak = 0;
        var db = peak > 0 ? 20 * Math.Log10(peak) : -60;
        if (db < -60) db = -60;
        if (db > -45) _lastLoudTick = Environment.TickCount64;
        var fraction = (db + 60) / 60;
        if (MeterTrack.ActualWidth > 0) MeterFill.Width = MeterTrack.ActualWidth * fraction;
        var receiving = _connected && Environment.TickCount64 - _lastLoudTick < 1500;
        MeterState.Text = Loc.T(receiving ? "Chegando áudio" : "Sem áudio");
    }

    // Recorte: CroppedBitmap mostra só a parte escolhida; a janela de saída segue o mesmo recorte.
    private bool IsCut() => _settings.CropMode != "shape";

    // A prévia é um quadro 16:9 fixo (1600 x 900). As alças ficam sobre ele.
    // "Cortar partes": a área dentro das alças é o que vai para o telão.
    // "Mudar formato": a área dentro das alças é o formato da saída; a imagem inteira cabe nela.
    private const double PreviewW = 1600, PreviewH = 900;

    private void ApplyCropMode()
    {
        CropResetBtn.IsEnabled = true;
        FitPanel.Visibility = IsCut() ? Visibility.Collapsed : Visibility.Visible;
        CropLeft.IsEnabled = CropRight.IsEnabled = CropTop.IsEnabled = CropBottom.IsEnabled = true;
        UpdateCropOverlay();
    }

    private void CropMode_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.CropMode = ModeShape.IsChecked == true ? "shape" : "cut";
        _settings.Save();
        RefreshFrame();
        if (_out != null) { _out.SetFill(OutputStretch()); PlaceOutput(_out); }
    }

    // Formato escolhido: ajusta a área das alças para a proporção, centralizada.
    private void Ratio_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready || _syncing) return;
        var tag = (string)((System.Windows.Controls.RadioButton)sender).Tag;
        _settings.ShapeRatio = tag;
        if (tag != "manual")
        {
            var p = tag.Split(':');
            var r = double.Parse(p[0]) / double.Parse(p[1]);
            double fw, fh;
            if (r >= PreviewW / PreviewH) { fw = 1; fh = PreviewW / (r * PreviewH); }
            else { fh = 1; fw = r * PreviewH / PreviewW; }
            _settings.CropLeft = _settings.CropRight = (int)Math.Round((1 - fw) * 50);
            _settings.CropTop = _settings.CropBottom = (int)Math.Round((1 - fh) * 50);
            _syncing = true;
            SyncSliders();
            _syncing = false;
        }
        _settings.Save();
        RefreshFrame();
        if (_out != null) { _out.SetFill(OutputStretch()); PlaceOutput(_out); }
    }

    private void SelectRatio(string tag)
    {
        foreach (var c in RatioPanel.Children.OfType<System.Windows.Controls.RadioButton>())
            if ((string)c.Tag == tag) { c.IsChecked = true; return; }
    }

    private void Zoom_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        var z = ZoomSlider.Value / 100.0;
        PreviewGrid.RenderTransform = new ScaleTransform(z, z);
        ZoomLbl.Text = $"{Loc.T("Zoom")} {(int)ZoomSlider.Value}%";
    }

    private void Zoom_Reset_Click(object sender, RoutedEventArgs e) => ZoomSlider.Value = 100;

    private void Volume_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_ready) return;
        _audio.Volume = (float)(VolumeSlider.Value / 100.0);
        VolValue.Text = $"{(int)VolumeSlider.Value}%";
        _settings.Volume = (int)VolumeSlider.Value;
        _settings.Save();
    }

    // "Achatar" estica a imagem para preencher a área das alças; "Manter proporção" encaixa com faixas pretas.
    private void Fit_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.ShapeFit = FitStretchBox.IsChecked == true ? "stretch" : "keep";
        _settings.Save();
        RefreshFrame();
        if (_out != null) _out.SetFill(OutputStretch());
    }

    private System.Windows.Media.Stretch OutputStretch() =>
        IsCut() ? Stretch.UniformToFill : (_settings.ShapeFit == "stretch" ? Stretch.Fill : Stretch.Uniform);

    private System.Windows.Media.Stretch PreviewStretch() =>
        !IsCut() && _settings.ShapeFit == "stretch" ? Stretch.Fill : Stretch.Uniform;

    // Coloca a saída no monitor: tela cheia em "Cortar partes"; com a proporção da área das alças em "Mudar formato".
    private void PlaceOutput(OutputWindow win)
    {
        var screens = WinForms.Screen.AllScreens;
        var idx = Math.Max(0, MonitorBox.SelectedIndex);
        if (idx >= screens.Length) return;
        var b = screens[idx].Bounds;
        var scale = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double x = b.Left, y = b.Top, w = b.Width, h = b.Height;
        if (!IsCut())
        {
            var ratio = (100.0 - _settings.CropLeft - _settings.CropRight) * PreviewW
                      / ((100.0 - _settings.CropTop - _settings.CropBottom) * PreviewH);
            if (b.Width / (double)b.Height > ratio) w = b.Height * ratio;
            else h = b.Width / ratio;
            x = b.Left + (b.Width - w) / 2;
            y = b.Top + (b.Height - h) / 2;
        }
        win.PlaceOn(x / scale, y / scale, w / scale, h / scale);
    }

    private ImageSource Cropped()
    {
        if (!IsCut() || _bmp == null) return _bmp;
        int l = _settings.CropLeft, r = _settings.CropRight, t = _settings.CropTop, b = _settings.CropBottom;
        if (l + r == 0 && t + b == 0) return _bmp;
        var w = _bmp.PixelWidth;
        var h = _bmp.PixelHeight;
        var x = w * l / 100;
        var y = h * t / 100;
        var cw = Math.Min(Math.Max(1, w - w * (l + r) / 100), w - x);
        var ch = Math.Min(Math.Max(1, h - h * (t + b) / 100), h - y);
        return new CroppedBitmap(_bmp, new Int32Rect(x, y, cw, ch));
    }

    private void RefreshFrame()
    {
        if (_bmp == null) return;
        PreviewImage.Source = _bmp;
        PreviewImage.Stretch = PreviewStretch();
        // Cortar: a imagem ocupa a prévia. Mudar formato: a imagem fica dentro da área das alças.
        PreviewImage.Margin = IsCut()
            ? new Thickness(0)
            : new Thickness(_settings.CropLeft * PreviewW / 100, _settings.CropTop * PreviewH / 100,
                            _settings.CropRight * PreviewW / 100, _settings.CropBottom * PreviewH / 100);
        _out?.SetFrame(Cropped());
        UpdateCropOverlay();
    }

    private void Crop_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_ready || _syncing) return;
        _settings.CropLeft = (int)CropLeft.Value;
        _settings.CropRight = (int)CropRight.Value;
        _settings.CropTop = (int)CropTop.Value;
        _settings.CropBottom = (int)CropBottom.Value;
        _settings.Save();
        RefreshFrame();
    }

    // ---------- alças do recorte na prévia ----------
    private string _drag;                       // "TL", "T", ..., "MOVE" ou nulo
    private System.Windows.Point _dragStart;
    private int _sL, _sR, _sT, _sB;             // valores no início do arrasto
    private bool _syncing;                      // evita regravar quando os sliders são atualizados pela prévia

    private FrameworkElement[] CropVisuals => new FrameworkElement[]
        { CropBox, CropInfo, HandleTL, HandleTR, HandleBL, HandleBR, HandleT, HandleB, HandleL, HandleR };

    // Área de referência das alças: a imagem (cortar) ou a prévia inteira (mudar formato).
    private (double x, double y, double w, double h) RefRect()
    {
        if (!IsCut() || _bmp == null) return (0, 0, PreviewW, PreviewH);
        var s = Math.Min(PreviewW / _bmp.PixelWidth, PreviewH / _bmp.PixelHeight);
        var w = _bmp.PixelWidth * s;
        var h = _bmp.PixelHeight * s;
        return ((PreviewW - w) / 2, (PreviewH - h) / 2, w, h);
    }

    private void UpdateCropOverlay()
    {
        var vis = _bmp != null ? Visibility.Visible : Visibility.Collapsed;
        foreach (var el in CropVisuals) el.Visibility = vis;
        if (_bmp == null) return;
        var (rx, ry, rw, rh) = RefRect();
        var l = rx + rw * _settings.CropLeft / 100.0;
        var t = ry + rh * _settings.CropTop / 100.0;
        var r = rx + rw * (100 - _settings.CropRight) / 100.0;
        var b = ry + rh * (100 - _settings.CropBottom) / 100.0;
        Canvas.SetLeft(CropBox, l);
        Canvas.SetTop(CropBox, t);
        CropBox.Width = Math.Max(0, r - l);
        CropBox.Height = Math.Max(0, b - t);
        PlaceHandle(HandleTL, l, t);
        PlaceHandle(HandleTR, r, t);
        PlaceHandle(HandleBL, l, b);
        PlaceHandle(HandleBR, r, b);
        PlaceHandle(HandleT, (l + r) / 2, t);
        PlaceHandle(HandleB, (l + r) / 2, b);
        PlaceHandle(HandleL, l, (t + b) / 2);
        PlaceHandle(HandleR, r, (t + b) / 2);
        // Tamanho em pixels da área escolhida, mostrado no canto do recorte.
        int pw = _bmp.PixelWidth * (100 - _settings.CropLeft - _settings.CropRight) / 100;
        int ph = _bmp.PixelHeight * (100 - _settings.CropTop - _settings.CropBottom) / 100;
        CropInfoText.Text = $"{pw} × {ph} px";
        OutSizeText.Text = $"{Loc.T("Saída")} {pw} × {ph} px";
        var bw = _bmp.PixelWidth;
        var bh = _bmp.PixelHeight;
        CropLeftLabel.Text = $"{Loc.T("Esquerda")} · {bw * _settings.CropLeft / 100} px";
        CropRightLabel.Text = $"{Loc.T("Direita")} · {bw * _settings.CropRight / 100} px";
        CropTopLabel.Text = $"{Loc.T("Topo")} · {bh * _settings.CropTop / 100} px";
        CropBottomLabel.Text = $"{Loc.T("Base")} · {bh * _settings.CropBottom / 100} px";
        Canvas.SetLeft(CropInfo, l + 10);
        Canvas.SetTop(CropInfo, t + 10);
    }

    private static void PlaceHandle(FrameworkElement h, double cx, double cy)
    {
        Canvas.SetLeft(h, cx - h.Width / 2);
        Canvas.SetTop(h, cy - h.Height / 2);
    }

    private void Handle_Down(object sender, System.Windows.Input.MouseButtonEventArgs e)
        => StartDrag(((FrameworkElement)sender).Tag as string, e);

    private void Box_Down(object sender, System.Windows.Input.MouseButtonEventArgs e)
        => StartDrag("MOVE", e);

    private void StartDrag(string tag, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_bmp == null) return;
        _drag = tag;
        _dragStart = e.GetPosition(CropLayer);
        _sL = _settings.CropLeft;
        _sR = _settings.CropRight;
        _sT = _settings.CropTop;
        _sB = _settings.CropBottom;
        CropLayer.CaptureMouse();
        e.Handled = true;
    }

    private void CropLayer_Move(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_drag == null || _bmp == null) return;
        var (rx, ry, rw, rh) = RefRect();
        var p = e.GetPosition(CropLayer);
        int fx = Pct((p.X - rx) / rw), fy = Pct((p.Y - ry) / rh);
        int L = _settings.CropLeft, R = _settings.CropRight, T = _settings.CropTop, B = _settings.CropBottom;
        switch (_drag)
        {
            case "MOVE":
            {
                // Arrastar o interior: move a área inteira, sem mudar o tamanho.
                int w = 100 - _sL - _sR, h = 100 - _sT - _sB;
                int dx = (int)Math.Round((p.X - _dragStart.X) / rw * 100);
                int dy = (int)Math.Round((p.Y - _dragStart.Y) / rh * 100);
                L = Math.Clamp(_sL + dx, 0, 100 - w);
                R = 100 - w - L;
                T = Math.Clamp(_sT + dy, 0, 100 - h);
                B = 100 - h - T;
                // Guia magnética: quando a área fica centralizada, na horizontal ou na vertical, a linha aparece e a encaixa.
                bool centroV = Math.Abs(L - R) <= 1, centroH = Math.Abs(T - B) <= 1;
                if (centroV) { L = (L + R) / 2; R = 100 - w - L; }
                if (centroH) { T = (T + B) / 2; B = 100 - h - T; }
                ShowGuides(centroV, centroH, rx, ry, rw, rh);
                break;
            }
            case "L": L = fx; break;
            case "R": R = 100 - fx; break;
            case "T": T = fy; break;
            case "B": B = 100 - fy; break;
            case "TL": L = fx; T = fy; break;
            case "TR": R = 100 - fx; T = fy; break;
            case "BL": L = fx; B = 100 - fy; break;
            case "BR": R = 100 - fx; B = 100 - fy; break;
        }
        // Sempre sobra pelo menos 10% da área entre as bordas opostas.
        L = Math.Clamp(L, 0, 90);
        R = Math.Clamp(R, 0, 90 - L);
        T = Math.Clamp(T, 0, 90);
        B = Math.Clamp(B, 0, 90 - T);
        _settings.CropLeft = L;
        _settings.CropRight = R;
        _settings.CropTop = T;
        _settings.CropBottom = B;
        _syncing = true;
        SyncSliders();
        _syncing = false;
        RefreshFrame();
    }

    private void CropLayer_Up(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_drag == null) return;
        _drag = null;
        GuideV.Visibility = GuideH.Visibility = Visibility.Collapsed;
        CropLayer.ReleaseMouseCapture();
        _settings.Save();
    }

    private void ShowGuides(bool vertical, bool horizontal, double rx, double ry, double rw, double rh)
    {
        GuideV.Visibility = vertical ? Visibility.Visible : Visibility.Collapsed;
        GuideH.Visibility = horizontal ? Visibility.Visible : Visibility.Collapsed;
        Canvas.SetLeft(GuideV, rx + rw / 2 - 1);
        Canvas.SetTop(GuideV, 0);
        Canvas.SetLeft(GuideH, 0);
        Canvas.SetTop(GuideH, ry + rh / 2 - 1);
    }

    private static int Pct(double f) => (int)Math.Round(Math.Clamp(f, 0, 1) * 100);

    // Mantém os sliders iguais ao recorte escolhido na prévia.
    private void SyncSliders()
    {
        CropLeft.Value = _settings.CropLeft;
        CropRight.Value = _settings.CropRight;
        CropTop.Value = _settings.CropTop;
        CropBottom.Value = _settings.CropBottom;
    }

    private void CropReset_Click(object sender, RoutedEventArgs e)
    {
        _settings.CropLeft = _settings.CropRight = _settings.CropTop = _settings.CropBottom = 0;
        _syncing = true;
        SyncSliders();
        _syncing = false;
        _settings.Save();
        RefreshFrame();
    }

    private void OnConnectionChanged(bool connected)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_connected) return;
            LostBanner.Visibility = connected ? Visibility.Collapsed : Visibility.Visible;
            if (connected) SetStatus("Conectado", "ok");
            else SetStatus("Sinal interrompido", "warn");
        }));
    }

    // ---------- telão ----------

    private void Show_Click(object sender, RoutedEventArgs e)
    {
        if (_out != null) { _out.Close(); return; }

        var screens = WinForms.Screen.AllScreens;
        var idx = Math.Max(0, MonitorBox.SelectedIndex);
        if (idx >= screens.Length) return;

        _out = new OutputWindow();
        _out.SetFill(OutputStretch());
        PlaceOutput(_out);
        _out.Closed += (_, __) => { _out = null; RefreshButtons(); };
        if (_bmp != null) _out.SetFrame(Cropped());
        _out.Show();

        _settings.MonitorIndex = idx;
        _settings.Save();
        RefreshButtons();
    }

    private void MonitorBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!_ready) return;
        _settings.MonitorIndex = MonitorBox.SelectedIndex;
        _settings.Save();
    }

    private void Audio_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _playAudio = AudioBox.IsChecked == true;
        _settings.PlayAudio = _playAudio;
        _settings.Save();
        if (!_playAudio) _audio.Stop();
    }

    // ---------- idioma e tema ----------

    private void Lang_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.Language = LangEn.IsChecked == true ? "en" : LangEs.IsChecked == true ? "es" : "pt";
        Loc.Lang = _settings.Language;
        _settings.Save();
        ApplyLanguage();
    }

    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.Theme = ThemeLight.IsChecked == true ? "light" : ThemeSystem.IsChecked == true ? "system" : "dark";
        _settings.Save();
        ThemeService.Apply(_settings.Theme);
        TitleBar.Apply(this, ThemeService.IsLight(_settings.Theme));
    }

    // ---------- telas e links ----------

    private void ShowHow_Click(object sender, RoutedEventArgs e) => SwitchView(HowView);
    private void ShowAbout_Click(object sender, RoutedEventArgs e) => SwitchView(AboutView);
    private void BackToMain_Click(object sender, RoutedEventArgs e) => SwitchView(MainView);

    private void SwitchView(FrameworkElement view)
    {
        MainView.Visibility = view == MainView ? Visibility.Visible : Visibility.Collapsed;
        HowView.Visibility = view == HowView ? Visibility.Visible : Visibility.Collapsed;
        AboutView.Visibility = view == AboutView ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Guide_Click(object sender, RoutedEventArgs e) => OpenUrl(NdiReceiver.GuideUrl);
    private void Support_Click(object sender, RoutedEventArgs e) => OpenUrl("https://livepix.gg/1bytelabs");
    private void Site_Click(object sender, RoutedEventArgs e) => OpenUrl("https://1bytelabs.com.br");
    // Por enquanto leva à página das releases; a busca automática de atualização ainda não foi feita.
    private void Update_Click(object sender, RoutedEventArgs e) => OpenUrl("https://github.com/1bytelabs/zl-transmitter/releases/latest");
    private void AutoUpdate_Changed(object sender, RoutedEventArgs e) { }
    private void Licenses_Click(object sender, RoutedEventArgs e) => OpenUrl("https://github.com/1bytelabs/zl-transmitter/blob/main/LICENSE");

    private static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { }
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        _settings.Save();
        _out?.Close();
        _rx.Dispose();
        _audio.Dispose();
    }
}
