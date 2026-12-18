using System.Text.Json;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.IO;
using System.Text;
using System.Net;
using GLASS.Windows.Models;
using Microsoft.Web.WebView2.Core;
using System.Windows;
using System.Windows.Controls;

namespace GLASS.Windows;

public partial class MainWindow
{
    private static readonly HttpClient GeminiClient = new() { Timeout = TimeSpan.FromSeconds(60) };
    private string? _geminiKey;
    private string GeminiKeyPath => Path.Combine(_appFolder, "gemini.key");

    private string? LoadGeminiKey()
    {
        if (!string.IsNullOrWhiteSpace(_geminiKey)) return _geminiKey;
        try
        {
            if (File.Exists(GeminiKeyPath))
                _geminiKey = Encoding.UTF8.GetString(ProtectedData.Unprotect(
                    File.ReadAllBytes(GeminiKeyPath), null, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is IOException or CryptographicException or UnauthorizedAccessException) { }
        return _geminiKey ??= Environment.GetEnvironmentVariable("GEMINI_API_KEY");
    }

    private void SaveGeminiKey(string key)
    {
        var protectedKey = ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), null, DataProtectionScope.CurrentUser);
        Directory.CreateDirectory(_appFolder);
        File.WriteAllBytes(GeminiKeyPath, protectedKey);
        _geminiKey = key.Trim();
    }

    private static string GeminiError(HttpStatusCode status, string body)
    {
        string detail = "";
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message))
                detail = message.GetString() ?? "";
        }
        catch (JsonException) { }
        var hint = (int)status switch
        {
            400 => "Проверьте ключ и параметры запроса.",
            401 or 403 => "Проверьте ограничения ключа и доступ проекта к Gemini API.",
            404 => "Модель недоступна для этого ключа.",
            429 => "Лимит запросов исчерпан. Попробуйте позже.",
            >= 500 => "Сервис Gemini временно недоступен.",
            _ => "Запрос отклонён сервисом Gemini."
        };
        return $"Gemini HTTP {(int)status}. {hint}" + (detail.Length > 0 ? "\n" + detail[..Math.Min(detail.Length, 400)] : "");
    }

    private static async Task<string?> FindGeminiModelAsync(string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://generativelanguage.googleapis.com/v1beta/models");
        request.Headers.Add("x-goog-api-key", key);
        using var response = await GeminiClient.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (!json.RootElement.TryGetProperty("models", out var models)) return null;
        return models.EnumerateArray()
            .Where(m => m.TryGetProperty("supportedGenerationMethods", out var methods) &&
                methods.EnumerateArray().Any(v => v.GetString() == "generateContent"))
            .Select(m => m.GetProperty("name").GetString())
            .Where(n => n != null && n.StartsWith("models/gemini-", StringComparison.Ordinal) &&
                !n.Contains("preview") && !n.Contains("embedding") && !n.Contains("image"))
            .OrderByDescending(n => n!.Contains("flash"))
            .FirstOrDefault();
    }

    private async Task AskGeminiAsync(CoreWebView2 core, string question, string key)
    {
        if (!string.IsNullOrWhiteSpace(key)) SaveGeminiKey(key);
        if (string.IsNullOrWhiteSpace(LoadGeminiKey()))
        {
            core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "answer", error = "Введите ключ Gemini." }));
            return;
        }
        try
        {
            var model = "models/gemini-2.5-flash";
            async Task<HttpResponseMessage> Generate(string name)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post,
                    $"https://generativelanguage.googleapis.com/v1beta/{name}:generateContent");
                request.Headers.Add("x-goog-api-key", _geminiKey);
                request.Content = JsonContent.Create(new { contents = new[] { new { parts = new[] { new { text = question } } } } });
                return await GeminiClient.SendAsync(request);
            }
            var response = await Generate(model);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var fallback = await FindGeminiModelAsync(_geminiKey!);
                if (fallback != null && fallback != model)
                {
                    response.Dispose();
                    response = await Generate(fallback);
                }
            }
            using var ownedResponse = response;
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                if (IsGlassUrl(core.Source))
                    core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "answer", error = GeminiError(response.StatusCode, body) }));
                return;
            }
            using var json = JsonDocument.Parse(body);
            if (!json.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0 ||
                !candidates[0].TryGetProperty("content", out var content) || !content.TryGetProperty("parts", out var parts))
            {
                if (IsGlassUrl(core.Source))
                    core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "answer", error = "Gemini не вернул текст. Запрос мог быть заблокирован фильтром безопасности." }));
                return;
            }
            var answer = string.Join("\n", parts.EnumerateArray()
                .Where(p => p.TryGetProperty("text", out _)).Select(p => p.GetProperty("text").GetString()));
            if (IsGlassUrl(core.Source))
                core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "answer", text = answer }));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or IndexOutOfRangeException or InvalidOperationException or FormatException)
        {
            if (IsGlassUrl(core.Source))
                core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "answer", error =
                    ex is TaskCanceledException ? "Время ожидания Gemini истекло." :
                    ex is HttpRequestException ? "Не удалось соединиться с Google Gemini. Проверьте сеть, прокси и доступ к generativelanguage.googleapis.com." :
                    "Не удалось прочитать ответ Gemini. Попробуйте ещё раз." }));
        }
    }
    private const string GlassHome = "https://glass.local/home.html";
    private const string GlassThemes = "https://glass.local/themes.html";
    private async void AskButton_Click(object sender, RoutedEventArgs e)
        => await AddTabAsync(GlassHome + "?ask=1");

    private static bool IsGlassUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        uri.Scheme == "https" && uri.Host.Equals("glass.local", StringComparison.OrdinalIgnoreCase);

    private static string NormalizeGroup(string? group) => group switch
    {
        "Gaming" or "Work" or "Shopping" => group,
        _ => "Personal"
    };

    private void RefreshGlassPages()
    {
        foreach (var tab in BrowserTabs.Items.OfType<TabItem>())
            if (tab.Tag is TabEntry entry && entry.View.CoreWebView2 is { } core && IsGlassUrl(core.Source))
                SendGlassState(core);
    }

    private void SendGlassState(CoreWebView2 core)
    {
        if (!IsGlassUrl(core.Source)) return;
        var p = _data.Preferences;
        var tabs = BrowserTabs.Items.OfType<TabItem>()
            .Select(t => t.Tag as TabEntry).Where(t => t is not null)
            .Select(t => new { title = t!.Title.Text, url = t.View.CoreWebView2?.Source, group = t.Group })
            .Where(t => IsAllowedUrl(t.url) && !IsGlassUrl(t.url) && t.url != "about:blank").ToList();
        core.PostWebMessageAsJson(JsonSerializer.Serialize(new
        {
            type = "state", isPrivate = _isPrivate, tabs,
            preferences = new { theme = p.GlassTheme, accent = p.GlassAccent, opacity = p.GlassOpacity,
                blur = p.GlassBlur, radius = p.GlassRadius, background = p.GlassBackground,
                icons = p.GlassIcons, animations = p.GlassAnimations },
            shortcuts = _data.GlassShortcuts,
            bookmarks = _data.Bookmarks.Take(100).Select(b => new { title = b.Title, url = b.Url }),
            history = _data.History.Take(100).Select(b => new { title = b.Title, url = b.Url })
        }));
    }

    private async Task HandleGlassMessageAsync(CoreWebView2 core, TabItem tab, CoreWebView2WebMessageReceivedEventArgs args)
    {
        if (!IsGlassUrl(args.Source) || !IsGlassUrl(core.Source)) return;
        try
        {
            using var doc = JsonDocument.Parse(args.WebMessageAsJson);
            var root = doc.RootElement;
            string Read(string key) => root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? "" : "";
            switch (Read("type"))
            {
                case "saveKey":
                    if (Read("key").Trim() is { Length: > 0 and <= 256 } savedKey)
                    {
                        SaveGeminiKey(savedKey);
                        core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "keyStatus", configured = true }));
                    }
                    break;
                case "keyStatus":
                    core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "keyStatus", configured = !string.IsNullOrWhiteSpace(LoadGeminiKey()) }));
                    break;
                case "forgetKey":
                    if (File.Exists(GeminiKeyPath)) File.Delete(GeminiKeyPath);
                    _geminiKey = null;
                    core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "keyStatus", configured = false }));
                    break;
                case "ask":
                    var question = Read("question").Trim();
                    if (question.Length is > 0 and <= 16000) await AskGeminiAsync(core, question, Read("key"));
                    break;
                case "ready":
                    SendGlassState(core);
                    break;
                case "navigate":
                    var query = Read("query").Trim();
                    if (query.Length is > 0 and <= 4096 && tab.Tag is TabEntry current)
                    {
                        tab.Tag = current with { Group = NormalizeGroup(Read("group")) };
                        Navigate(current.View, query);
                    }
                    break;
                case "open":
                    var url = Read("url");
                    if (IsAllowedUrl(url) && url != "about:blank" && !IsGlassUrl(url))
                        await AddTabAsync(url, group: NormalizeGroup(Read("group")));
                    break;
                case "new":
                    await AddTabAsync(group: NormalizeGroup(Read("group")));
                    break;
                case "page":
                    var page = Read("page") switch
                    {
                        "home" => GlassHome,
                        "themes" => GlassThemes,
                        "library" => "https://glass.local/library.html?view=" + (Read("view") == "history" ? "history" : "bookmarks"),
                        _ => ""
                    };
                    if (page.Length > 0) core.Navigate(page);
                    break;
                case "back":
                    if (core.CanGoBack) core.GoBack();
                    break;
                case "forward":
                    if (core.CanGoForward) core.GoForward();
                    break;
                case "browserSettings":
                    BrowserSettingsButton_Click(this, new RoutedEventArgs());
                    break;
                case "shortcuts":
                    if (root.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
                    {
                        _data.GlassShortcuts = items.EnumerateArray().Take(20)
                            .Select(item => new GlassShortcut(
                                item.TryGetProperty("name", out var n) ? (n.GetString() ?? "") : "",
                                item.TryGetProperty("url", out var u) ? (u.GetString() ?? "") : ""))
                            .Where(s => s.Name.Length is > 0 and <= 40 && IsAllowedUrl(s.Url) && !IsGlassUrl(s.Url) && s.Url != "about:blank")
                            .ToList();
                        SaveData();
                        RefreshGlassPages();
                    }
                    break;
                case "theme":
                    if (!root.TryGetProperty("preferences", out var prefs)) break;
                    string P(string key, string fallback) => prefs.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String
                        ? v.GetString() ?? fallback : fallback;
                    int N(string key, int fallback, int min, int max) =>
                        prefs.TryGetProperty(key, out var v) && v.TryGetInt32(out var n) ? Math.Clamp(n, min, max) : fallback;
                    var p = _data.Preferences;
                    p.GlassTheme = P("theme", "Violet") is var theme && new[] { "Violet", "Ocean", "Emerald", "Rose" }.Contains(theme) ? theme : "Violet";
                    var accent = P("accent", "#A855F7");
                    p.GlassAccent = accent.Length == 7 && IsHexColor(accent) ? accent : "#A855F7";
                    p.GlassOpacity = N("opacity", 70, 35, 100);
                    p.GlassBlur = N("blur", 80, 0, 100);
                    p.GlassRadius = N("radius", 20, 6, 32);
                    p.GlassBackground = P("background", "Theme") is var bg && new[] { "Theme", "Dusk", "Graphite" }.Contains(bg) ? bg : "Theme";
                    p.GlassIcons = P("icons", "Standard") == "Outline" ? "Outline" : "Standard";
                    p.GlassAnimations = !prefs.TryGetProperty("animations", out var a) || a.ValueKind != JsonValueKind.False;
                    ApplyPreferences();
                    SaveData();
                    RefreshGlassPages();
                    break;
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentException)
        {
            StatusText.Text = "Не удалось выполнить действие GLASS";
        }
    }
}
