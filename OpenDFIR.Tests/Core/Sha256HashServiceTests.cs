using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.Tests.Core;

public sealed class Sha256HashServiceTests
{
    [Fact]
    public async Task ComputeSha256Async_ReturnsExpectedHash()
    {
        string temporaryFile = Path.GetTempFileName();

        try
        {
            await File.WriteAllTextAsync(
                temporaryFile,
                "OpenDFIR");

            var service = new Sha256HashService();

            string result =
                await service.ComputeSha256Async(temporaryFile);

            Assert.Equal(64, result.Length);
            Assert.Matches("^[A-F0-9]{64}$", result);
        }
        finally
        {
            File.Delete(temporaryFile);
        }
    }
}

