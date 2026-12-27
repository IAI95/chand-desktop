param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'artifacts'))
$ErrorActionPreference = 'Stop'
if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install .NET SDK 8 or later to build the project.' }
$src = Join-Path $PSScriptRoot 'src'
& dotnet build (Join-Path $src 'ChandDesktop-Setup/ChandDesktop-Setup.csproj') --configuration Release
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
foreach ($name in 'ChandDesktop', 'ChandDesktop-Setup') {
    $exe = Join-Path $src "$name/bin/Release/net48/$name.exe"
    Copy-Item -LiteralPath $exe -Destination $OutputDirectory -Force
}
Write-Output "Built Chand Desktop and its installer in $OutputDirectory"
