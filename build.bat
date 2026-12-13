@echo off
rem Builds TayanTime.exe with the C# compiler that ships with Windows.
rem The installer (TayanTimeSetup.exe) is added in milestone 5.

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
cd /d "%~dp0"

rem /codepage:65001 reads source files as UTF-8, so the Korean default message survives.
"%CSC%" /nologo /codepage:65001 /target:winexe /out:TayanTime.exe /win32icon:assets\TayanTime.ico /resource:assets\TayanTime.ico,TayanTime.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll src\*.cs
if errorlevel 1 (
    echo Build FAILED.
    exit /b 1
)
echo Built TayanTime.exe
