using System.IO;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GLASS.Windows.Models;

public sealed class BrowserData
{
    public List<BrowserHistoryEntry> History { get; set; } = [];
    public List<BrowserBookmark> Bookmarks { get; set; } = [];
    public List<BrowserClosedTab> RecentlyClosed { get; set; } = [];
    public List<BrowserSessionTab> OpenTabs { get; set; } = [];
    public List<BrowserDownloadEntry> Downloads { get; set; } = [];
    public BrowserPreferences Preferences { get; set; } = new();
    public List<GlassShortcut>? GlassShortcuts { get; set; }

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
            data.Downloads ??= [];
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
    public int SurfaceOpacity { get; set; } = 92;
    public bool ShowSidebar { get; set; } = true;
    public bool ShowBookmarksBar { get; set; } = true;
    public bool RestoreSession { get; set; } = true;
    public string GlassTheme { get; set; } = "Violet";
    public string GlassAccent { get; set; } = "#A855F7";
    public int GlassOpacity { get; set; } = 70;
    public int GlassBlur { get; set; } = 80;
    public int GlassRadius { get; set; } = 20;
    public string GlassBackground { get; set; } = "Theme";
    public string GlassIcons { get; set; } = "Standard";
    public bool GlassAnimations { get; set; } = true;
    public int GlassVersion { get; set; }
}


public sealed class BrowserDownloadEntry : INotifyPropertyChanged
{
    private string _status = "Загружается";
    private long _bytesReceived;
    private long _totalBytes;

    public string Name { get; set; } = "download";
    public string Url { get; set; } = "";
    public string FilePath { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;

    public string Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            _status = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Progress));
        }
    }

    public long BytesReceived
    {
        get => _bytesReceived;
        set
        {
            if (_bytesReceived == value) return;
            _bytesReceived = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Progress));
            OnPropertyChanged(nameof(ProgressText));
        }
    }

    public long TotalBytes
    {
        get => _totalBytes;
        set
        {
            if (_totalBytes == value) return;
            _totalBytes = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Progress));
            OnPropertyChanged(nameof(ProgressText));
        }
    }

    [JsonIgnore]
    public double Progress => Status == "Завершено" ? 100 : TotalBytes > 0
        ? Math.Clamp(BytesReceived * 100d / TotalBytes, 0, 100)
        : 0;

    [JsonIgnore]
    public string ProgressText => TotalBytes > 0
        ? $"{FormatBytes(BytesReceived)} / {FormatBytes(TotalBytes)}"
        : FormatBytes(BytesReceived);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} Б";
        if (bytes < 1024 * 1024) return $"{bytes / 1024d:0.0} КБ";
        if (bytes < 1024L * 1024 * 1024) return $"{bytes / (1024d * 1024):0.0} МБ";
        return $"{bytes / (1024d * 1024 * 1024):0.00} ГБ";
    }
}

public sealed record BrowserHistoryEntry(string Title, string Url, DateTimeOffset VisitedAt);
public sealed record BrowserBookmark(string Title, string Url, DateTimeOffset SavedAt);
public sealed record BrowserClosedTab(string Title, string Url, DateTimeOffset ClosedAt);
public sealed record BrowserSessionTab(string Title, string Url, string Group = "Personal", bool Pinned = false);
public sealed record GlassShortcut(string Name, string Url);
