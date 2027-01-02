@echo off
rem Compila con el compilador de C# incluido en Windows. No hace falta instalar nada.
setlocal
cd /d "%~dp0"
if not exist build mkdir build
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize /warnaserror /platform:x64 /target:winexe /out:build\VibRaider.exe /win32icon:logo\icono.ico /win32manifest:src\app.manifest /resource:logo\icono.ico,icono /r:System.Windows.Forms.dll /r:System.Drawing.dll src\*.cs
if errorlevel 1 exit /b 1
echo Listo: build\VibRaider.exe
