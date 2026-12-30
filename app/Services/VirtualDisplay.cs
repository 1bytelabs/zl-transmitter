using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using ZLTransmitter.Native;

namespace ZLTransmitter.Services;

// Driver de tela virtual: VirtualDrivers "Virtual-Display-Driver" (MttVDD), licença MIT.
// Instalar, remover, ativar e desativar exigem administrador. O programa chama a si mesmo com
// --install-virtual-driver / --remove-virtual-driver / --enable-virtual-driver / --disable-virtual-driver (UAC).
public static class VirtualDisplay
{
    public const string HardwareId = @"ROOT\MttVDD";
    private const uint SPDRP_DRIVER = 0x00000009;
    private const uint DIF_PROPERTYCHANGE = 0x00000012;
    private const uint DICS_ENABLE = 0x00000001;
    private const uint DICS_DISABLE = 0x00000002;
    private const uint DICS_FLAG_GLOBAL = 0x00000001;

    public enum Result { Ok, Reboot, Denied, Failed }

    public static int LastErrorCode { get; private set; }

    public static string InfPath => Path.Combine(AppContext.BaseDirectory, "virtual-display", "MttVDD.inf");

    public static string LogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ZL Transmitter", "logs", "virtual-display.log");

    // Só conta como instalado quando há um dispositivo MttVDD com driver vinculado.
    public static bool IsInstalled()
    {
        var set = Win32.SetupDiGetClassDevsW(ref Win32.DisplayClassGuid, null, IntPtr.Zero, Win32.DIGCF_PRESENT);
        if (set == IntPtr.Zero || set == new IntPtr(-1)) return false;
        try
        {
            return FindDevices(set).Any(d => HasDriver(set, d));
        }
        finally
        {
            Win32.SetupDiDestroyDeviceInfoList(set);
        }
    }

    // Cria o dispositivo e vincula o driver. Se já existir um dispositivo MttVDD (de uma tentativa
    // anterior), só revincula o driver, para não criar duplicatas.
    public static Result Install()
    {
        LastErrorCode = 0;
        Log("--- instalação iniciada ---");
        Log("INF: " + InfPath + " (existe: " + File.Exists(InfPath) + ")");
        if (!File.Exists(InfPath))
        {
            Fail("arquivo MttVDD.inf não encontrado", 2);
            return Result.Failed;
        }

        if (HasAnyDevice())
        {
            Log("dispositivo MttVDD já existe; só revinculando o driver");
            return UpdateDriver();
        }

        var set = Win32.SetupDiCreateDeviceInfoList(ref Win32.DisplayClassGuid, IntPtr.Zero);
        if (set == IntPtr.Zero || set == new IntPtr(-1))
        {
            Fail("SetupDiCreateDeviceInfoList", Marshal.GetLastWin32Error());
            return Result.Failed;
        }
        var created = false;
        var data = new Win32.SP_DEVINFO_DATA { cbSize = Marshal.SizeOf<Win32.SP_DEVINFO_DATA>() };
        try
        {
            if (!Win32.SetupDiCreateDeviceInfoW(set, "Display", ref Win32.DisplayClassGuid, null, IntPtr.Zero,
                    Win32.DICD_GENERATE_ID, ref data))
            {
                Fail("SetupDiCreateDeviceInfoW", Marshal.GetLastWin32Error());
                return Result.Failed;
            }

            var hardwareIds = Encoding.Unicode.GetBytes(HardwareId + "\0\0");
            if (!Win32.SetupDiSetDeviceRegistryPropertyW(set, ref data, Win32.SPDRP_HARDWAREID, hardwareIds,
                    (uint)hardwareIds.Length))
            {
                Fail("SetupDiSetDeviceRegistryPropertyW", Marshal.GetLastWin32Error());
                return Result.Failed;
            }

            if (!Win32.SetupDiCallClassInstaller(Win32.DIF_REGISTERDEVICE, set, ref data))
            {
                Fail("DIF_REGISTERDEVICE", Marshal.GetLastWin32Error());
                return Result.Failed;
            }
            created = true;
        }
        finally
        {
            Win32.SetupDiDestroyDeviceInfoList(set);
        }

        var result = UpdateDriver();
        // Se o driver não foi vinculado, remove o dispositivo criado para não deixar um "fantasma".
        if (result == Result.Failed || result == Result.Denied)
        {
            if (created && !IsInstalled()) RemoveAll();
        }
        return result;
    }

    private static Result UpdateDriver()
    {
        // Sem INSTALLFLAG_NONINTERACTIVE: o Windows pode mostrar a pergunta de confiança do editor
        // (SignPath Foundation). Sem ela, a instalação falha com 0xE0000242.
        if (!Win32.UpdateDriverForPlugAndPlayDevicesW(IntPtr.Zero, HardwareId, InfPath,
                Win32.INSTALLFLAG_FORCE, out var reboot))
        {
            var code = Marshal.GetLastWin32Error();
            Fail("UpdateDriverForPlugAndPlayDevicesW", code);
            return code == 5 ? Result.Denied : Result.Failed;
        }
        Log("driver vinculado" + (reboot ? " (precisa reiniciar)" : ""));
        return reboot ? Result.Reboot : Result.Ok;
    }

    public static Result Remove()
    {
        LastErrorCode = 0;
        return RemoveAll() ? Result.Ok : Result.Failed;
    }

    private static bool RemoveAll()
    {
        var set = Win32.SetupDiGetClassDevsW(ref Win32.DisplayClassGuid, null, IntPtr.Zero, Win32.DIGCF_PRESENT);
        if (set == IntPtr.Zero || set == new IntPtr(-1)) return false;
        try
        {
            var removed = false;
            foreach (var device in FindDevices(set).ToList())
            {
                var data = device;
                if (Win32.SetupDiCallClassInstaller(Win32.DIF_REMOVE, set, ref data)) removed = true;
            }
            return removed;
        }
        finally
        {
            Win32.SetupDiDestroyDeviceInfoList(set);
        }
    }

    // Ativa ou desativa o dispositivo, como o "Habilitar/Desabilitar" do Gerenciador de Dispositivos.
    // Desativado, a tela some da lista de exibição do Windows; o driver continua instalado.
    public static Result SetEnabled(bool enable)
    {
        LastErrorCode = 0;
        var set = Win32.SetupDiGetClassDevsW(ref Win32.DisplayClassGuid, null, IntPtr.Zero, Win32.DIGCF_PRESENT);
        if (set == IntPtr.Zero || set == new IntPtr(-1)) return Result.Failed;
        try
        {
            var changed = false;
            foreach (var device in FindDevices(set).ToList())
            {
                var data = device;
                // SP_PROPCHANGE_PARAMS: cabeçalho (8 bytes) + StateChange + Scope + HwProfile.
                var param = new byte[20];
                BitConverter.GetBytes(8).CopyTo(param, 0);
                BitConverter.GetBytes(DIF_PROPERTYCHANGE).CopyTo(param, 4);
                BitConverter.GetBytes(enable ? DICS_ENABLE : DICS_DISABLE).CopyTo(param, 8);
                BitConverter.GetBytes(DICS_FLAG_GLOBAL).CopyTo(param, 12);
                BitConverter.GetBytes(0u).CopyTo(param, 16);

                if (!SetupDiSetClassInstallParamsW(set, ref data, param, (uint)param.Length))
                {
                    Fail("SetupDiSetClassInstallParamsW", Marshal.GetLastWin32Error());
                    continue;
                }
                if (SetupDiCallClassInstaller(DIF_PROPERTYCHANGE, set, ref data)) changed = true;
                else Fail("DIF_PROPERTYCHANGE", Marshal.GetLastWin32Error());
            }
            Log((enable ? "ativar" : "desativar") + ": " + (changed ? "ok" : "nenhum dispositivo alterado"));
            return changed ? Result.Ok : Result.Failed;
        }
        finally
        {
            Win32.SetupDiDestroyDeviceInfoList(set);
        }
    }

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiSetClassInstallParamsW(IntPtr deviceInfoSet, ref Win32.SP_DEVINFO_DATA deviceInfoData,
        byte[] classInstallParams, uint size);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiCallClassInstaller(uint installFunction, IntPtr deviceInfoSet, ref Win32.SP_DEVINFO_DATA deviceInfoData);

    private static bool HasAnyDevice()
    {
        var set = Win32.SetupDiGetClassDevsW(ref Win32.DisplayClassGuid, null, IntPtr.Zero, Win32.DIGCF_PRESENT);
        if (set == IntPtr.Zero || set == new IntPtr(-1)) return false;
        try
        {
            return FindDevices(set).Any();
        }
        finally
        {
            Win32.SetupDiDestroyDeviceInfoList(set);
        }
    }

    // O driver está vinculado quando o dispositivo tem a propriedade SPDRP_DRIVER.
    private static bool HasDriver(IntPtr set, Win32.SP_DEVINFO_DATA data)
    {
        var buffer = new byte[512];
        var d = data;
        return Win32.SetupDiGetDeviceRegistryPropertyW(set, ref d, SPDRP_DRIVER, out _,
                   buffer, (uint)buffer.Length, out var needed) && needed > 2;
    }

    private static void Fail(string step, int code)
    {
        LastErrorCode = code;
        Log($"FALHA em {step}: código {code} (0x{code:X})");
    }

    private static void Log(string line)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {line}{Environment.NewLine}");
        }
        catch
        {
            // Sem log não deve impedir a operação.
        }
    }

    // Enumera os dispositivos de vídeo cujo ID de hardware é o do MttVDD.
    private static IEnumerable<Win32.SP_DEVINFO_DATA> FindDevices(IntPtr set)
    {
        for (uint i = 0; ; i++)
        {
            var data = new Win32.SP_DEVINFO_DATA { cbSize = Marshal.SizeOf<Win32.SP_DEVINFO_DATA>() };
            if (!Win32.SetupDiEnumDeviceInfo(set, i, ref data)) yield break;

            var buffer = new byte[512];
            if (!Win32.SetupDiGetDeviceRegistryPropertyW(set, ref data, Win32.SPDRP_HARDWAREID, out _,
                    buffer, (uint)buffer.Length, out var needed))
                continue;

            var id = Win32.ReadMultiSz(buffer, needed);
            if (string.Equals(id, HardwareId, StringComparison.OrdinalIgnoreCase)) yield return data;
        }
    }
}
