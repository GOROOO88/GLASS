using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using GLASS.Windows.Models;

namespace GLASS.Windows;

public partial class DownloadsWindow : Window
{
    private readonly string _downloadsFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GLASS", "Downloads");

    public DownloadsWindow(IEnumerable<BrowserDownloadEntry> downloads)
    {
        InitializeComponent();
        DownloadsList.ItemsSource = downloads;
    }

    private void OpenDownloadButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string path } || !File.Exists(path))
        {
            MessageBox.Show("Файл ещё не готов или был перемещён.", "GLASS · Загрузки",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(_downloadsFolder);
        Process.Start(new ProcessStartInfo(_downloadsFolder) { UseShellExecute = true });
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}