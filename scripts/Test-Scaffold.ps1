#Requires -Version 7.4
param(
    [Parameter(Mandatory)] [string] $Packages,
    [Parameter(Mandatory)] [string] $Version,
    [string] $DependencySource = 'https://api.nuget.org/v3/index.json'
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$feed = [Security.SecurityElement]::Escape((Resolve-Path -LiteralPath $Packages).Path)
$dependencies = [Security.SecurityElement]::Escape($DependencySource)
$workspace = [IO.Directory]::CreateTempSubdirectory('Mu-Scaffold-')

try {
    # Keep both consumers outside the repository so the build does not inherit Mu's MSBuild props.
    foreach ($project in 'Generate', 'Verify') {
        $folder = New-Item -ItemType Directory -Path (Join-Path $workspace.FullName $project)
        $source = Join-Path $PSScriptRoot "Scaffold/$project"
        Copy-Item -LiteralPath "$source/Program.cs", "$source/$project.csproj" -Destination $folder.FullName
    }

    # Restore Mu exclusively from this build, even if the global cache contains the same version.
    $config = Join-Path $workspace.FullName 'NuGet.Config'
    @"
<configuration>
  <packageSources>
    <clear />
    <add key="candidate" value="$feed" />
    <add key="dependencies" value="$dependencies" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="candidate">
      <package pattern="Mu" />
      <package pattern="Mu.*" />
      <package pattern="Muify" />
    </packageSource>
    <packageSource key="dependencies">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content -LiteralPath $config -Encoding utf8

    $restore = @('--configfile', $config, '--packages', (Join-Path $workspace.FullName 'packages'), '-m:1')
    $generate = Join-Path $workspace.FullName 'Generate/Generate.csproj'
    $solution = Join-Path $workspace.FullName 'Acme.Bank.slnx'
    $verify = Join-Path $workspace.FullName 'Verify/Verify.csproj'

    dotnet restore $generate @restore "-p:MuVersion=$Version"
    dotnet run --project $generate --no-restore --disable-build-servers "-p:MuVersion=$Version" -- $workspace.FullName
    dotnet restore $solution @restore
    dotnet build $solution --no-restore --disable-build-servers -warnaserror -m:1

    # Start from an up-to-date build and take ownership of the published Rename mapping.
    $rename = Join-Path $workspace.FullName 'src/Acme.Bank.Customers.Account.Rename'
    $project = Join-Path $rename 'Acme.Bank.Customers.Account.Rename.csproj'
    $binder = Join-Path $rename 'Rename.Binder.cs'
    $materialize = @('build', $project, '--no-restore', '--disable-build-servers', '-warnaserror', '-m:1', '-t:MuMaterializeBinder')
    dotnet @materialize -p:MuBinder=Rename

    $original = [IO.File]::ReadAllText($binder)
    if (!$original.Contains('meta.Add(4, "DisplayName");') -or !$original.Contains('meta.Add(5, "Target");')) {
        throw 'Unexpected field numbers in the materialized Rename binder.'
    }

    # Address sorts before DisplayName. Give it a new tag without shifting DisplayName or Target.
    $updated = $original.Replace('return model;', 'meta.Add(6, nameof(Address));' + [Environment]::NewLine + '        return model;')
    [IO.File]::WriteAllText($binder, $updated)
    @"
#nullable enable
namespace Acme.Bank.Customers.Account.Rename;

public sealed partial record Rename
{
    public string? Address { get; init; }
}
"@ | Set-Content -LiteralPath "$rename/Rename.Address.cs" -Encoding utf8

    # Discover a policy while its fact is still awaiting source generation.
    @"
namespace Acme.Bank.Customers.Account.Rename;

using System;
using System.Threading;
using System.Threading.Tasks;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;

public sealed class RecordRename : IPolicy<Renamed, Guid>
{
    public int Calls { get; private set; }

    public Event<Renamed, Guid>? Last { get; private set; }

    public Task Apply(Event<Renamed, Guid> @event, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Calls++;
        Last = @event;

        return Task.CompletedTask;
    }
}
"@ | Set-Content -LiteralPath "$rename/RecordRename.cs" -Encoding utf8

    dotnet build $solution --no-restore --disable-build-servers -warnaserror -m:1

    # Repeating the command with a fully qualified name must preserve the developer's edits.
    & {
        $PSNativeCommandUseErrorActionPreference = $false
        $output = dotnet @materialize -p:MuBinder=Acme.Bank.Customers.Account.Rename.Rename 2>&1
        if ($LASTEXITCODE -eq 0 -or !($output -match 'Refusing to overwrite') -or [IO.File]::ReadAllText($binder) -cne $updated) {
            throw "Expected Muify to protect the edited binder. $output"
        }

        # A custom filename must not let an old compiler output reintroduce a duplicate binder.
        Rename-Item -LiteralPath $binder -NewName 'Rename.Serialization.cs'
        $output = dotnet @materialize -p:MuBinder=Acme.Bank.Customers.Account.Rename.Rename 2>&1
        if ($LASTEXITCODE -eq 0 -or !($output -match 'Muify did not generate a binder') -or (Test-Path -LiteralPath $binder)) {
            throw "Expected Muify to recognize the renamed partial binder. $output"
        }
    }

    dotnet restore $verify @restore
    dotnet run --project $verify --no-restore --disable-build-servers -p:BuildInParallel=false
}
finally {
    $temp = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())
    if ($workspace.Parent.FullName -eq $temp -and $workspace.Name -like 'Mu-Scaffold-*') {
        Remove-Item -LiteralPath $workspace.FullName -Recurse -Force -ErrorAction Continue
    }
}