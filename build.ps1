$ErrorActionPreference = "Stop"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path

& $csc /nologo /target:winexe /optimize+ `
    /win32icon:"$dir\CleanC.ico" `
    /out:"$dir\CleanC.exe" `
    /r:System.Windows.Forms.dll `
    /r:System.Drawing.dll `
    /r:System.Core.dll `
    "$dir\CleanC.cs"

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Built $dir\CleanC.exe"
