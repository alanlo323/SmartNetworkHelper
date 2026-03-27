using System.Diagnostics;
using SmartNetworkHelper.Helpers;
using SmartNetworkHelper.Models;
using SmartNetworkHelper.Services.Interfaces;

namespace SmartNetworkHelper.Services;

public class RouteManagementService : IRouteManagementService
{
    private const int ManagedMetricBase = 1;
    private const int DefaultGatewayMetric = 10;

    // 內建的三個私有網段路由
    private static readonly (string Network, string Mask, RouteType Type)[] DefaultInternalRoutes =
    [
        ("10.0.0.0",   "255.0.0.0",     RouteType.Internal),
        ("172.16.0.0", "255.240.0.0",   RouteType.Internal),
        ("192.168.0.0","255.255.0.0",   RouteType.Internal),
    ];

    public async Task<bool> AddRouteAsync(NetworkRoute route, NetworkAdapter targetAdapter)
    {
        if (!ValidateRouteFields(route.DestinationNetwork, route.SubnetMask, route.Gateway, route.Metric))
            return false;

        var args = BuildRouteAddArgs(
            route.DestinationNetwork,
            route.SubnetMask,
            route.Gateway,
            targetAdapter.InterfaceIndex,
            route.Metric);
        var (exitCode, _) = await RunRouteCommandAsync(args);
        return exitCode == 0;
    }

    public async Task<bool> RemoveRouteAsync(NetworkRoute route)
    {
        if (!IpAddressHelper.IsValidIpAddress(route.DestinationNetwork) ||
            !IpAddressHelper.IsValidSubnetMask(route.SubnetMask))
            return false;

        var args = $"delete {route.DestinationNetwork} mask {route.SubnetMask}";
        var (exitCode, _) = await RunRouteCommandAsync(args);
        return exitCode == 0;
    }

    public async Task<(bool Success, string Message)> ApplyRoutesAsync(
        IEnumerable<NetworkRoute> customRoutes,
        NetworkAdapter wiredAdapter,
        NetworkAdapter wirelessAdapter)
    {
        await RemoveAllManagedRoutesAsync();

        var tasks = new List<(string Label, Task<(int ExitCode, string Output)> Task)>();

        if (!string.IsNullOrEmpty(wirelessAdapter.DefaultGateway))
        {
            var args = BuildRouteAddArgs("0.0.0.0", "0.0.0.0",
                wirelessAdapter.DefaultGateway, wirelessAdapter.InterfaceIndex, DefaultGatewayMetric);
            tasks.Add(("預設路由", RunRouteCommandAsync(args)));
        }

        if (!string.IsNullOrEmpty(wiredAdapter.DefaultGateway))
        {
            foreach (var (network, mask, _) in DefaultInternalRoutes)
            {
                var args = BuildRouteAddArgs(network, mask,
                    wiredAdapter.DefaultGateway, wiredAdapter.InterfaceIndex, ManagedMetricBase);
                tasks.Add(($"路由 {network}/{mask}", RunRouteCommandAsync(args)));
            }
        }

        foreach (var route in customRoutes.Where(r => r.IsActive))
        {
            var adapter = route.RouteType == RouteType.Internal ? wiredAdapter : wirelessAdapter;
            var gateway = string.IsNullOrEmpty(route.Gateway) ? adapter.DefaultGateway : route.Gateway;
            if (string.IsNullOrEmpty(gateway)) continue;

            if (!ValidateRouteFields(route.DestinationNetwork, route.SubnetMask, gateway, route.Metric))
            {
                tasks.Add(($"自訂路由 '{route.Description}' 欄位無效，已略過",
                    Task.FromResult((-2, string.Empty))));
                continue;
            }

            var routeArgs = BuildRouteAddArgs(route.DestinationNetwork, route.SubnetMask,
                gateway, adapter.InterfaceIndex, route.Metric);
            tasks.Add(($"自訂路由 {route.Description}", RunRouteCommandAsync(routeArgs)));
        }

        await Task.WhenAll(tasks.Select(t => t.Task));

        var errors = tasks
            .Where(t => t.Task.Result.ExitCode != 0)
            .Select(t => t.Task.Result.ExitCode == -2
                ? t.Label
                : $"{t.Label} 設定失敗: {t.Task.Result.Output}")
            .ToList();

        return errors.Count == 0
            ? (true, "所有路由已成功套用")
            : (false, string.Join("\n", errors));
    }

    public async Task<bool> RemoveAllManagedRoutesAsync()
    {
        var deleteTasks = new List<Task>
        {
            RunRouteCommandAsync("delete 0.0.0.0 mask 0.0.0.0")
        };
        deleteTasks.AddRange(DefaultInternalRoutes.Select(
            r => RunRouteCommandAsync($"delete {r.Network} mask {r.Mask}")));

        await Task.WhenAll(deleteTasks);
        return true;
    }

    public async Task<IReadOnlyList<string>> GetCurrentRoutesAsync()
    {
        var (_, output) = await RunRouteCommandAsync("print");
        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                     .Select(l => l.Trim())
                     .Where(l => l.Length > 0)
                     .ToList()
                     .AsReadOnly();
    }

    private static bool ValidateRouteFields(string network, string mask, string gateway, int metric)
    {
        if (!IpAddressHelper.IsValidIpAddress(network)) return false;
        if (!IpAddressHelper.IsValidSubnetMask(mask)) return false;
        if (!string.IsNullOrEmpty(gateway) && !IpAddressHelper.IsValidIpAddress(gateway)) return false;
        if (metric < 1 || metric > 9999) return false;
        return true;
    }

    private static string BuildRouteAddArgs(
        string network, string mask, string gateway, int interfaceIndex, int metric)
    {
        return $"add {network} mask {mask} {gateway} metric {metric} IF {interfaceIndex}";
    }

    private static async Task<(int ExitCode, string Output)> RunRouteCommandAsync(string arguments)
    {
        try
        {
            var psi = new ProcessStartInfo("route", arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process is null) return (-1, "無法啟動 route 程序");

            var output = await process.StandardOutput.ReadToEndAsync();
            var error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            return (process.ExitCode, string.IsNullOrEmpty(error) ? output : error);
        }
        catch (Exception ex)
        {
            return (-1, ex.Message);
        }
    }
}
