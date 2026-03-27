using System.Windows;
using SmartNetworkHelper.Services.Interfaces;
using SmartNetworkHelper.ViewModels;

namespace SmartNetworkHelper.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel viewModel;
    private readonly ISettingsService settingsService;

    public MainWindow(MainViewModel viewModel, ISettingsService settingsService)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        this.settingsService = settingsService;
        DataContext = viewModel;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        RestoreWindowPosition();
        try
        {
            await viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] 初始化失敗: {ex}");
            System.Windows.MessageBox.Show(
                $"程式初始化時發生錯誤：\n{ex.Message}",
                "SmartNetworkHelper",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        SaveWindowPosition();
    }

    private void RestoreWindowPosition()
    {
        var w = settingsService.Settings.Window;

        Width = Math.Max(MinWidth, Math.Min(w.Width, SystemParameters.PrimaryScreenWidth));
        Height = Math.Max(MinHeight, Math.Min(w.Height, SystemParameters.PrimaryScreenHeight));

        // 使用 VirtualScreen 以支援多螢幕環境（次要螢幕可在主螢幕左/上方）
        var screenRight = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth;
        var screenBottom = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight;

        if (w.Left >= SystemParameters.VirtualScreenLeft && w.Left + Width <= screenRight)
            Left = w.Left;
        if (w.Top >= SystemParameters.VirtualScreenTop && w.Top + Height <= screenBottom)
            Top = w.Top;
    }

    private void SaveWindowPosition()
    {
        var w = settingsService.Settings.Window;
        w.Left = Left;
        w.Top = Top;
        w.Width = Width;
        w.Height = Height;
        _ = settingsService.SaveAsync().ContinueWith(t =>
        {
            if (t.IsFaulted)
                System.Diagnostics.Debug.WriteLine($"[MainWindow] 儲存視窗位置失敗: {t.Exception}");
        }, TaskScheduler.Default);
    }
}
