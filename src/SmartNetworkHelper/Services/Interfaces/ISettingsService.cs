using SmartNetworkHelper.Models;

namespace SmartNetworkHelper.Services.Interfaces;

public interface ISettingsService
{
    AppSettings Settings { get; }
    Task LoadAsync();
    Task SaveAsync();
    Task ResetAsync();
    string SettingsFilePath { get; }
}
