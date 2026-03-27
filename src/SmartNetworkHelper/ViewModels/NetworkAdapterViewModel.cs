using CommunityToolkit.Mvvm.ComponentModel;
using SmartNetworkHelper.Models;

namespace SmartNetworkHelper.ViewModels;

public partial class NetworkAdapterViewModel : ObservableObject
{
    [ObservableProperty] private NetworkAdapter adapter;
    [ObservableProperty] private long downloadSpeedBps;
    [ObservableProperty] private long uploadSpeedBps;

    public NetworkAdapterViewModel(NetworkAdapter adapter)
    {
        this.adapter = adapter;
    }

    public string DisplayName => Adapter.ToString();
    public bool IsConnected => Adapter.IsConnected;
    public string IpAddress => Adapter.IpAddress;
    public string DefaultGateway => Adapter.DefaultGateway;
    public string MacAddress => Adapter.MacAddress;
    public string DnsServers => Adapter.DnsServers;
    public long LinkSpeedMbps => Adapter.LinkSpeedMbps;

    public string ConnectionStatusText => Adapter.IsConnected ? "已連線" : "未連線";

    public string SpeedText => Adapter.IsConnected && Adapter.LinkSpeedMbps > 0
        ? $"{Adapter.LinkSpeedMbps} Mbps"
        : "--";

    partial void OnAdapterChanged(NetworkAdapter? oldValue, NetworkAdapter newValue)
    {
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(IsConnected));
        OnPropertyChanged(nameof(IpAddress));
        OnPropertyChanged(nameof(DefaultGateway));
        OnPropertyChanged(nameof(MacAddress));
        OnPropertyChanged(nameof(DnsServers));
        OnPropertyChanged(nameof(LinkSpeedMbps));
        OnPropertyChanged(nameof(ConnectionStatusText));
        OnPropertyChanged(nameof(SpeedText));
    }

    public void UpdateFrom(NetworkAdapter updated) => Adapter = updated;
}
