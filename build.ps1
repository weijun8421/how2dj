param([string]$Dir)
$ErrorActionPreference = 'Stop'
$dir = if ($Dir) { $Dir } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "找不到 .NET Framework 4.x 的 csc.exe: $csc" }

& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
    /out:"$dir\HOW2DJ.exe" `
    /win32icon:"$dir\app.ico" `
    /resource:"$dir\penguin.jpg",penguin.jpg `
    /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll `
    "$dir\BuddyCore.cs" "$dir\BuddyApp.cs"

if (Test-Path "$dir\HOW2DJ.exe") {
    Write-Output "编译成功: $dir\HOW2DJ.exe"
} else {
    throw "编译失败"
}
