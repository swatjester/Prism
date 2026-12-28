# Maintaining Prism

## Build and test

Use Linux with Bash, Node.js 22+, and the .NET 10.0.100 SDK. Set DOTNET_ROOT to the SDK installation root containing the dotnet executable. From the project root run

```bash
git clone https://github.com/GenieClient/Genie5.git .genie
git -C .genie checkout --detach 256ef0c973094228cdcdf59939005452bb077d92
bash build/verify.sh
```

The script verifies three upstream interface files against build/contract.sha256, compiles a local reference assembly and builds Prism.dll with the embedded editor. Only Prism.dll ships. The response file and CompilerInputs.cs preserve the candidate build inputs. The SDK project is for development with GenieApi pointing to a compatible local contract DLL.

The checks exercise the highlight generator, startup gate and editor with synthetic data and simulated browser controls. They never load the plugin into Genie.

## Publish after live validation

1. Set the same numeric version in source/Prism.cs, source/Editor.html and CompilerInputs.cs. Update the release notes under releases. The runtime Version and stable tag determine update eligibility. The initial candidate retains its internal 0.9.3-review informational build string to preserve the tested bytes.
2. On a test profile, record baseline, check and apply, inspect fresh text, clear and compare baseline. Verify startup off and on, then clear and unload before replacing the DLL. Check the SHA-256 of the DLL actually tested.
3. In Actions, run **Verify and release** on main. Enter the exact tag (for example v0.9.3) and the tested DLL SHA-256. The workflow rejects an existing tag, a version mismatch or a different binary. It publishes a normal release with Prism.dll and its checksum. Push and pull request runs only verify.
4. Check the published asset, then test the two installation routes in README. Keep repo name Prism, DLL name Prism.dll and the lowercase v tag prefix. Never replace an already published version with different bytes.

The review build for v0.9.3 has SHA-256 `dab434f57390a89667bdb2aed519d1b1141a6b56ad89a8bea6c84193dd2a29a6`.

## Release target

Keep the publication command in `build/publish.sh`. Always target the triggering commit (`$GITHUB_SHA`). A temporary trigger must leave the script unchanged. Supply the tested binary hash separately. If main advances, verify the new head before publishing. Ordinary pushes exercise artifact transfer with a one-day checksum file only.
