param([switch]$Test, [switch]$Core)
$ErrorActionPreference = "Stop"
Set-Location -LiteralPath $PSScriptRoot
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$flags = @('/nologo','/codepage:65001','/optimize+','/platform:x64',"/lib:$fx\WPF",'/r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll,System.Windows.Forms.dll,System.Drawing.dll')
if ($Test -or $Core) {
    [void][IO.Directory]::CreateDirectory("$PSScriptRoot\build")
    & "$fx\csc.exe" @flags /target:exe /out:build\Tests.exe /main:Tests src\*.cs tests\*.cs
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    if ($Core) { & .\build\Tests.exe --core } else { & .\build\Tests.exe }
    if ($LASTEXITCODE) { throw 'Tests failed' }
} else {
    & "$fx\csc.exe" @flags /target:winexe /win32icon:src\KeyboardMess.ico /out:KeyboardMess.exe src\*.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
}
