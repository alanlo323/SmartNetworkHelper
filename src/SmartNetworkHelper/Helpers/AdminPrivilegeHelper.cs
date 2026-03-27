using System.Security.Principal;

namespace SmartNetworkHelper.Helpers;

public static class AdminPrivilegeHelper
{
    public static bool IsRunningAsAdmin()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static void RestartAsAdmin()
    {
        var processPath = Environment.ProcessPath;
        if (processPath is null) return;

        var psi = new System.Diagnostics.ProcessStartInfo(processPath)
        {
            UseShellExecute = true,
            Verb = "runas"
        };

        System.Diagnostics.Process.Start(psi);
        System.Windows.Application.Current.Shutdown();
    }
}
