using SmartNetworkHelper.Models;

namespace SmartNetworkHelper.Services.Interfaces;

public interface IRouteManagementService
{
    Task<bool> AddRouteAsync(NetworkRoute route, NetworkAdapter targetAdapter);
    Task<bool> RemoveRouteAsync(NetworkRoute route);
    Task<(bool Success, string Message)> ApplyRoutesAsync(
        IEnumerable<NetworkRoute> customRoutes,
        NetworkAdapter wiredAdapter,
        NetworkAdapter wirelessAdapter);
    Task<bool> RemoveAllManagedRoutesAsync();
    Task<IReadOnlyList<string>> GetCurrentRoutesAsync();
}
