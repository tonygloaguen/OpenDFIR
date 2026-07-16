# Sherlock interactive launch

Sherlock Disk Imager 0.1.0 is a Windows GUI application. Its official
documentation does not publish a command-line interface. OpenDFIR therefore
launches it as an interactive provider with an empty argument list.

The source repository and runtime root are intentionally separate:

```text
E:\Forensic                         runtime root
E:\Forensic\Tools                   third-party binaries (not versioned)
E:\Forensic\providers               deployed provider manifests
E:\Forensic\Sources\OpenDFIR        source repository
```

The source marker has `portableRoot: false`; the initialization script creates
the active runtime marker with `portableRoot: true`. `PortableRootLocator`
skips source markers and locates the runtime root while walking up the tree.

No acquisition starts automatically. The Provider Host waits for Sherlock to
close, then persists the execution record and captured standard streams.

## Smoke-test procedure

1. Initialize the runtime layout at the portable root.
2. Build and test the solution.
3. Start OpenDFIR from an elevated PowerShell session.
4. Select the validated Sherlock Disk Imager provider.
5. Click **Lancer l'application**.
6. Confirm that the Sherlock GUI opens. Do not start an acquisition yet.
7. Close Sherlock normally.
8. Confirm that OpenDFIR displays a successful completion and an execution
   directory.

```powershell
.\scripts\Initialize-PortableLayout.ps1 `
    -PortableRoot E:\Forensic

dotnet build .\OpenDFIR.slnx
dotnet test .\OpenDFIR.slnx --no-build

Start-Process `
    -FilePath "dotnet" `
    -Verb RunAs `
    -ArgumentList @(
        "run",
        "--project",
        ".\OpenDFIR.App\OpenDFIR.App.csproj"
    )
```

The complete suite contains 19 tests after this change.

After closing Sherlock, inspect the most recent execution record:

```powershell
$record = Get-ChildItem `
    -Path .\executions `
    -Filter execution.json `
    -File `
    -Recurse |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

Get-Content $record.FullName
Get-Content (Join-Path $record.DirectoryName "stdout.log")
Get-Content (Join-Path $record.DirectoryName "stderr.log")
```

Empty stdout and stderr are expected for a graphical application. The
important smoke-test result is an exit code of `0`, `isSuccess: true`, and a
workspace under `executions/<provider-id>/<execution-id>`.
