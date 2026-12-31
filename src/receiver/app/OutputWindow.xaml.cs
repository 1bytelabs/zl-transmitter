using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ZLReceiver.Services;

namespace ZLReceiver;

// Janela de saída para o telão: cobre o monitor escolhido, sem bordas. Esc fecha.
public partial class OutputWindow : Window
{
    public OutputWindow()
    {
        InitializeComponent();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Loaded += (_, __) => ShowHint();
    }

    public void SetFrame(ImageSource source) => Screen.Source = source;

    // Cortar: a parte recortada preenche a saída. Mudar formato: a imagem inteira cabe na janela.
    public void SetStretch(bool fill) => Screen.Stretch = fill ? Stretch.UniformToFill : Stretch.Uniform;

    public void SetFill(Stretch mode) => Screen.Stretch = mode;

    // Posiciona e dimensiona a janela sobre o monitor (valores já convertidos para unidades do WPF).
    public void PlaceOn(double left, double top, double width, double height)
    {
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = left;
        Top = top;
        Width = width;
        Height = height;
    }

    // Mostra a dica de Esc por alguns segundos e depois some.
    private void ShowHint()
    {
        HintText.Text = Loc.T("Pressione Esc para sair da tela cheia.");
        Hint.Opacity = 1;
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(1))
        {
            BeginTime = TimeSpan.FromSeconds(4),
            FillBehavior = FillBehavior.HoldEnd,
        };
        Hint.BeginAnimation(OpacityProperty, fade);
    }
}
