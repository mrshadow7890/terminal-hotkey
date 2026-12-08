@echo off
rem Builds dist\TerminalHotkey.exe with the C# compiler that ships with
rem .NET Framework 4.x. No SDK, no NuGet, no admin rights.

setlocal
set "ROOT=%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [error] csc.exe not found. Install .NET Framework 4.x first.
    exit /b 1
)

if not exist "%ROOT%dist" mkdir "%ROOT%dist"

"%CSC%" /nologo /target:winexe /optimize+ ^
    /out:"%ROOT%dist\TerminalHotkey.exe" ^
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
    "%ROOT%src\TerminalHotkey.cs"

if errorlevel 1 (
    echo [error] build failed
    exit /b 1
)

echo built: %ROOT%dist\TerminalHotkey.exe
exit /b 0

