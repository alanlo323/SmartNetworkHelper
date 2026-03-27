using SmartNetworkHelper.Models;

namespace SmartNetworkHelper.Services.Interfaces;

public class NetworkStatusChangedEventArgs(NetworkAdapter adapter) : EventArgs
{
    public NetworkAdapter Adapter { get; } = adapter;
}

public interface INetworkMonitorService
{
    event EventHandler<NetworkStatusChangedEventArgs>? StatusChanged;
    Task StartAsync();
    Task StopAsync();
    bool IsRunning { get; }
}
