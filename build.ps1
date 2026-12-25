param([string]$Dir)
$ErrorActionPreference = 'Stop'
$dir = if ($Dir) { $Dir } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "找不到 .NET Framework 4.x 的 csc.exe: $csc" }
$wpf = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'WPF'

& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
    /out:"$dir\HOW2DJ.exe" `
    /win32icon:"$dir\app.ico" `
    /resource:"$dir\penguin.jpg",penguin.jpg `
    /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Security.dll `
    /r:WindowsBase.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll `
    /lib:"$wpf" `
    "$dir\BuddyCore.cs" "$dir\BuddyAudio.cs" "$dir\BuddyCloud.cs" "$dir\BuddyUi.cs" "$dir\BuddyApp.cs" "$dir\BuddyCloudForm.cs" "$dir\BuddySetForm.cs" "$dir\BuddyRekordbox.cs"

if ($LASTEXITCODE -ne 0) {
    throw "编译失败 (csc exit code $LASTEXITCODE)"
}
if (-not (Test-Path "$dir\HOW2DJ.exe")) {
    throw "编译失败：未生成 HOW2DJ.exe"
}
else {
    Write-Output "编译成功: $dir\HOW2DJ.exe"
}
