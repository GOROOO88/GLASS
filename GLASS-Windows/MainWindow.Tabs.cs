using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GLASS.Windows.Models;

namespace GLASS.Windows;

public partial class MainWindow
{
    private void AttachTabTools(TabItem tab)
    {
        tab.ContextMenu = new ContextMenu();
        tab.ContextMenuOpening += (_, _) =>
        {
            var menu = tab.ContextMenu;
            menu.Items.Clear();
            var pinned = tab.Tag is TabEntry { Pinned: true };
            void Add(string label, Action action)
            {
                var item = new MenuItem { Header = label };
                item.Click += (_, _) => action();
                menu.Items.Add(item);
            }
            Add(pinned ? "Открепить вкладку" : "Закрепить вкладку", () =>
            {
                if (tab.Tag is not TabEntry entry) return;
                tab.Tag = entry with { Pinned = !entry.Pinned };
                entry.Title.Width = entry.Pinned ? 128 : 64;
                if (tab.Header is StackPanel header)
                {
                    header.Children[0].Visibility = entry.Pinned ? Visibility.Collapsed : Visibility.Visible;
                    header.Children[2].Visibility = entry.Pinned ? Visibility.Visible : Visibility.Collapsed;
                }
                PersistOpenTabs();
                SaveData();
            });
            Add("Дублировать вкладку", () =>
            {
                if (tab.Tag is TabEntry entry)
                    _ = AddTabAsync(entry.View.CoreWebView2?.Source, group: entry.Group);
            });
            Add("Закрыть остальные вкладки", () => CloseOtherTabs(tab));
            Add("Закрыть вкладку", () => CloseTab(tab));
        };
        tab.MouseDown += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Middle) { CloseTab(tab); e.Handled = true; }
        };
    }

    private void CloseOtherTabs(TabItem keep)
    {
        foreach (var tab in BrowserTabs.Items.OfType<TabItem>().ToList())
            if (tab != keep && tab.Tag is TabEntry { Pinned: false }) CloseTab(tab);
        BrowserTabs.SelectedItem = keep;
    }

    private void TabSearchButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new Window
        {
            Title = "Поиск вкладок · GLASS", Owner = this, Width = 480, Height = 410,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.CanResize
        };
        window.SetResourceReference(BackgroundProperty, "GlassCanvas");
        window.SetResourceReference(ForegroundProperty, "GlassText");
        var layout = new DockPanel { Margin = new Thickness(18) };
        var search = new TextBox { Margin = new Thickness(0, 0, 0, 12), ToolTip = "Название или адрес" };
        DockPanel.SetDock(search, Dock.Top);
        layout.Children.Add(search);
        var list = new ListBox { Background = System.Windows.Media.Brushes.Transparent, BorderThickness = new Thickness(0) };
        list.SetResourceReference(ForegroundProperty, "GlassText");
        layout.Children.Add(list);
        void Refresh()
        {
            list.Items.Clear();
            foreach (var tab in BrowserTabs.Items.OfType<TabItem>())
            {
                if (tab.Tag is not TabEntry entry) continue;
                var url = entry.View.CoreWebView2?.Source ?? "";
                if (IsGlassUrl(url)) url = "";
                var label = entry.Title.Text + (url.Length > 0 ? "  ·  " + url : "");
                if (!label.Contains(search.Text, StringComparison.OrdinalIgnoreCase)) continue;
                var row = new ListBoxItem { Content = (entry.Pinned ? "◆  " : "") + label, Tag = tab,
                    ToolTip = label, Padding = new Thickness(9) };
                list.Items.Add(row);
            }
            if (list.Items.Count > 0) list.SelectedIndex = 0;
        }
        void Select()
        {
            if (list.SelectedItem is ListBoxItem { Tag: TabItem tab })
            {
                BrowserTabs.SelectedItem = tab;
                window.Close();
            }
        }
        search.TextChanged += (_, _) => Refresh();
        search.KeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter) { Select(); args.Handled = true; }
            if (args.Key == Key.Down) { list.Focus(); args.Handled = true; }
        };
        list.MouseDoubleClick += (_, _) => Select();
        list.KeyDown += (_, args) => { if (args.Key == Key.Enter) { Select(); args.Handled = true; } };
        window.PreviewKeyDown += (_, args) => { if (args.Key == Key.Escape) window.Close(); };
        window.Content = layout;
        Refresh();
        window.Loaded += (_, _) => search.Focus();
        window.ShowDialog();
    }
}
