using OpenDFIR.Investigation.Interfaces;
using OpenDFIR.Investigation.Models;
using OpenDFIR.Investigation.Pipeline;

namespace OpenDFIR.Tests.Investigation;

public sealed class InvestigationPipelineTests
{
    [Fact]
    public async Task ExecuteAsync_RunsRegisteredSteps()
    {
        var context = new InvestigationContext();
        var pipeline = new InvestigationPipeline();

        pipeline.AddStep(new FakeStep());

        await pipeline.ExecuteAsync(context);

        Assert.True(
            (bool)context.Metadata["Executed"]);
    }

    [Fact]
    public void AddStep_AddsStepToPipeline()
    {
        var pipeline = new InvestigationPipeline();

        pipeline.AddStep(new FakeStep());

        Assert.Single(pipeline.Steps);
    }

    private sealed class FakeStep : IInvestigationStep
    {
        public string Name => "Fake";

        public Task ExecuteAsync(
            InvestigationContext context,
            CancellationToken cancellationToken = default)
        {
            context.Metadata["Executed"] = true;

            return Task.CompletedTask;
        }
    }
}
