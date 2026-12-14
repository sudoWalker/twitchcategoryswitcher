using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TwitchCategorySwitcher.Interfaces;
using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Services;

public sealed class TwitchService(HttpClient httpClient, ISettingsStore settingsStore) : ITwitchService
{
    private readonly SemaphoreSlim tokenGate = new(1, 1);

    public async Task<TwitchAccount?> ConnectAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.TwitchClientId))
        {
            throw new InvalidOperationException("Enter a Twitch client ID before connecting.");
        }

        var redirect = new Uri(settings.TwitchRedirectUri);
        if (redirect.Scheme != Uri.UriSchemeHttp || redirect.Host != "localhost" || redirect.Port < 1024
            || !string.IsNullOrEmpty(redirect.Query) || !string.IsNullOrEmpty(redirect.Fragment))
        {
            throw new InvalidOperationException("The Twitch redirect URI must be an HTTP localhost URL with a non-privileged port.");
        }

        var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var state = Base64Url(RandomNumberGenerator.GetBytes(24));
        var redirectText = redirect.AbsoluteUri;
        var authorizationUrl = "https://id.twitch.tv/oauth2/authorize?" + Form(new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = settings.TwitchClientId.Trim(),
            ["redirect_uri"] = redirectText,
            ["scope"] = "channel:manage:broadcast",
            ["state"] = state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256"
        });

        using var listener = new HttpListener();
        listener.Prefixes.Add(redirectText);
        listener.Start();
        Process.Start(new ProcessStartInfo(authorizationUrl) { UseShellExecute = true });
        var context = await listener.GetContextAsync().WaitAsync(TimeSpan.FromMinutes(5), cancellationToken);
        var callback = context.Request.QueryString;
        var validState = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(callback["state"] ?? string.Empty), Encoding.UTF8.GetBytes(state));
        var code = callback["code"];
        var accepted = validState && !string.IsNullOrWhiteSpace(code) && string.IsNullOrEmpty(callback["error"]);
        var responseText = accepted ? "Twitch authorization received. Return to TwitchCategorySwitcher."
            : "Twitch authorization failed. Return to TwitchCategorySwitcher.";
        var responseBytes = Encoding.UTF8.GetBytes(responseText);
        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.ContentLength64 = responseBytes.Length;
        await context.Response.OutputStream.WriteAsync(responseBytes, cancellationToken);
        context.Response.Close();
        if (!accepted)
        {
            throw new InvalidOperationException("Twitch authorization was cancelled or the state did not match.");
        }

        using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, "https://id.twitch.tv/oauth2/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = settings.TwitchClientId.Trim(),
                ["grant_type"] = "authorization_code",
                ["code"] = code!,
                ["code_verifier"] = verifier,
                ["redirect_uri"] = redirectText
            })
        };
        using var tokenResponse = await httpClient.SendAsync(tokenRequest, cancellationToken);
        if (!tokenResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Twitch token request failed ({(int)tokenResponse.StatusCode}).");
        }
        await StoreTokenResponseAsync(settings, tokenResponse, cancellationToken);
        return await GetAccountAsync(settings, cancellationToken);
    }

    public async Task<TwitchAccount?> GetAccountAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.TwitchAccessToken))
        {
            return null;
        }
        using var document = await GetJsonAsync(settings, "https://api.twitch.tv/helix/users", cancellationToken);
        var data = document.RootElement.GetProperty("data");
        if (data.GetArrayLength() == 0)
        {
            return null;
        }
        var user = data[0];
        return new TwitchAccount(
            user.GetProperty("id").GetString()!,
            user.GetProperty("display_name").GetString()!,
            user.TryGetProperty("profile_image_url", out var image) ? image.GetString() : null);
    }

    public async Task<TwitchChannel?> GetChannelAsync(AppSettings settings, string userId, CancellationToken cancellationToken)
    {
        var channelUrl = "https://api.twitch.tv/helix/channels?broadcaster_id=" + Uri.EscapeDataString(userId);
        using var channelDocument = await GetJsonAsync(settings, channelUrl, cancellationToken);
        var channels = channelDocument.RootElement.GetProperty("data");
        if (channels.GetArrayLength() == 0)
        {
            return null;
        }
        var channel = channels[0];
        var streamUrl = "https://api.twitch.tv/helix/streams?user_id=" + Uri.EscapeDataString(userId);
        using var streamDocument = await GetJsonAsync(settings, streamUrl, cancellationToken);
        return new TwitchChannel(
            channel.GetProperty("game_id").GetString(),
            channel.GetProperty("game_name").GetString(),
            streamDocument.RootElement.GetProperty("data").GetArrayLength() > 0);
    }

    public async Task<IReadOnlyList<TwitchCategory>> SearchCategoriesAsync(
        AppSettings settings, string query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }
        var url = "https://api.twitch.tv/helix/search/categories?first=20&query=" + Uri.EscapeDataString(query.Trim());
        using var document = await GetJsonAsync(settings, url, cancellationToken);
        return document.RootElement.GetProperty("data").EnumerateArray()
            .Select(item => new TwitchCategory(
                item.GetProperty("id").GetString()!,
                item.GetProperty("name").GetString()!,
                item.TryGetProperty("box_art_url", out var art) ? art.GetString() : null))
            .ToArray();
    }

    public async Task SetCategoryAsync(AppSettings settings, string userId, string categoryId, CancellationToken cancellationToken)
    {
        if (settings.TestMode || !settings.AllowLiveWrites)
        {
            throw new InvalidOperationException("Real Twitch changes are disabled in settings.");
        }
        using var request = new HttpRequestMessage(HttpMethod.Patch,
            "https://api.twitch.tv/helix/channels?broadcaster_id=" + Uri.EscapeDataString(userId))
        {
            Content = new StringContent(JsonSerializer.Serialize(new { game_id = categoryId }), Encoding.UTF8, "application/json")
        };
        using var response = await SendAuthorizedAsync(settings, request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Twitch category update failed ({(int)response.StatusCode}).");
        }
    }

    private async Task<JsonDocument> GetJsonAsync(AppSettings settings, string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await SendAuthorizedAsync(settings, request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Twitch request failed ({(int)response.StatusCode}).");
        }
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAuthorizedAsync(
        AppSettings settings, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.TwitchClientId) || string.IsNullOrWhiteSpace(settings.TwitchAccessToken))
        {
            throw new InvalidOperationException("Twitch is not connected.");
        }
        var tokenUsed = settings.TwitchAccessToken;
        request.Headers.Add("Client-Id", settings.TwitchClientId.Trim());
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenUsed);
        var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized || string.IsNullOrWhiteSpace(settings.TwitchRefreshToken))
        {
            return response;
        }
        response.Dispose();
        await RefreshTokenAsync(settings, tokenUsed, cancellationToken);
        using var retry = new HttpRequestMessage(request.Method, request.RequestUri);
        retry.Headers.Add("Client-Id", settings.TwitchClientId.Trim());
        retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.TwitchAccessToken);
        if (request.Content is not null)
        {
            retry.Content = new StringContent(await request.Content.ReadAsStringAsync(cancellationToken), Encoding.UTF8, "application/json");
        }
        return await httpClient.SendAsync(retry, cancellationToken);
    }

    private async Task RefreshTokenAsync(AppSettings settings, string failedToken, CancellationToken cancellationToken)
    {
        await tokenGate.WaitAsync(cancellationToken);
        try
        {
            if (settings.TwitchAccessToken != failedToken)
            {
                return;
            }
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://id.twitch.tv/oauth2/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = settings.TwitchClientId.Trim(),
                    ["grant_type"] = "refresh_token",
                    ["refresh_token"] = settings.TwitchRefreshToken
                })
            };
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException("Twitch session expired. Connect again.");
            }
            await StoreTokenResponseAsync(settings, response, cancellationToken);
        }
        finally
        {
            tokenGate.Release();
        }
    }

    private async Task StoreTokenResponseAsync(AppSettings settings, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        settings.TwitchAccessToken = document.RootElement.GetProperty("access_token").GetString()!;
        settings.TwitchRefreshToken = document.RootElement.GetProperty("refresh_token").GetString()!;
        await settingsStore.SaveAsync(settings, cancellationToken);
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Form(IEnumerable<KeyValuePair<string, string>> values) =>
        string.Join("&", values.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
}
