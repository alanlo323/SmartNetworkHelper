using System.Management;
using System.Net.NetworkInformation;
using SmartNetworkHelper.Models;
using SmartNetworkHelper.Services.Interfaces;

namespace SmartNetworkHelper.Services;

public class NetworkDetectionService : INetworkDetectionService
{
    private volatile List<NetworkAdapter> cachedAdapters = [];

    public async Task<IReadOnlyList<NetworkAdapter>> GetAllAdaptersAsync()
    {
        var fresh = await Task.Run(FetchAdapters);
        cachedAdapters = fresh;
        return fresh.AsReadOnly();
    }

    public async Task<NetworkAdapter?> GetAdapterByIdAsync(string id)
    {
        var snapshot = cachedAdapters;
        if (snapshot.Count == 0)
            return (await GetAllAdaptersAsync()).FirstOrDefault(a => a.Id == id);
        return snapshot.FirstOrDefault(a => a.Id == id);
    }

    public IReadOnlyList<NetworkAdapter> GetWiredAdapters()
    {
        var snapshot = cachedAdapters;
        return snapshot.Where(a => a.AdapterType == NetworkAdapterType.Wired).ToList().AsReadOnly();
    }

    public IReadOnlyList<NetworkAdapter> GetWirelessAdapters()
    {
        var snapshot = cachedAdapters;
        return snapshot.Where(a => a.AdapterType == NetworkAdapterType.Wireless).ToList().AsReadOnly();
    }

    private static List<NetworkAdapter> FetchAdapters()
    {
        var result = new List<NetworkAdapter>();
        var speedMap = GetSpeedMap();

        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback
                or NetworkInterfaceType.Tunnel
                or NetworkInterfaceType.Unknown)
                continue;

            var adapterType = ni.NetworkInterfaceType switch
            {
                NetworkInterfaceType.Ethernet => NetworkAdapterType.Wired,
                NetworkInterfaceType.Wireless80211 => NetworkAdapterType.Wireless,
                _ => NetworkAdapterType.Unknown
            };

            if (adapterType == NetworkAdapterType.Unknown) continue;

            var ipProps = ni.GetIPProperties();
            var ipv4 = ipProps.UnicastAddresses
                .FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);

            var gateway = ipProps.GatewayAddresses
                .FirstOrDefault(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);

            var dns = string.Join(", ", ipProps.DnsAddresses
                .Where(d => d.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                .Select(d => d.ToString()));

            var mac = string.Join(":", ni.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2")));

            speedMap.TryGetValue(ni.Name, out long speedMbps);
            if (speedMbps == 0 && ni.Speed > 0)
                speedMbps = ni.Speed / 1_000_000;

            result.Add(new NetworkAdapter
            {
                Id = ni.Id,
                Name = ni.Name,
                Description = ni.Description,
                AdapterType = adapterType,
                IsConnected = ni.OperationalStatus == OperationalStatus.Up,
                IpAddress = ipv4?.Address.ToString() ?? string.Empty,
                SubnetMask = ipv4?.IPv4Mask.ToString() ?? string.Empty,
                DefaultGateway = gateway?.Address.ToString() ?? string.Empty,
                MacAddress = mac,
                LinkSpeedMbps = speedMbps,
                InterfaceIndex = ipProps.GetIPv4Properties()?.Index ?? 0,
                DnsServers = dns,
                LastUpdated = DateTime.Now
            });
        }

        return result;
    }

    private static Dictionary<string, long> GetSpeedMap()
    {
        var map = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, Speed FROM Win32_NetworkAdapter WHERE NetConnectionStatus IS NOT NULL");
            foreach (ManagementObject obj in searcher.Get())
            {
                var name = obj["Name"]?.ToString();
                if (name is null) continue;
                if (obj["Speed"] is ulong speed)
                    map[name] = (long)(speed / 1_000_000);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NetworkDetection] WMI 查詢失敗，回退至 NetworkInterface.Speed: {ex.Message}");
        }
        return map;
    }
}
