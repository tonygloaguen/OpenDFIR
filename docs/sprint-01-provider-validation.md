# Sprint 1 — Provider discovery and validation

## Status

Completed.

## Delivered capabilities

- portable-root discovery;
- recursive `provider.json` discovery;
- manifest deserialization and business validation;
- current-platform validation;
- executable resolution;
- SHA-256 integrity validation;
- Windows Authenticode validation;
- unsigned versus invalid-signature distinction;
- administrator requirement reporting;
- provider details panel;
- automated tests.

## Readiness rules

A provider is ready when:

- the current platform is supported;
- the executable exists;
- its SHA-256 matches the manifest;
- its digital signature is not invalid.

An unsigned executable is reported as a warning but remains usable when its SHA-256 is compliant.

## Sherlock expected result

```text
Availability: Ready or Ready with warning
Integrity: OK
Signature: OK or Warning
Platform: Windows
Privileges: OK or elevation required
```

## Security rationale

SHA-256 is a blocking integrity requirement. A missing or mismatched expected hash prevents readiness. An invalid Authenticode signature is blocking. A genuinely unsigned executable is non-blocking but visible.
