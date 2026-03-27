using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartNetworkHelper.Helpers;
using SmartNetworkHelper.Models;
using SmartNetworkHelper.Services.Interfaces;

namespace SmartNetworkHelper.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly INetworkDetectionService detectionService;
    private readonly IRouteManagementService routeService;
    private readonly ISettingsService settingsService;
    private readonly INetworkMonitorService monitorService;

    private CancellationTokenSource? saveDebounce;

    [ObservableProperty] private ObservableCollection<NetworkAdapter> wiredAdapters = [];
    [ObservableProperty] private ObservableCollection<NetworkAdapter> wirelessAdapters = [];
    [ObservableProperty] private NetworkAdapter? selectedWiredAdapter;
    [ObservableProperty] private NetworkAdapter? selectedWirelessAdapter;
    [ObservableProperty] private NetworkAdapterViewModel? wiredStatus;
    [ObservableProperty] private NetworkAdapterViewModel? wirelessStatus;
    [ObservableProperty] private ObservableCollection<RouteRuleViewModel> routeRules = [];
    [ObservableProperty] private ObservableCollection<string> activityLog = [];
    [ObservableProperty] private bool isMonitoring;
    [ObservableProperty] private bool isAdminMode;
    [ObservableProperty] private string statusMessage = "就緒";
    [ObservableProperty] private DateTime lastUpdated = DateTime.Now;
    [ObservableProperty] private bool isBusy;

    public MainViewModel(
        INetworkDetectionService detectionService,
        IRouteManagementService routeService,
        ISettingsService settingsService,
        INetworkMonitorService monitorService)
    {
        this.detectionService = detectionService;
        this.routeService = routeService;
        this.settingsService = settingsService;
        this.monitorService = monitorService;

        IsAdminMode = AdminPrivilegeHelper.IsRunningAsAdmin();
        monitorService.StatusChanged += OnNetworkStatusChanged;
    }

    public async Task InitializeAsync()
    {
        await RefreshAdaptersAsync();

        // 還原上次選擇的網卡
        var settings = settingsService.Settings;
        if (!string.IsNullOrEmpty(settings.WiredAdapterId))
            SelectedWiredAdapter = WiredAdapters.FirstOrDefault(a => a.Id == settings.WiredAdapterId);
        if (!string.IsNullOrEmpty(settings.WirelessAdapterId))
            SelectedWirelessAdapter = WirelessAdapters.FirstOrDefault(a => a.Id == settings.WirelessAdapterId);

        // 還原路由規則
        RouteRules = new ObservableCollection<RouteRuleViewModel>(
            settings.SavedRoutes.Select(RouteRuleViewModel.FromModel));

        // 啟動監控
        await monitorService.StartAsync();
        IsMonitoring = monitorService.IsRunning;

        // 自動套用路由
        if (settings.AutoApplyRoutesOnStartup
            && SelectedWiredAdapter is not null
            && SelectedWirelessAdapter is not null
            && IsAdminMode)
        {
            await ApplyRoutesAsync();
        }
    }

    [RelayCommand]
    private async Task RefreshAdaptersAsync()
    {
        IsBusy = true;
        StatusMessage = "正在偵測網路介面卡...";
        try
        {
            var adapters = await detectionService.GetAllAdaptersAsync();
            var wired = adapters.Where(a => a.AdapterType == NetworkAdapterType.Wired).ToList();
            var wireless = adapters.Where(a => a.AdapterType == NetworkAdapterType.Wireless).ToList();

            Application.Current.Dispatcher.Invoke(() =>
            {
                WiredAdapters = new ObservableCollection<NetworkAdapter>(wired);
                WirelessAdapters = new ObservableCollection<NetworkAdapter>(wireless);
            });

            SelectedWiredAdapter = PreserveOrSelectAdapter(SelectedWiredAdapter, WiredAdapters);
            SelectedWirelessAdapter = PreserveOrSelectAdapter(SelectedWirelessAdapter, WirelessAdapters);

            LastUpdated = DateTime.Now;
            StatusMessage = $"已偵測到 {wired.Count} 個有線、{wireless.Count} 個無線介面卡";
            AddLog($"網路偵測完成：{wired.Count} 有線, {wireless.Count} 無線");
        }
        catch (Exception ex)
        {
            StatusMessage = $"偵測失敗: {ex.Message}";
            AddLog($"[錯誤] 偵測網卡失敗: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanApplyRoutes))]
    private async Task ApplyRoutesAsync()
    {
        if (SelectedWiredAdapter is null || SelectedWirelessAdapter is null) return;

        IsBusy = true;
        StatusMessage = "正在套用路由規則...";
        try
        {
            var customRoutes = RouteRules.Select((r, i) => r.ToModel(Guid.NewGuid().ToString())).ToList();
            var (success, message) = await routeService.ApplyRoutesAsync(
                customRoutes,
                SelectedWiredAdapter,
                SelectedWirelessAdapter);

            StatusMessage = success ? "路由規則已成功套用" : $"部分路由失敗: {message}";
            AddLog(success ? "路由規則套用成功" : $"[警告] {message}");
        }
        catch (Exception ex)
        {
            StatusMessage = $"套用失敗: {ex.Message}";
            AddLog($"[錯誤] 套用路由失敗: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanApplyRoutes() =>
        IsAdminMode && SelectedWiredAdapter is not null && SelectedWirelessAdapter is not null;

    [RelayCommand(CanExecute = nameof(CanClearRoutes))]
    private async Task ClearRoutesAsync()
    {
        IsBusy = true;
        StatusMessage = "正在清除路由規則...";
        try
        {
            await routeService.RemoveAllManagedRoutesAsync();
            StatusMessage = "路由規則已清除";
            AddLog("路由規則已清除");
        }
        catch (Exception ex)
        {
            StatusMessage = $"清除失敗: {ex.Message}";
            AddLog($"[錯誤] 清除路由失敗: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanClearRoutes() => IsAdminMode;

    [RelayCommand]
    private void AddRouteRule()
    {
        RouteRules.Add(new RouteRuleViewModel
        {
            Description = "新路由規則",
            DestinationNetwork = "192.168.0.0",
            SubnetMask = "255.255.0.0",
            RouteType = RouteType.Internal,
            IsEnabled = true
        });
        SaveSettingsDebounced();
    }

    [RelayCommand]
    private void DeleteRouteRule(RouteRuleViewModel? rule)
    {
        if (rule is null) return;
        RouteRules.Remove(rule);
        SaveSettingsDebounced();
    }

    [RelayCommand]
    private void RequestAdminRestart()
    {
        AdminPrivilegeHelper.RestartAsAdmin();
    }

    partial void OnSelectedWiredAdapterChanged(NetworkAdapter? value) =>
        OnAdapterSelectionChanged(value, isWired: true);

    partial void OnSelectedWirelessAdapterChanged(NetworkAdapter? value) =>
        OnAdapterSelectionChanged(value, isWired: false);

    private void OnAdapterSelectionChanged(NetworkAdapter? value, bool isWired)
    {
        if (isWired)
            WiredStatus = value is not null ? new NetworkAdapterViewModel(value) : null;
        else
            WirelessStatus = value is not null ? new NetworkAdapterViewModel(value) : null;

        ApplyRoutesCommand.NotifyCanExecuteChanged();
        SaveSettingsDebounced();
    }

    private static NetworkAdapter? PreserveOrSelectAdapter(
        NetworkAdapter? current, ObservableCollection<NetworkAdapter> adapters)
    {
        if (current is not null)
            return adapters.FirstOrDefault(a => a.Id == current.Id) ?? adapters.FirstOrDefault();
        return adapters.FirstOrDefault();
    }

    private void OnNetworkStatusChanged(object? sender, NetworkStatusChangedEventArgs e)
    {
        Application.Current.Dispatcher.InvokeAsync(() =>
        {
            LastUpdated = DateTime.Now;

            if (SelectedWiredAdapter?.Id == e.Adapter.Id)
            {
                SelectedWiredAdapter = e.Adapter;
                WiredStatus?.UpdateFrom(e.Adapter);
            }
            else if (SelectedWirelessAdapter?.Id == e.Adapter.Id)
            {
                SelectedWirelessAdapter = e.Adapter;
                WirelessStatus?.UpdateFrom(e.Adapter);
            }
        });
    }

    private void SaveSettingsDebounced()
    {
        saveDebounce?.Cancel();
        saveDebounce?.Dispose();
        saveDebounce = new CancellationTokenSource();
        var token = saveDebounce.Token;

        _ = Task.Delay(500, token).ContinueWith(
            async t =>
            {
                if (t.IsCanceled) return;
                try
                {
                    await SaveSettingsAsync();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[MainViewModel] 儲存設定失敗: {ex}");
                }
            },
            TaskScheduler.Default);
    }

    private async Task SaveSettingsAsync()
    {
        var settings = settingsService.Settings;
        settings.WiredAdapterId = SelectedWiredAdapter?.Id;
        settings.WirelessAdapterId = SelectedWirelessAdapter?.Id;
        settings.SavedRoutes = RouteRules
            .Select((r, i) => r.ToModel(Guid.NewGuid().ToString()))
            .ToList();
        await settingsService.SaveAsync();
    }

    private void AddLog(string message)
    {
        var entry = $"[{DateTime.Now:HH:mm:ss}] {message}";
        Application.Current.Dispatcher.InvokeAsync(() =>
        {
            ActivityLog.Insert(0, entry);
            if (ActivityLog.Count > 200)
                ActivityLog.RemoveAt(ActivityLog.Count - 1);
        });
    }
}
