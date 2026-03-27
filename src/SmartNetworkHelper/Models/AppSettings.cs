namespace SmartNetworkHelper.Models;

public class AppSettings
{
    public string Version { get; set; } = "1.0";
    public string? WiredAdapterId { get; set; }
    public string? WirelessAdapterId { get; set; }
    public List<NetworkRoute> SavedRoutes { get; set; } = [];
    public bool AutoApplyRoutesOnStartup { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public int MonitorIntervalSeconds { get; set; } = 5;
    public bool ShowNotifications { get; set; } = true;
    public WindowSettings Window { get; set; } = new();
}

public class WindowSettings
{
    public double Left { get; set; } = 100;
    public double Top { get; set; } = 100;
    public double Width { get; set; } = 960;
    public double Height { get; set; } = 700;
}
