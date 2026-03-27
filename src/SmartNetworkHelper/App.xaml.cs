using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SmartNetworkHelper.Services;
using SmartNetworkHelper.Services.Interfaces;
using SmartNetworkHelper.ViewModels;
using SmartNetworkHelper.Views;

namespace SmartNetworkHelper;

public partial class App : Application
{
    private IHost host = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton<ISettingsService, SettingsService>();
                services.AddSingleton<INetworkDetectionService, NetworkDetectionService>();
                services.AddSingleton<IRouteManagementService, RouteManagementService>();
                services.AddSingleton<INetworkMonitorService>(sp =>
                {
                    var detection = sp.GetRequiredService<INetworkDetectionService>();
                    var settings = sp.GetRequiredService<ISettingsService>();
                    return new NetworkMonitorService(detection, settings.Settings.MonitorIntervalSeconds);
                });
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<MainWindow>();
            })
            .Build();

        await host.StartAsync();

        var settingsService = host.Services.GetRequiredService<ISettingsService>();
        await settingsService.LoadAsync();

        var mainWindow = host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        var settingsService = host.Services.GetRequiredService<ISettingsService>();
        await settingsService.SaveAsync();

        await host.StopAsync();
        host.Dispose();
        base.OnExit(e);
    }
}
