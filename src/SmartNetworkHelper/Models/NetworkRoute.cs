namespace SmartNetworkHelper.Models;

public enum RouteType
{
    Internal,
    External,
    Custom
}

public class NetworkRoute
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Description { get; set; } = string.Empty;
    public string DestinationNetwork { get; set; } = string.Empty;
    public string SubnetMask { get; set; } = string.Empty;
    public string Gateway { get; set; } = string.Empty;
    public string TargetAdapterId { get; set; } = string.Empty;
    public RouteType RouteType { get; set; }
    public int Metric { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public bool IsPersistent { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
