@echo off
setlocal
set "ROOT=%~dp0"
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "OUTDIR=%ROOT%bin"
set "OUT=%OUTDIR%\ZapretUI.exe"

if not exist "%CSC%" (
    echo [ERROR] C# compiler not found: %CSC%
    exit /b 1
)

if not exist "%OUTDIR%" mkdir "%OUTDIR%"

"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /debug- /warn:3 ^
    /out:"%OUT%" ^
    /win32manifest:"%ROOT%app.manifest" ^
    /win32icon:"%ROOT%app.ico" ^
    /r:System.dll ^
    /r:System.Core.dll ^
    /r:System.Drawing.dll ^
    /r:System.Windows.Forms.dll ^
    /r:System.ServiceProcess.dll ^
    /r:System.IO.Compression.dll ^
    /r:System.IO.Compression.FileSystem.dll ^
    "%ROOT%Program.cs" ^
    "%ROOT%Core\*.cs" ^
    "%ROOT%UI\*.cs" ^
    "%ROOT%UI\Views\*.cs"

if errorlevel 1 (
    echo [ERROR] Build failed.
    exit /b 1
)

echo [OK] Built: %OUT%
for %%A in ("%OUT%") do echo      Size: %%~zA bytes
endlocal
