using System.Net;

namespace SmartNetworkHelper.Helpers;

public static class IpAddressHelper
{
    public static string ToCidr(string network, string subnetMask)
    {
        if (string.IsNullOrEmpty(network) || string.IsNullOrEmpty(subnetMask))
            return network;

        try
        {
            var maskBytes = IPAddress.Parse(subnetMask).GetAddressBytes();
            int prefixLength = 0;
            foreach (var b in maskBytes)
            {
                var bits = b;
                while (bits != 0)
                {
                    prefixLength += bits & 1;
                    bits >>= 1;
                }
            }
            return $"{network}/{prefixLength}";
        }
        catch (FormatException)
        {
            return network;
        }
    }

    public static bool IsValidIpAddress(string ip)
    {
        return IPAddress.TryParse(ip, out _);
    }

    public static bool IsValidSubnetMask(string mask)
    {
        if (!IPAddress.TryParse(mask, out var addr)) return false;
        var bytes = addr.GetAddressBytes();
        uint bits = BitConverter.ToUInt32(bytes.Reverse().ToArray(), 0);
        return bits == 0 || (bits & (~bits >> 1)) == 0;
    }

    public static string FormatSpeed(long bytes, double intervalSeconds)
    {
        if (intervalSeconds <= 0) return "0 bps";
        double bitsPerSecond = bytes * 8.0 / intervalSeconds;
        if (bitsPerSecond >= 1_000_000_000)
            return $"{bitsPerSecond / 1_000_000_000:F1} Gbps";
        if (bitsPerSecond >= 1_000_000)
            return $"{bitsPerSecond / 1_000_000:F1} Mbps";
        if (bitsPerSecond >= 1_000)
            return $"{bitsPerSecond / 1_000:F0} Kbps";
        return $"{bitsPerSecond:F0} bps";
    }
}
