using System.IO;
using System.Text.Json;

namespace ZLReceiver.Services;

// Configurações salvas ao lado do programa.
public sealed class ReceiverSettings
{
    public string Language { get; set; } = "pt";          // "pt", "en" ou "es"
    public string Theme { get; set; } = "dark";           // "dark", "light" ou "system"
    public string LastSource { get; set; } = "";          // nome da última fonte conectada
    public bool PlayAudio { get; set; } = true;
    public int MonitorIndex { get; set; } = 0;            // monitor escolhido para o telão
    public string CropMode { get; set; } = "cut";        // "cut" = cortar partes; "shape" = mudar formato da saída
    public string ShapeRatio { get; set; } = "16:9";     // formato escolhido: 4:3, 16:9, 16:10, 21:9, 1:1 ou "manual"
    public string ShapeFit { get; set; } = "keep";        // "keep" = encaixa com faixas pretas; "stretch" = achata
    public int CropLeft { get; set; } = 0;                // recorte em % (0 a 50) de cada lado
    public int CropRight { get; set; } = 0;
    public int CropTop { get; set; } = 0;
    public int CropBottom { get; set; } = 0;
    public int Volume { get; set; } = 80;                 // volume do áudio tocado aqui (0 a 100)

    private static string PathFile => Path.Combine(AppContext.BaseDirectory, "zl-receiver.json");

    public static ReceiverSettings Load()
    {
        try
        {
            if (File.Exists(PathFile))
                return JsonSerializer.Deserialize<ReceiverSettings>(File.ReadAllText(PathFile)) ?? new ReceiverSettings();
        }
        catch { }
        return new ReceiverSettings();
    }

    public void Save()
    {
        try { File.WriteAllText(PathFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); }
        catch { }
    }
}
