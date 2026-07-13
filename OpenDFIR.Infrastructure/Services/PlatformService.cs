using System.Runtime.InteropServices;
using System.Security.Principal;
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Core.Interfaces;

namespace OpenDFIR.Infrastructure.Services;

public sealed class PlatformService : IPlatformService
{
    public SupportedPlatform CurrentPlatform =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? SupportedPlatform.Windows
            : SupportedPlatform.Linux;

    public bool IsAdministrator()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);

            return principal.IsInRole(
                WindowsBuiltInRole.Administrator);
        }

        return string.Equals(
            Environment.UserName,
            "root",
            StringComparison.Ordinal);
    }
}
