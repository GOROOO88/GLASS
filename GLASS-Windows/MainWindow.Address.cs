using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;

namespace GLASS.Windows;

public partial class MainWindow
{
    private Popup? _addressSuggestions;
    private bool _updatingAddressSuggestions;

    private void InitializeAddressSuggestions()
    {
        AddressBox.TextChanged += (_, _) =>
        {
            if (!AddressBox.IsKeyboardFocused || _updatingAddressSuggestions) return;
            if (_addressSuggestions != null) _addressSuggestions.IsOpen = false;
            var query = AddressBox.Text.Trim();
            if (query.Length < 2) return;
            var matches = _data.Bookmarks.Select(b => (b.Title, b.Url))
                .Concat(_data.History.Select(h => (h.Title, h.Url)))
                .Where(x => x.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    x.Url.Contains(query, StringComparison.OrdinalIgnoreCase))
                .DistinctBy(x => x.Url).Take(7).ToList();
            if (matches.Count == 0) return;
            var rows = new StackPanel();
            var popup = new Popup { PlacementTarget = AddressBox, Placement = PlacementMode.Bottom,
                AllowsTransparency = true, StaysOpen = false };
            var border = new Border { Child = rows, Padding = new Thickness(6),
                CornerRadius = new CornerRadius(14), MinWidth = 350, MaxWidth = 750 };
            border.SetResourceReference(Border.BackgroundProperty, "GlassSurfaceRaised");
            border.SetResourceReference(Border.BorderBrushProperty, "GlassBorder");
            border.BorderThickness = new Thickness(1);
            popup.Child = border;
            foreach (var match in matches)
            {
                var item = new Button { Content = match.Title + "  ·  " + match.Url, ToolTip = match.Url,
                    HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(2) };
                item.Click += (_, _) =>
                {
                    _updatingAddressSuggestions = true;
                    try { AddressBox.Text = match.Url; NavigateActiveAddress(); }
                    finally { _updatingAddressSuggestions = false; }
                };
                rows.Children.Add(item);
            }
            _addressSuggestions = popup;
            popup.IsOpen = true;
        };
        AddressBox.LostKeyboardFocus += (_, _) => { if (_addressSuggestions != null) _addressSuggestions.IsOpen = false; };
        AddressBox.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && _addressSuggestions?.IsOpen == true)
            {
                _addressSuggestions.IsOpen = false;
                e.Handled = true;
            }
        };
    }

    private void OpenLibrary(string view) =>
        _ = AddTabAsync("https://glass.local/library.html?view=" + view);
}
