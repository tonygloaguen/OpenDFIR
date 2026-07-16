using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Interfaces;

public interface IInvestigationExporter
{
    Task<string> ExportAsync(
        InvestigationContext context,
        string outputDirectory,
        CancellationToken cancellationToken = default);
}
