@echo off
rem Compila o HeroDock com o compilador C# que ja vem no Windows (.NET Framework 4.x).
rem Nao precisa instalar Visual Studio nem SDK.
setlocal
cd /d "%~dp0"

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Nao encontrei o compilador do .NET Framework 4 em %WINDIR%\Microsoft.NET.
  pause
  exit /b 1
)

set WPF=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF
if not exist "%WPF%\PresentationFramework.dll" set WPF=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\WPF

tasklist /fi "imagename eq HeroDock.exe" 2>nul | find /i "HeroDock.exe" >nul
if not errorlevel 1 (
  echo O HeroDock esta aberto. Fechando para poder atualizar...
  if exist HeroDock.exe HeroDock.exe --sair
  timeout /t 2 /nobreak >nul
)

"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /utf8output /codepage:65001 ^
  /out:HeroDock.exe ^
  /r:"%WPF%\PresentationFramework.dll" ^
  /r:"%WPF%\PresentationCore.dll" ^
  /r:"%WPF%\WindowsBase.dll" ^
  /r:System.Xaml.dll ^
  /r:System.Windows.Forms.dll ^
  /r:System.Drawing.dll ^
  /r:Microsoft.CSharp.dll ^
  /r:System.Core.dll ^
  /r:System.Data.dll ^
  src\*.cs
if errorlevel 1 (
  echo.
  echo Falhou a compilacao.
  if /i not "%1"=="/silencioso" pause
  exit /b 1
)
echo HeroDock.exe pronto.
if /i not "%1"=="/silencioso" pause
