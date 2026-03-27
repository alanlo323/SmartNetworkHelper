namespace SmartNetworkHelper.Models;

public enum NetworkAdapterType
{
    Wired,
    Wireless,
    Unknown
}

public class NetworkAdapter
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public NetworkAdapterType AdapterType { get; set; }
    public bool IsConnected { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public string SubnetMask { get; set; } = string.Empty;
    public string DefaultGateway { get; set; } = string.Empty;
    public string MacAddress { get; set; } = string.Empty;
    public long LinkSpeedMbps { get; set; }
    public int InterfaceIndex { get; set; }
    public string DnsServers { get; set; } = string.Empty;
    public DateTime LastUpdated { get; set; }

    public override string ToString() => string.IsNullOrEmpty(Description) ? Name : $"{Name} ({Description})";
}
