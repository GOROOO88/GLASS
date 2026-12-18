using GLASS.Windows.Models;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GLASS.Windows;

public partial class MainWindow : Window
{
    private readonly string _appFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GLASS");
    private readonly bool _isPrivate;
    private CoreWebView2Environment? _environment;
    private BrowserData _data = new();
    private bool _restoringSession;
    private string DataPath => Path.Combine(_appFolder, "browser-data.json");

    public MainWindow() : this(isPrivate: false) { }

    public MainWindow(bool isPrivate)
    {
        _isPrivate = isPrivate;
        InitializeComponent();
        InitializeAddressSuggestions();

        if (_isPrivate)
        {
            ProfileModeText.Text = "◉ PRIVATE WINDOW";
            ProfileModeText.ToolTip = "История и данные сайтов не сохраняются после закрытия всех приватных окон";
            Title = "GLASS · Приватное окно";
        }
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_appFolder);
            _data = BrowserData.Load(DataPath);
            if (_isPrivate)
            {
                _data.History = [];
                _data.RecentlyClosed = [];
                _data.OpenTabs = [];
                _data.Downloads = [];
            }
            InitializeDownloads();
            _data.Preferences ??= new BrowserPreferences();
            if (_data.Preferences.GlassVersion == 0)
            {
                _data.Preferences.ShowSidebar = false;
                _data.Preferences.ShowBookmarksBar = false;
                _data.Preferences.GlassVersion = 1;
            }
            ApplyPreferences();
            var userDataFolder = Path.Combine(_appFolder, "WebView2");
            _environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            var savedTabs = !_isPrivate && _data.Preferences.RestoreSession
                ? _data.OpenTabs.Where(item => IsAllowedUrl(item.Url) && item.Url != "about:blank").Take(20).ToList()
                : new List<BrowserSessionTab>();
            _restoringSession = true;
            try
            {
                if (savedTabs.Count == 0)
                    await AddTabAsync();
                else
                    foreach (var item in savedTabs)
                        await AddTabAsync(item.Url, group: item.Group, pinned: item.Pinned);
            }
            finally
            {
                _restoringSession = false;
            }
            PersistOpenTabs();
            StatusText.Text = _isPrivate
                ? "Приватное окно · история и данные сайтов не сохраняются; скачанные файлы остаются на устройстве"
                : "Профиль готов · данные хранятся локально";
        }
        catch (Exception ex)
        {
            StatusText.Text = "WebView2 не запустился: " + ex.Message;
            MessageBox.Show(
                "Не удалось запустить движок WebView2. Установите Microsoft Edge WebView2 Runtime и перезапустите GLASS.\n\n" + ex.Message,
                "GLASS · Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task<WebView2?> AddTabAsync(string? address = null, bool forPopup = false, string group = "Personal", bool pinned = false)
    {
        if (_environment is null) return null;

        var view = new WebView2
        {
            CreationProperties = new CoreWebView2CreationProperties
            {
                IsInPrivateModeEnabled = _isPrivate
            }
        };
        var tab = new TabItem();
        var title = new TextBlock
        {
            Text = "Новая вкладка",
            Width = 128,
            TextTrimming = System.Windows.TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        var close = new Button
        {
            Content = "×",
            Tag = tab,
            Padding = new Thickness(5, 1, 5, 2),
            Margin = new Thickness(8, 0, 0, 0),
            FontSize = 12,
            Background = System.Windows.Media.Brushes.Transparent,
            BorderThickness = new Thickness(0),
            ToolTip = "Закрыть вкладку"
        };
        close.Click += (_, _) => CloseTab(tab);

        var header = new StackPanel { Orientation = Orientation.Horizontal };
        header.Children.Add(new TextBlock
        {
            Text = "◆", Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = pinned ? Visibility.Visible : Visibility.Collapsed
        });
        header.Children.Add(title);
        header.Children.Add(close);
        if (pinned) close.Visibility = Visibility.Collapsed;
        tab.Header = header;
        if (pinned) title.Width = 64;
        tab.Tag = new TabEntry(view, title, NormalizeGroup(group), pinned);
        AttachTabTools(tab);

        BrowserTabs.Items.Add(tab);
        BrowserTabs.SelectedItem = tab;

        await view.EnsureCoreWebView2Async(_environment);
        var core = view.CoreWebView2;
        core.SetVirtualHostNameToFolderMapping("glass.local", Path.Combine(AppContext.BaseDirectory, "Assets"),
            CoreWebView2HostResourceAccessKind.DenyCors);
        core.WebMessageReceived += async (_, args) => await HandleGlassMessageAsync(core, tab, args);
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDefaultContextMenusEnabled = true;
        core.Settings.IsZoomControlEnabled = true;
        core.Settings.AreBrowserAcceleratorKeysEnabled = true;
        core.DownloadStarting += Core_DownloadStarting;

        core.NavigationStarting += (_, args) =>
        {
            if (!IsAllowedUrl(args.Uri))
            {
                args.Cancel = true;
                StatusText.Text = "Заблокирован неподдерживаемый протокол";
            }
            else if (BrowserTabs.SelectedItem == tab)
            {
                AddressBox.Text = args.Uri == "about:blank" || IsGlassUrl(args.Uri) ? "" : args.Uri;
                StatusText.Text = "Загрузка…";
            }
        };

        core.NavigationCompleted += (_, args) =>
        {
            if (BrowserTabs.SelectedItem == tab)
            {
                var completedUrl = core.Source?.ToString();
                AddressBox.Text = IsAllowedUrl(completedUrl) && completedUrl != "about:blank" && !IsGlassUrl(completedUrl) ? completedUrl! : "";
                UpdateNavigationButtons(view);
                StatusText.Text = args.IsSuccess ? "Готово" : "Страница не загрузилась";
            }

            if (args.IsSuccess)
                RecordHistory(core.Source?.ToString(), core.DocumentTitle);
            RefreshGlassPages();
        };

        core.DocumentTitleChanged += (_, _) =>
        {
            var name = string.IsNullOrWhiteSpace(core.DocumentTitle) ? "Новая вкладка" : core.DocumentTitle;
            title.Text = name;
            if (BrowserTabs.SelectedItem == tab) Title = FormatWindowTitle(name);
        };

        core.NewWindowRequested += async (_, args) =>
        {
            var deferral = args.GetDeferral();
            try
            {
                var newView = await AddTabAsync(forPopup: true, group: (tab.Tag as TabEntry)?.Group ?? "Personal");
                if (newView?.CoreWebView2 is { } newCore)
                    args.NewWindow = newCore;
                else
                    args.Handled = true;
            }
            catch
            {
                args.Handled = true;
            }
            finally
            {
                deferral.Complete();
            }
        };

        core.ProcessFailed += (_, _) =>
        {
            if (BrowserTabs.SelectedItem == tab)
                StatusText.Text = "Вкладка перезапущена после сбоя процесса";
        };

        if (!forPopup)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                core.Navigate(GlassHome);
            }
            else
                Navigate(view, address);
        }
        PersistOpenTabs();

        return view;
    }

    private static bool IsAllowedUrl(string? value)
    {
        if (string.Equals(value, "about:blank", StringComparison.OrdinalIgnoreCase)) return true;
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private string NormalizeAddress(string input)
    {
        var value = input.Trim();
        if (string.IsNullOrWhiteSpace(value)) return "https://duckduckgo.com/";

        if (Uri.TryCreate(value, UriKind.Absolute, out var direct)
            && (direct.Scheme == Uri.UriSchemeHttp || direct.Scheme == Uri.UriSchemeHttps))
            return direct.AbsoluteUri;

        if (value.Contains(' ') || !value.Contains('.'))
            return GetSearchUrlPrefix() + Uri.EscapeDataString(value);

        if (Uri.TryCreate("https://" + value, UriKind.Absolute, out var withScheme))
            return withScheme.AbsoluteUri;

        return GetSearchUrlPrefix() + Uri.EscapeDataString(value);
    }

    private void Navigate(WebView2 view, string address)
    {
        if (view.CoreWebView2 is null) return;
        view.CoreWebView2.Navigate(NormalizeAddress(address));
    }

    private TabEntry? ActiveTab => (BrowserTabs.SelectedItem as TabItem)?.Tag as TabEntry;
    private WebView2? ActiveView => ActiveTab?.View;

    private void BrowserTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ActiveTab is not { } tab) return;
        (BrowserTabs.SelectedItem as TabItem)?.BringIntoView();
        BrowserHost.Children.Clear();
        BrowserHost.Children.Add(tab.View);
        var currentUrl = tab.View.Source?.ToString();
        AddressBox.Text = IsAllowedUrl(currentUrl) && currentUrl != "about:blank" && !IsGlassUrl(currentUrl) ? currentUrl! : "";
        Title = FormatWindowTitle(tab.View.CoreWebView2?.DocumentTitle);
        UpdateNavigationButtons(tab.View);
    }

    private string FormatWindowTitle(string? pageTitle)
    {
        var title = string.IsNullOrWhiteSpace(pageTitle) ? "GLASS" : pageTitle + " · GLASS";
        return _isPrivate ? title + " · Приватное окно" : title;
    }

    private void UpdateNavigationButtons(WebView2 view)
    {
        var core = view.CoreWebView2;
        BackButton.IsEnabled = core?.CanGoBack == true;
        ForwardButton.IsEnabled = core?.CanGoForward == true;
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveView?.CoreWebView2?.CanGoBack == true) ActiveView.CoreWebView2.GoBack();
    }

    private void ForwardButton_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveView?.CoreWebView2?.CanGoForward == true) ActiveView.CoreWebView2.GoForward();
    }

    private void ReloadButton_Click(object sender, RoutedEventArgs e) => ActiveView?.CoreWebView2?.Reload();
    private void GoButton_Click(object sender, RoutedEventArgs e) => NavigateActiveAddress();

    private void AddressBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        NavigateActiveAddress();
        e.Handled = true;
    }

    private void NavigateActiveAddress()
    {
        if (ActiveView is { } view) Navigate(view, AddressBox.Text);
    }

    private async void NewTabButton_Click(object sender, RoutedEventArgs e) => await AddTabAsync();

    private void HomeButton_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveView?.CoreWebView2 is { } core) core.Navigate(GlassHome);
    }

    private void PrivateWindowButton_Click(object sender, RoutedEventArgs e) => OpenPrivateWindow();

    private void OpenPrivateWindow()
    {
        var window = new MainWindow(isPrivate: true)
        {
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        window.Show();
        window.Activate();
    }

    private async void CloseTab(TabItem tab)
    {
        if (tab.Tag is TabEntry entry)
        {
            var url = entry.View.Source?.ToString();
            if (!_isPrivate && IsAllowedUrl(url) && url != "about:blank" && !IsGlassUrl(url))
            {
                _data.RecentlyClosed.Insert(0, new BrowserClosedTab(
                    string.IsNullOrWhiteSpace(entry.View.CoreWebView2?.DocumentTitle) ? url! : entry.View.CoreWebView2!.DocumentTitle,
                    url!, DateTimeOffset.UtcNow));
                if (_data.RecentlyClosed.Count > 20)
                    _data.RecentlyClosed.RemoveRange(20, _data.RecentlyClosed.Count - 20);
                SaveData();
            }
        }

        if (BrowserTabs.Items.Count <= 1)
            await AddTabAsync();

        BrowserTabs.Items.Remove(tab);
        PersistOpenTabs();
        SaveData();
        if (ActiveView is { } active) UpdateNavigationButtons(active);
    }

    private async Task RestoreClosedTabAsync(BrowserClosedTab? selected = null)
    {
        var item = selected ?? _data.RecentlyClosed.FirstOrDefault();
        if (item is null)
        {
            StatusText.Text = "Нет недавно закрытых вкладок";
            return;
        }

        var view = await AddTabAsync(item.Url);
        if (view is null) return;
        _data.RecentlyClosed.Remove(item);
        SaveData();
        StatusText.Text = "Вкладка восстановлена";
    }

    private void BookmarkButton_Click(object sender, RoutedEventArgs e)
    {
        var view = ActiveView;
        var url = view?.Source?.ToString();
        if (!IsAllowedUrl(url) || url == "about:blank" || IsGlassUrl(url)) return;

        var title = view?.CoreWebView2?.DocumentTitle;
        _data.Bookmarks.RemoveAll(item => item.Url == url);
        _data.Bookmarks.Insert(0, new BrowserBookmark(
            string.IsNullOrWhiteSpace(title) ? url! : title, url!, DateTimeOffset.UtcNow));
        SaveData();
        RefreshGlassPages();
        StatusText.Text = _isPrivate
            ? "Закладка доступна только до закрытия приватного окна"
            : "Добавлено в закладки";
    }

    private void MoreButton_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu();
        var bookmarks = new MenuItem { Header = "Закладки" };
        if (_data.Bookmarks.Count == 0)
            bookmarks.Items.Add(new MenuItem { Header = "Пока пусто", IsEnabled = false });
        foreach (var item in _data.Bookmarks.Take(15))
        {
            var entry = new MenuItem { Header = item.Title, ToolTip = item.Url, Tag = item.Url };
            entry.Click += (_, _) => OpenBookmark(item.Url);
            bookmarks.Items.Add(entry);
        }

        var history = new MenuItem { Header = "Недавняя история" };
        if (_data.History.Count == 0)
            history.Items.Add(new MenuItem { Header = "Пока пусто", IsEnabled = false });
        foreach (var item in _data.History.Take(15))
        {
            var entry = new MenuItem { Header = item.Title, ToolTip = item.Url, Tag = item.Url };
            entry.Click += (_, _) => OpenBookmark(item.Url);
            history.Items.Add(entry);
        }

        var recentlyClosed = new MenuItem { Header = "Недавно закрытые" };
        if (_data.RecentlyClosed.Count == 0)
            recentlyClosed.Items.Add(new MenuItem { Header = "Пока пусто", IsEnabled = false });
        foreach (var item in _data.RecentlyClosed.Take(10))
        {
            var entry = new MenuItem { Header = item.Title, ToolTip = item.Url };
            entry.Click += async (_, _) => await RestoreClosedTabAsync(item);
            recentlyClosed.Items.Add(entry);
        }

        menu.Items.Add(bookmarks);
        menu.Items.Add(history);
        menu.Items.Add(recentlyClosed);
        menu.PlacementTarget = (Button)sender;
        menu.IsOpen = true;
    }

    private void OpenBookmark(string url)
    {
        if (ActiveView is { } view) Navigate(view, url);
        else _ = AddTabAsync(url);
    }

    private void RecordHistory(string? url, string? title)
    {
        if (_isPrivate || !IsAllowedUrl(url) || url == "about:blank" || IsGlassUrl(url)) return;
        PersistOpenTabs();
        _data.History.Insert(0, new BrowserHistoryEntry(
            string.IsNullOrWhiteSpace(title) ? url! : title, url!, DateTimeOffset.UtcNow));
        if (_data.History.Count > 500) _data.History.RemoveRange(500, _data.History.Count - 500);
        SaveData();
    }

    private void PersistOpenTabs()
    {
        if (_isPrivate || _restoringSession) return;
        _data.OpenTabs = BrowserTabs.Items.OfType<TabItem>()
            .Select(item => item.Tag as TabEntry)
            .Where(entry => entry is not null)
            .Select(entry => entry!)
            .Select(entry => new BrowserSessionTab(
                string.IsNullOrWhiteSpace(entry.View.CoreWebView2?.DocumentTitle) ? "Новая вкладка" : entry.View.CoreWebView2!.DocumentTitle,
                entry.View.Source?.ToString() ?? "", entry.Group, entry.Pinned))
            .Where(item => IsAllowedUrl(item.Url) && item.Url != "about:blank" && !IsGlassUrl(item.Url))
            .Take(20)
            .ToList();
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_isPrivate) return;
        PersistOpenTabs();
        SaveData();
    }

    private void SaveData()
    {
        if (_isPrivate) return;
        try { _data.Save(DataPath); }
        catch (Exception ex) { StatusText.Text = "Не удалось сохранить профиль: " + ex.Message; }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0)
        {
            if (e.Key == Key.Left && ActiveView?.CoreWebView2?.CanGoBack == true)
            {
                ActiveView.CoreWebView2.GoBack();
                e.Handled = true;
            }
            else if (e.Key == Key.Right && ActiveView?.CoreWebView2?.CanGoForward == true)
            {
                ActiveView.CoreWebView2.GoForward();
                e.Handled = true;
            }
            if (e.Handled) return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;

        if (e.Key == Key.B || e.Key == Key.H)
        {
            OpenLibrary(e.Key == Key.B ? "bookmarks" : "history");
            e.Handled = true;
            return;
        }

        if (e.Key == Key.A && Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            TabSearchButton_Click(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (e.Key == Key.T && Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            _ = RestoreClosedTabAsync();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.N && Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            OpenPrivateWindow();
            e.Handled = true;
            return;
        }

        switch (e.Key)
        {
            case Key.L:
                AddressBox.Focus();
                AddressBox.SelectAll();
                e.Handled = true;
                break;
            case Key.T:
                _ = AddTabAsync();
                e.Handled = true;
                break;
            case Key.W:
                if (BrowserTabs.SelectedItem is TabItem tab) CloseTab(tab);
                e.Handled = true;
                break;
            case Key.R:
                ActiveView?.CoreWebView2?.Reload();
                e.Handled = true;
                break;
            case Key.J:
                DownloadsButton_Click(this, new RoutedEventArgs());
                e.Handled = true;
                break;
            case Key.Tab:
                if (BrowserTabs.Items.Count > 1)
                    BrowserTabs.SelectedIndex = (BrowserTabs.SelectedIndex + (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? BrowserTabs.Items.Count - 1 : 1)) % BrowserTabs.Items.Count;
                e.Handled = true;
                break;
        }

        if (e.Handled) return;
        var number = e.Key switch
        {
            Key.D1 => 0, Key.D2 => 1, Key.D3 => 2, Key.D4 => 3, Key.D5 => 4,
            Key.D6 => 5, Key.D7 => 6, Key.D8 => 7, Key.D9 => 8, _ => -1
        };
        if (number >= 0 && number < BrowserTabs.Items.Count)
        {
            BrowserTabs.SelectedIndex = number;
            e.Handled = true;
        }
    }
}

internal sealed record TabEntry(WebView2 View, TextBlock Title, string Group, bool Pinned = false);
