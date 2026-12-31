@echo off
setlocal
pushd "%~dp0" || exit /b 1
if exist Cover.jpg (set "art=/resource:Cover.jpg,Cover.jpg") else (set "art=")
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ /codepage:65001 %art% /target:winexe /win32icon:DuckLauncher.ico /out:DuckLauncher.exe /reference:System.Web.Extensions.dll Art.cs Glass.cs Session.cs Launcher.cs ControllerGuide.cs
set "result=%errorlevel%"
popd
exit /b %result%
