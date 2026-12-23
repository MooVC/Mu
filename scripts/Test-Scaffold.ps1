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
    dotnet restore $verify @restore
    dotnet run --project $verify --no-restore --disable-build-servers -p:BuildInParallel=false
}
finally {
    $temp = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())
    if ($workspace.Parent.FullName -eq $temp -and $workspace.Name -like 'Mu-Scaffold-*') {
        Remove-Item -LiteralPath $workspace.FullName -Recurse -Force -ErrorAction Continue
    }
}