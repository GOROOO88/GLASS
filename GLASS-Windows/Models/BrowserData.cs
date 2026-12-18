using System.IO;
using System.Text.Json;

namespace GLASS.Windows.Models;

public sealed class BrowserData
{
    public List<BrowserHistoryEntry> History { get; set; } = [];
    public List<BrowserBookmark> Bookmarks { get; set; } = [];
    public List<BrowserClosedTab> RecentlyClosed { get; set; } = [];
    public List<BrowserSessionTab> OpenTabs { get; set; } = [];
    public BrowserPreferences Preferences { get; set; } = new();

    public static BrowserData Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new BrowserData();
            var data = JsonSerializer.Deserialize<BrowserData>(File.ReadAllText(path)) ?? new BrowserData();
            data.History ??= [];
            data.Bookmarks ??= [];
            data.RecentlyClosed ??= [];
            data.OpenTabs ??= [];
            data.Preferences ??= new BrowserPreferences();
            return data;
        }
        catch
        {
            return new BrowserData();
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}

public sealed class BrowserPreferences
{
    public string Theme { get; set; } = "Midnight";
    public string Accent { get; set; } = "Violet";
    public string Density { get; set; } = "Comfortable";
    public string SearchEngine { get; set; } = "DuckDuckGo";
    public bool ShowSidebar { get; set; } = true;
    public bool ShowBookmarksBar { get; set; } = true;
    public bool RestoreSession { get; set; } = true;
}

public sealed record BrowserHistoryEntry(string Title, string Url, DateTimeOffset VisitedAt);
public sealed record BrowserBookmark(string Title, string Url, DateTimeOffset SavedAt);
public sealed record BrowserClosedTab(string Title, string Url, DateTimeOffset ClosedAt);
public sealed record BrowserSessionTab(string Title, string Url);