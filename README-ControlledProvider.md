# Controlled provider integration

This change adds a deterministic .NET 10 provider and an end-to-end test for
the OpenDFIR provider execution pipeline.

## Add the project to the solution

From the repository root:

```powershell
dotnet sln OpenDFIR.slnx add OpenDFIR.TestProvider/OpenDFIR.TestProvider.csproj
```

The test project also has a direct project reference, so the controlled
provider is built and copied beside the test assembly automatically.

## Run the end-to-end test

```powershell
dotnet test OpenDFIR.Tests/OpenDFIR.Tests.csproj --filter FullyQualifiedName~ControlledProviderPipelineTests
```

Then run the complete suite:

```powershell
dotnet build OpenDFIR.slnx
dotnet test OpenDFIR.slnx --no-build
```

The integration test verifies:

- discovery of the generated `provider.json`;
- platform, executable, and SHA-256 validation;
- execution by the real `ProcessProviderRunner`;
- isolated execution workspace creation;
- exported investigation context;
- all four `OPENDFIR_*` variables;
- custom environment variables and command-line arguments;
- provider stdout, stderr, and exit code;
- provider output, `stdout.log`, `stderr.log`, and `execution.json`.
