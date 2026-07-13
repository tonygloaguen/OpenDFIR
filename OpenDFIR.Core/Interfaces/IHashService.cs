namespace OpenDFIR.Core.Interfaces;

public interface IHashService
{
    Task<string> ComputeSha256Async(
        string filePath,
        CancellationToken cancellationToken = default);
}

