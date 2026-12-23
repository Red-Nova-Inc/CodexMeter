$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$csc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) {$csc=Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
$null=New-Item -ItemType Directory -Force -Path assets,.build
& $csc /nologo /optimize+ /codepage:65001 /target:exe /out:.build\Assets.exe /r:System.Drawing.dll BrandArt.cs BuildAssets.cs
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
& .\.build\Assets.exe (Join-Path $PWD assets)
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
$files=@(Get-ChildItem -File -Filter '*.cs' | Where-Object Name -ne 'BuildAssets.cs' | ForEach-Object Name)
& $csc /nologo /optimize+ /codepage:65001 /main:Meter.Program /target:winexe /win32manifest:app.manifest /win32icon:assets\CodexMeter.ico /resource:assets\CodexMeter.ico,CodexMeter.ico /resource:artwork\Tibo-portrait.png,Tibo-portrait.png /out:CodexMeter.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll $files
exit $LASTEXITCODE