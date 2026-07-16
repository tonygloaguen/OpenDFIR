# OpenDFIR controlled test provider

This executable is used only by the Provider Host integration test. It provides
a deterministic, cross-platform process that validates the provider execution
contract before a real DFIR tool such as Sherlock is launched.

The provider:

- reads `OPENDFIR_PROVIDER_ID`, `OPENDFIR_EXECUTION_ID`,
  `OPENDFIR_OUTPUT_DIR`, and `OPENDFIR_CONTEXT`;
- reads the exported investigation context;
- receives command-line arguments and one controlled custom variable;
- writes `controlled-provider-output.json` to the isolated execution workspace;
- writes a known message to both stdout and stderr;
- returns exit code `0` when the contract is satisfied.

`ControlledProviderPipelineTests` packages the build output in a temporary
provider directory, generates `provider.json` with the executable's real
SHA-256, discovers and validates the manifest, and executes the provider with
`ProcessProviderRunner`.
