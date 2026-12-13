@echo off
rem Builds TayanTime.exe (the app) and TayanTimeSetup.exe (the installer, which
rem carries TayanTime.exe inside it), using the C# compiler that ships with Windows.

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
cd /d "%~dp0"

rem /codepage:65001 reads source files as UTF-8, so the Korean default message survives.
"%CSC%" /nologo /codepage:65001 /target:winexe /out:TayanTime.exe /win32icon:assets\TayanTime.ico /resource:assets\TayanTime.ico,TayanTime.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll src\*.cs
if errorlevel 1 (
    echo Build FAILED: TayanTime.exe
    exit /b 1
)
echo Built TayanTime.exe

"%CSC%" /nologo /codepage:65001 /target:winexe /out:TayanTimeSetup.exe /win32manifest:setup\setup.manifest /win32icon:assets\TayanTime.ico /resource:TayanTime.exe,TayanTime.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll setup\Setup.cs
if errorlevel 1 (
    echo Build FAILED: TayanTimeSetup.exe
    exit /b 1
)
echo Built TayanTimeSetup.exe
