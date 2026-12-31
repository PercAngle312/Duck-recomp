param([switch]$Test,[string]$Rom)
$ErrorActionPreference = "Stop"
$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path -LiteralPath $compiler)) { throw "Install the Windows .NET Framework 4.x compiler." }
$options = @("/nologo", "/platform:x64", "/optimize+", "/codepage:65001", "/reference:System.Web.Extensions.dll")
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot "Cover.jpg")){ $options += "/resource:Cover.jpg,Cover.jpg" }
$files = @("Art.cs", "Glass.cs", "Session.cs", "Launcher.cs", "ControllerGuide.cs")
if ($Rom) { $Rom = (Resolve-Path -LiteralPath $Rom).Path }
Push-Location $PSScriptRoot
try {
    & $compiler @options /target:winexe /win32icon:DuckLauncher.ico /out:DuckLauncher.exe @files
    if ($LASTEXITCODE -ne 0) { throw "Launcher build failed" }
    if ($Test) {
        $temp = Join-Path ([IO.Path]::GetTempPath()) ("DuckLauncher-" + [guid]::NewGuid().ToString("N"))
        New-Item -ItemType Directory -Path $temp | Out-Null
        & $compiler @options /target:exe /main:TestLauncher "/out:$temp\TestLauncher.exe" @files tests\TestLauncher.cs
        if ($LASTEXITCODE -ne 0) { throw "Launcher test build failed" }
        if ($Rom) { & "$temp\TestLauncher.exe" $temp $Rom } else { & "$temp\TestLauncher.exe" $temp }
        if ($LASTEXITCODE -ne 0) { throw "Launcher tests failed" }
        if ($Rom) {
            & $compiler @options /target:exe /main:TestProcess "/out:$temp\TestProcess.exe" @files tests\TestProcess.cs
            if ($LASTEXITCODE -ne 0) { throw "Process test build failed" }
            & $compiler @options /target:exe /main:StubGame "/out:$temp\DuckDodgers.exe" @files tests\TestProcess.cs
            if ($LASTEXITCODE -ne 0) { throw "Test stub build failed" }
            & "$temp\TestProcess.exe" $Rom
            if ($LASTEXITCODE -ne 0) { throw "Process test failed" }
        }
        Write-Host "Test files and preview images are in $temp"
    }
} finally { Pop-Location }
