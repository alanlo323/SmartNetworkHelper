using System.IO;
using System.Text.Json;
using SmartNetworkHelper.Models;
using SmartNetworkHelper.Services.Interfaces;

namespace SmartNetworkHelper.Services;

public class SettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public AppSettings Settings { get; private set; } = new();

    public string SettingsFilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SmartNetworkHelper",
        "settings.json");

    public async Task LoadAsync()
    {
        if (!File.Exists(SettingsFilePath))
        {
            Settings = new AppSettings();
            return;
        }

        try
        {
            var json = await File.ReadAllTextAsync(SettingsFilePath);
            Settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsService] 載入設定失敗，將使用預設值: {ex}");
            Settings = new AppSettings();
        }
    }

    public async Task SaveAsync()
    {
        var dir = Path.GetDirectoryName(SettingsFilePath)!;
        Directory.CreateDirectory(dir);

        var tmpPath = SettingsFilePath + ".tmp";
        var json = JsonSerializer.Serialize(Settings, JsonOptions);
        await File.WriteAllTextAsync(tmpPath, json);

        if (File.Exists(SettingsFilePath))
        {
            File.Replace(tmpPath, SettingsFilePath, SettingsFilePath + ".bak");
        }
        else
        {
            File.Move(tmpPath, SettingsFilePath);
        }
    }

    public Task ResetAsync()
    {
        Settings = new AppSettings();
        return SaveAsync();
    }
}
