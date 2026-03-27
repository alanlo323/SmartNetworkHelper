using CommunityToolkit.Mvvm.ComponentModel;
using SmartNetworkHelper.Helpers;
using SmartNetworkHelper.Models;

namespace SmartNetworkHelper.ViewModels;

public partial class RouteRuleViewModel : ObservableObject
{
    [ObservableProperty] private bool isEnabled = true;
    [ObservableProperty] private string destinationNetwork = string.Empty;
    [ObservableProperty] private string subnetMask = string.Empty;
    [ObservableProperty] private string gateway = string.Empty;
    [ObservableProperty] private RouteType routeType = RouteType.Internal;
    [ObservableProperty] private string description = string.Empty;
    [ObservableProperty] private int metric = 1;

    public string CidrNotation => IpAddressHelper.ToCidr(DestinationNetwork, SubnetMask);

    public string RouteTypeDisplayName => RouteType switch
    {
        RouteType.Internal => "內網",
        RouteType.External => "外網",
        RouteType.Custom => "自訂",
        _ => string.Empty
    };

    public NetworkRoute ToModel(string id) => new()
    {
        Id = id,
        DestinationNetwork = DestinationNetwork,
        SubnetMask = SubnetMask,
        Gateway = Gateway,
        RouteType = RouteType,
        Description = Description,
        Metric = Metric,
        IsActive = IsEnabled
    };

    public static RouteRuleViewModel FromModel(NetworkRoute route) => new()
    {
        IsEnabled = route.IsActive,
        DestinationNetwork = route.DestinationNetwork,
        SubnetMask = route.SubnetMask,
        Gateway = route.Gateway,
        RouteType = route.RouteType,
        Description = route.Description,
        Metric = route.Metric
    };
}
