using OpenDFIR.Contracts.Enums;

namespace OpenDFIR.Core.Interfaces;

public interface IPlatformService
{
    SupportedPlatform CurrentPlatform { get; }

    bool IsAdministrator();
}

