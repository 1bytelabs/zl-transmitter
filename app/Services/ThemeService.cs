using System.Windows;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace ZLTransmitter.Services;

// Troca as cores do programa em tempo de execução: escuro, claro ou seguir o Windows.
public static class ThemeService
{
    private static readonly Dictionary<string, (string Dark, string Light)> Palette = new()
    {
        ["BgBrush"]     = ("#0B1118", "#F3F6FA"),
        ["PanelBrush"]  = ("#16202C", "#FFFFFF"),
        ["Panel2Brush"] = ("#1B2736", "#FFFFFF"),
        ["LineBrush"]   = ("#2E3D50", "#D5DEE8"),
        ["TxBrush"]     = ("#E6EDF3", "#16202C"),
        ["MutBrush"]    = ("#8C9AAB", "#5C6B7D"),
        ["AcBrush"]     = ("#A98BF2", "#6A4FD0"),
        ["VioBrush"]    = ("#7C5CE0", "#7C5CE0"),
        ["FieldBrush"]  = ("#0E161F", "#F0F3F8"),
        ["OkBrush"]     = ("#4ADE80", "#16A34A"),
        ["HoverBrush"]  = ("#263447", "#E6ECF3"),
    };

    public static bool IsLight(string mode)
    {
        if (mode == "light") return true;
        if (mode == "dark") return false;
        return SystemUsesLight();
    }

    public static void Apply(string mode)
    {
        var light = IsLight(mode);
        foreach (var (key, colors) in Palette)
        {
            var hex = light ? colors.Light : colors.Dark;
            System.Windows.Application.Current.Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
    }

    // Lê a preferência de tema de aplicativos do próprio Windows.
    private static bool SystemUsesLight()
    {
        try
        {
            var value = Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 0);
            return value is int i && i == 1;
        }
        catch
        {
            return false;
        }
    }
}
