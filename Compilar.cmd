@echo off
rem Construye Nitido.exe con el compilador que ya trae Windows. / Builds Nitido.exe with the compiler included in Windows.
rem Compilar.cmd /s = sin pausa ni cerrar programas (para GitHub Actions)
setlocal enabledelayedexpansion
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
if not exist "%FW%\csc.exe" set FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319
if not exist "%FW%\csc.exe" ( echo No se encontro .NET Framework 4. / .NET Framework 4 not found. & if not "%1"=="/s" pause & exit /b 1 )
if not "%1"=="/s" taskkill /im Nitido.exe /f >nul 2>&1
set IDI=
for %%f in (idiomas\*.txt) do set IDI=!IDI! /resource:%%f,idioma.%%~nxf
set OUT=Nitido.exe
set EXTRA=
if "%2"=="pruebas" ( set OUT=NitidoPruebas.exe& set EXTRA=/define:TEST pruebas\Pruebas.cs )
"%FW%\csc.exe" /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 /out:"!OUT!" /win32icon:src\nitido.ico /win32manifest:src\app.manifest /resource:src\Theme.xaml,Theme.xaml !IDI! /lib:"%FW%","%FW%\WPF" /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll /r:System.Web.Extensions.dll /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll src\*.cs !EXTRA!
if errorlevel 1 ( echo. & echo La compilacion fallo. / Build failed. & if not "%1"=="/s" pause & exit /b 1 )
echo Listo / Done: !OUT!
if not "%1"=="/s" pause
exit /b 0
