param(
  [switch]$SelfContained
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

if ($SelfContained) {
  dotnet publish .\MiraclesPcApp.csproj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    /p:PublishSingleFile=true `
    /p:IncludeNativeLibrariesForSelfExtract=true `
    /p:DebugType=None `
    /p:DebugSymbols=false `
    -o .\publish\win-x64-standalone

  if ($LASTEXITCODE -ne 0) {
    throw "Standalone publish failed with exit code $LASTEXITCODE."
  }

  Write-Host 'Standalone Windows app output: publish\win-x64-standalone\MIRACLES.exe'
  return
}

dotnet publish .\MiraclesPcApp.csproj `
  -c Release `
  --self-contained false `
  -o .\publish\windows

if ($LASTEXITCODE -ne 0) {
  throw "Windows publish failed with exit code $LASTEXITCODE."
}

Write-Host 'Windows app output: publish\windows\MIRACLES.exe'
