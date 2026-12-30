using System.IO;
using System.Text.Json;

namespace ZLTransmitter.Services;

// Configurações salvas ao lado do programa (versão portátil, sem depender de registro).
public sealed class AppSettings
{
    public string SourceName { get; set; } = "ZL Transmitter";
    public string CaptureKind { get; set; } = "Monitor";   // "Monitor" ou "Janela"
    public int Fps { get; set; } = 60;
    public bool ShowCursor { get; set; } = false;
    public bool ProtectedMode { get; set; } = false;         // false = modo rápido
    public string AuthorizedIp { get; set; } = "";           // único IP que pode receber no modo protegido
    public bool AllowWhatsApp { get; set; } = false;
    public bool AllowTelegram { get; set; } = false;
    public bool DisableVirtualOnExit { get; set; } = false;  // desativa a tela virtual ao fechar o programa
    public string Theme { get; set; } = "dark";              // "dark", "light" ou "system"
    public bool CheckUpdatesOnStart { get; set; } = true;    // procura atualização ao abrir o programa
    public bool StartWithWindows { get; set; } = false;      // abre junto com o Windows, direto na bandeja
    public bool ActivateVirtualOnStart { get; set; } = false; // ativa a tela virtual ao abrir o programa
    public string Language { get; set; } = "pt";               // "pt", "en" ou "es"
    public bool AudioEnabled { get; set; } = false;           // envia o áudio da saída escolhida
    public string AudioDeviceId { get; set; } = "";           // saída de áudio (vazio = padrão do Windows)

    private static string FilePath => Path.Combine(AppContext.BaseDirectory, "zl-transmitter.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch
        {
            // arquivo corrompido: volta aos padrões
        }
        return new AppSettings();
    }

    public void Save()
    {
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(FilePath, json);
    }
}
