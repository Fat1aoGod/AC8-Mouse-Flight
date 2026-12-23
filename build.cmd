@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "ICON="
if exist AC8MouseFlight.ico set "ICON=/win32icon:AC8MouseFlight.ico"
"%CSC%" /nologo /platform:x64 /codepage:65001 /target:winexe /optimize+ %ICON% /out:AC8MouseFlight.exe Core.cs Driverless.cs Panel.cs
exit /b %errorlevel%
