using System.Net.NetworkInformation;
using SmartNetworkHelper.Models;
using SmartNetworkHelper.Services.Interfaces;

namespace SmartNetworkHelper.Services;

public class NetworkMonitorService : INetworkMonitorService
{
    private readonly INetworkDetectionService detectionService;
    private readonly int intervalSeconds;
    private CancellationTokenSource? cts;
    private Task? monitorTask;
    private Dictionary<string, (long Received, long Sent)> previousBytes = [];
    private Dictionary<string, (bool IsConnected, string IpAddress)> lastKnownState = [];

    public event EventHandler<NetworkStatusChangedEventArgs>? StatusChanged;
    public bool IsRunning { get; private set; }

    public NetworkMonitorService(INetworkDetectionService detectionService, int intervalSeconds = 5)
    {
        this.detectionService = detectionService;
        this.intervalSeconds = intervalSeconds;
        NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
        NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
    }

    public Task StartAsync()
    {
        if (IsRunning) return Task.CompletedTask;

        cts = new CancellationTokenSource();
        IsRunning = true;
        monitorTask = RunMonitorLoopAsync(cts.Token);
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        if (!IsRunning) return;

        cts?.Cancel();
        if (monitorTask is not null)
            await monitorTask.ConfigureAwait(false);

        IsRunning = false;
        cts?.Dispose();
        cts = null;
    }

    private async Task RunMonitorLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds));
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                var adapters = await detectionService.GetAllAdaptersAsync();
                NotifyChangedAdapters(adapters, forceNotify: false);
            }
        }
        catch (OperationCanceledException)
        {
            // 正常結束
        }
    }

    private void NotifyChangedAdapters(IReadOnlyList<NetworkAdapter> adapters, bool forceNotify)
    {
        foreach (var adapter in adapters)
        {
            var key = adapter.Id;
            var current = (adapter.IsConnected, adapter.IpAddress);

            // 狀態沒有改變時跳過，避免不必要的 UI 更新
            if (!forceNotify
                && lastKnownState.TryGetValue(key, out var prev)
                && prev.IsConnected == current.IsConnected
                && prev.IpAddress == current.IpAddress)
            {
                continue;
            }

            lastKnownState[key] = current;
            StatusChanged?.Invoke(this, new NetworkStatusChangedEventArgs(adapter));
        }
    }

    private void TriggerStatusRefresh(string eventName)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                var adapters = await detectionService.GetAllAdaptersAsync();
                NotifyChangedAdapters(adapters, forceNotify: true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NetworkMonitor] {eventName} 失敗: {ex}");
            }
        });
    }

    private void OnNetworkAddressChanged(object? sender, EventArgs e) =>
        TriggerStatusRefresh(nameof(OnNetworkAddressChanged));

    private void OnNetworkAvailabilityChanged(object? sender, NetworkAvailabilityEventArgs e) =>
        TriggerStatusRefresh(nameof(OnNetworkAvailabilityChanged));
}
