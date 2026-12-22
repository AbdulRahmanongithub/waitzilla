@echo off
rem Builds Waitzilla.exe with the C# compiler that ships with Windows (C# 5 syntax only).
set F=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
del /q "%~dp0Waitzilla.old*.exe" "%~dp0DanceApp.old*.exe" >nul 2>nul
rem The app used to be called DanceApp.
if exist "%~dp0DanceApp.exe" ren "%~dp0DanceApp.exe" "DanceApp.old%RANDOM%.exe"
rem A running copy locks the exe, but Windows still lets it be renamed.
if exist "%~dp0Waitzilla.exe" ren "%~dp0Waitzilla.exe" "Waitzilla.old%RANDOM%.exe"
"%F%\csc.exe" /nologo /target:winexe /optimize+ /out:"%~dp0Waitzilla.exe" /win32icon:"%~dp0src\app.ico" /lib:"%F%\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:UIAutomationTypes.dll /r:UIAutomationProvider.dll /resource:"%~dp0src\Theme.xaml",Theme.xaml /resource:"%~dp0src\MainWindow.xaml",MainWindow.xaml "%~dp0src\*.cs"