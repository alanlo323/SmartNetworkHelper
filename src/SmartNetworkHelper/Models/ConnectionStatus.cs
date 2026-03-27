namespace SmartNetworkHelper.Models;

public record ConnectionStatus(
    bool IsConnected,
    string IpAddress,
    string Gateway,
    long SpeedMbps,
    DateTime Timestamp
);
