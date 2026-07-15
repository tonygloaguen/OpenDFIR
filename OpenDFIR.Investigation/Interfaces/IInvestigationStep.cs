using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Interfaces;

public interface IInvestigationStep
{
    string Name { get; }

    Task ExecuteAsync(
        InvestigationContext context,
        CancellationToken cancellationToken = default);
}
