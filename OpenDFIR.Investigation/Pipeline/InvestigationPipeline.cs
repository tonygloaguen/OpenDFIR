using OpenDFIR.Investigation.Interfaces;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Pipeline;

public sealed class InvestigationPipeline
{
    private readonly List<IInvestigationStep> _steps = [];

    public IReadOnlyList<IInvestigationStep> Steps =>
        _steps;

    public void AddStep(IInvestigationStep step)
    {
        ArgumentNullException.ThrowIfNull(step);

        _steps.Add(step);
    }

    public async Task ExecuteAsync(
        InvestigationContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (IInvestigationStep step in _steps)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await step.ExecuteAsync(
                context,
                cancellationToken);
        }
    }
}
