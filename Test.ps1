param([switch]$Network)
$ErrorActionPreference = 'Stop'
$artifacts = Join-Path $PSScriptRoot 'artifacts'
$app = Join-Path $artifacts 'ChandDesktop.exe'
& (Join-Path $PSScriptRoot 'Build.ps1')
& dotnet run --project (Join-Path $PSScriptRoot 'tests/TimelineTests.csproj') --configuration Release
if ($LASTEXITCODE -ne 0) { throw 'Timeline tests failed.' }
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$wpf = Join-Path $framework 'WPF'
$refs = @('/reference:System.dll','/reference:System.Core.dll','/reference:System.Xaml.dll',"/reference:$app",
 "/reference:$wpf\PresentationFramework.dll","/reference:$wpf\PresentationCore.dll","/reference:$wpf\WindowsBase.dll")
$tests = @('SmokeAlerts','SmokeDashboard','SmokeHistory','SmokeInteractions')
if ($Network) { $tests += 'SmokeRates' }
foreach ($test in $tests) {
 $exe = Join-Path $artifacts "$test.exe"
 & $compiler /nologo /codepage:65001 /target:exe "/out:$exe" $refs (Join-Path $PSScriptRoot "tests\$test.cs")
 if ($LASTEXITCODE -ne 0) { throw "$test compilation failed." }
 $data = Join-Path $artifacts ("test-data-" + [Guid]::NewGuid().ToString('N'))
 if ($test -eq 'SmokeAlerts') { & $exe }
 elseif ($test -eq 'SmokeRates') { & $exe --all }
 else { & $exe $data }
 if ($LASTEXITCODE -ne 0) { throw "$test failed." }
}
