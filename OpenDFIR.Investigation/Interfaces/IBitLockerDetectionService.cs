using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Interfaces;

public interface IBitLockerDetectionService
{
    Task<BitLockerInfo> DetectAsync(
        string driveLetter,
        CancellationToken cancellationToken = default);
}
