@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /platform:x64 /codepage:65001 /target:exe /out:Verify.exe ..\Core.cs Verify.cs
if errorlevel 1 exit /b 1
python compare.py
exit /b %errorlevel%
