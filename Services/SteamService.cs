using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using TwitchCategorySwitcher.Interfaces;
using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Services;

public sealed partial class SteamService(HttpClient httpClient) : ISteamService
{
    private const string OpenIdEndpoint = "https://steamcommunity.com/openid/login";

    public async Task<string> ConnectAsync(CancellationToken cancellationToken)
    {
        using var listener = new HttpListener();
        var port = 17643;
        var realm = $"http://localhost:{port}/";
        var state = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var returnTo = realm + "steam/?state=" + state;
        listener.Prefixes.Add(realm + "steam/");
        listener.Start();

        var parameters = new Dictionary<string, string>
        {
            ["openid.ns"] = "http://specs.openid.net/auth/2.0",
            ["openid.mode"] = "checkid_setup",
            ["openid.return_to"] = returnTo,
            ["openid.realm"] = realm,
            ["openid.identity"] = "http://specs.openid.net/auth/2.0/identifier_select",
            ["openid.claimed_id"] = "http://specs.openid.net/auth/2.0/identifier_select"
        };
        var url = OpenIdEndpoint + "?" + Form(parameters);
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        var context = await listener.GetContextAsync().WaitAsync(TimeSpan.FromMinutes(5), cancellationToken);
        var query = context.Request.QueryString;
        var nonce = query["openid.response_nonce"];
        var nonceTimeValid = nonce is { Length: >= 20 }
            && DateTimeOffset.TryParse(nonce[..20], out var nonceTime)
            && Math.Abs((DateTimeOffset.UtcNow - nonceTime).TotalMinutes) <= 10;
        var callbackValid = query["openid.mode"] == "id_res"
            && query["state"] == state
            && query["openid.return_to"] == returnTo
            && query["openid.op_endpoint"] == OpenIdEndpoint
            && query["openid.identity"] == query["openid.claimed_id"]
            && nonceTimeValid;

        var responseBytes = Encoding.UTF8.GetBytes(callbackValid
            ? "Steam response received. Return to TwitchCategorySwitcher."
            : "Steam sign-in failed. Return to TwitchCategorySwitcher.");
        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.ContentLength64 = responseBytes.Length;
        await context.Response.OutputStream.WriteAsync(responseBytes, cancellationToken);
        context.Response.Close();

        if (!callbackValid)
        {
            throw new InvalidOperationException("Steam sign-in was cancelled or the return URL did not match.");
        }

        var verification = query.AllKeys.Where(key => key is not null && key.StartsWith("openid.", StringComparison.Ordinal))
            .ToDictionary(key => key!, key => query[key!] ?? string.Empty);
        verification["openid.mode"] = "check_authentication";
        using var request = new HttpRequestMessage(HttpMethod.Post, OpenIdEndpoint)
        {
            Content = new FormUrlEncodedContent(verification)
        };
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode || !(await response.Content.ReadAsStringAsync(cancellationToken)).Contains("is_valid:true", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Steam did not verify the sign-in response.");
        }

        var claimedId = query["openid.claimed_id"] ?? string.Empty;
        var match = SteamClaimedId().Match(claimedId);
        if (!match.Success || !ulong.TryParse(match.Groups[1].Value, out _))
        {
            throw new InvalidOperationException("Steam returned an invalid SteamID.");
        }
        return match.Groups[1].Value;
    }

    public async Task<IReadOnlyList<SteamGameSummary>> GetLibraryAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        var games = new Dictionary<uint, SteamGameSummary>();
        foreach (var game in await GetInstalledGamesAsync(cancellationToken))
        {
            games[game.AppId] = game;
        }

        if (!string.IsNullOrWhiteSpace(settings.SteamId) && !string.IsNullOrWhiteSpace(settings.SteamWebApiKey))
        {
            var url = "https://api.steampowered.com/IPlayerService/GetOwnedGames/v1/?steamid="
                + Uri.EscapeDataString(settings.SteamId) + "&include_appinfo=true&include_played_free_games=true";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("x-webapi-key", settings.SteamWebApiKey);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Steam library request failed ({(int)response.StatusCode}).");
            }
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = document.RootElement.GetProperty("response");
            if (root.TryGetProperty("games", out var owned))
            {
                foreach (var item in owned.EnumerateArray())
                {
                    var appId = item.GetProperty("appid").GetUInt32();
                    var name = item.TryGetProperty("name", out var gameName) ? gameName.GetString() : null;
                    var iconHash = item.TryGetProperty("img_icon_url", out var iconElement) ? iconElement.GetString() : null;
                    var iconUrl = string.IsNullOrWhiteSpace(iconHash)
                        ? null
                        : $"https://media.steampowered.com/steamcommunity/public/images/apps/{appId}/{iconHash}.jpg";
                    if (games.TryGetValue(appId, out var installed))
                    {
                        games[appId] = installed with { Name = name ?? installed.Name, IconUrl = iconUrl ?? installed.IconUrl };
                    }
                    else
                    {
                        games[appId] = new SteamGameSummary(name ?? $"App {appId}", appId, false, null, false,
                            IconUrl: iconUrl ?? SteamHeaderUrl(appId));
                    }
                }
            }
        }

        return games.Values.OrderBy(game => game.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    public async Task<SteamAccount?> GetAccountAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.SteamId) || string.IsNullOrWhiteSpace(settings.SteamWebApiKey))
        {
            return null;
        }
        var url = "https://api.steampowered.com/ISteamUser/GetPlayerSummaries/v2/?steamids="
            + Uri.EscapeDataString(settings.SteamId);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("x-webapi-key", settings.SteamWebApiKey);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var players = document.RootElement.GetProperty("response").GetProperty("players");
        if (players.GetArrayLength() == 0) return null;
        var player = players[0];
        return new SteamAccount(settings.SteamId,
            player.GetProperty("personaname").GetString() ?? settings.SteamId,
            player.TryGetProperty("avatarfull", out var avatar) ? avatar.GetString() : null);
    }

    private static async Task<IReadOnlyList<SteamGameSummary>> GetInstalledGamesAsync(CancellationToken cancellationToken)
    {
        var steamPath = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")?.GetValue("SteamPath") as string;
        steamPath ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
        var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { steamPath };
        var libraryFile = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
        if (File.Exists(libraryFile))
        {
            var text = await File.ReadAllTextAsync(libraryFile, cancellationToken);
            foreach (Match match in LibraryPath().Matches(text))
            {
                libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
            }
        }

        var games = new Dictionary<uint, SteamGameSummary>();
        foreach (var library in libraries)
        {
            var appsPath = Path.Combine(library, "steamapps");
            if (!Directory.Exists(appsPath))
            {
                continue;
            }
            foreach (var manifest in Directory.EnumerateFiles(appsPath, "appmanifest_*.acf"))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var text = await File.ReadAllTextAsync(manifest, cancellationToken);
                    var appIdText = ManifestField(text, "appid");
                    if (!uint.TryParse(appIdText, out var appId))
                    {
                        continue;
                    }
                    var name = ManifestField(text, "name") ?? $"App {appId}";
                    var installDir = ManifestField(text, "installdir");
                    var fullPath = installDir is null ? null : Path.Combine(appsPath, "common", installDir);
                    games[appId] = new SteamGameSummary(name, appId, true, null, true, fullPath,
                        IconUrl: SteamHeaderUrl(appId));
                }
                catch (IOException)
                {
                    // A manifest being updated by Steam is retried on the next refresh.
                }
            }
        }
        return games.Values.ToArray();
    }

    private static string? ManifestField(string text, string field)
    {
        var match = Regex.Match(text, "\"" + Regex.Escape(field) + "\"\\s+\"([^\"]*)\"", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : null;
    }

    private static string SteamHeaderUrl(uint appId) => $"https://cdn.akamai.steamstatic.com/steam/apps/{appId}/header.jpg";

    private static string Form(IEnumerable<KeyValuePair<string, string>> values) =>
        string.Join("&", values.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));

    [GeneratedRegex("\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase)]
    private static partial Regex LibraryPath();

    [GeneratedRegex(@"^https?://steamcommunity\.com/openid/id/(\d{17})$", RegexOptions.IgnoreCase)]
    private static partial Regex SteamClaimedId();
}
