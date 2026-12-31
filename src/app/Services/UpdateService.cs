using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace ZLTransmitter.Services;

public enum UpdateState { Failed, NoConnection, NoReleases, UpToDate, Available }

public sealed record UpdateResult(UpdateState State, string LatestVersion = "", string Url = "");

// Procura a versão mais recente no GitHub. Não baixa nem instala nada: só informa e abre a página da versão.
public static class UpdateService
{
    // Repositório do programa no GitHub. Ajustar quando o repositório ZL-Transmitter for criado.
    public const string LatestReleaseApi = "https://api.github.com/repos/1bytelabs/ZL-Transmitter/releases/latest";

    public static string CurrentVersion
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
            return $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    public static async Task<UpdateResult> CheckAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("ZL-Transmitter");
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

            using var response = await http.GetAsync(LatestReleaseApi);
            // 404: o repositório ou a release ainda não existe. Não é falta de internet.
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return new UpdateResult(UpdateState.NoReleases);
            if (!response.IsSuccessStatusCode) return new UpdateResult(UpdateState.Failed);

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var tag = json.RootElement.GetProperty("tag_name").GetString() ?? "";
            var url = json.RootElement.GetProperty("html_url").GetString() ?? "";
            var latest = tag.TrimStart('v', 'V');

            return IsNewer(latest, CurrentVersion)
                ? new UpdateResult(UpdateState.Available, latest, url)
                : new UpdateResult(UpdateState.UpToDate, latest, url);
        }
        catch (HttpRequestException)
        {
            return new UpdateResult(UpdateState.NoConnection);
        }
        catch (TaskCanceledException)
        {
            return new UpdateResult(UpdateState.NoConnection);
        }
        catch
        {
            return new UpdateResult(UpdateState.Failed);
        }
    }

    private static bool IsNewer(string candidate, string current)
    {
        if (!Version.TryParse(candidate, out var a) || !Version.TryParse(current, out var b)) return false;
        return a > b;
    }
}
