# Running the scaffold test

Run these commands from the repository root in PowerShell 7.4 or later with the .NET 11 SDK and .NET 10 and 11 runtimes installed.

```powershell
$version = '0.2.0-local.1'
dotnet restore Mu.slnx
dotnet build Mu.slnx --no-restore -p:PackageVersion=$version
dotnet pack Mu.slnx --no-build --configuration Debug --output ./artifacts/acceptance -p:PackageVersion=$version -p:BuildProjectReferences=false
./scripts/Test-Scaffold.ps1 -Packages ./artifacts/acceptance -Version $version
```

Use the same package version during build and pack. The components assembly records that version for the generated project references.

The test creates a temporary directory outside the repository. It installs the candidate packages, generates an account solution with `Open` and `Rename`, builds the solution, and runs a separate consumer against both features. It checks that the two historical account names are distinct and that calling `Save` on the unchanged account returns the revision committed by `Rename`. The generated application uses in-memory persistence and requires no external server.

The test resolves Mu packages exclusively from the specified package directory. Other dependencies come from NuGet.org by default. Pass `-DependencySource` to use a local feed instead.