param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'artifacts'))
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path $compiler)) { throw 'The 64-bit .NET Framework C# compiler is required.' }
$wpf = Join-Path $framework 'WPF'
$src = Join-Path $PSScriptRoot 'src'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$OutputDirectory = (Resolve-Path $OutputDirectory).Path
$icon = Join-Path $src 'Chand.ico'
$app = Join-Path $OutputDirectory 'ChandDesktop.exe'
$setup = Join-Path $OutputDirectory 'ChandDesktop-Setup.exe'
$refs = @('System.dll','System.Core.dll','System.Net.Http.dll','System.Web.Extensions.dll','System.Xaml.dll',
 'System.Windows.Forms.dll','System.Drawing.dll',(Join-Path $wpf 'PresentationFramework.dll'),
 (Join-Path $wpf 'PresentationCore.dll'),(Join-Path $wpf 'WindowsBase.dll'))
$sources = Get-ChildItem -LiteralPath $src -Filter '*.cs' | Where-Object Name -ne 'ChandSetup.cs' | ForEach-Object FullName
& $compiler /nologo /target:winexe /optimize+ "/win32icon:$icon" "/resource:$icon,ChandIcon" "/out:$app" ($refs | ForEach-Object { "/reference:$_" }) $sources
if ($LASTEXITCODE -ne 0) { throw 'Application compilation failed.' }
& $compiler /nologo /target:winexe /optimize+ "/win32icon:$icon" "/out:$setup" "/resource:$app,ChandApp" /reference:System.dll /reference:System.Core.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll (Join-Path $src 'ChandSetup.cs')
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
Write-Output "Built $app and $setup"
