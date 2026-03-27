using SmartNetworkHelper.Models;

namespace SmartNetworkHelper.Services.Interfaces;

public interface INetworkDetectionService
{
    Task<IReadOnlyList<NetworkAdapter>> GetAllAdaptersAsync();
    Task<NetworkAdapter?> GetAdapterByIdAsync(string id);
    IReadOnlyList<NetworkAdapter> GetWiredAdapters();
    IReadOnlyList<NetworkAdapter> GetWirelessAdapters();
}
