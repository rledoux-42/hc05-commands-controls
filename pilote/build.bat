@echo off
rem Compile hc05-pilote.exe avec le compilateur C# fourni avec Windows (.NET Framework 4).
rem Le logo (logo.ico) est genere par creer-logo.ps1 s'il n'existe pas encore.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Compilateur C# introuvable.
  exit /b 1
)
cd /d "%~dp0"
if not exist logo.ico powershell -NoProfile -ExecutionPolicy Bypass -File creer-logo.ps1
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /out:hc05-pilote.exe ^
  /win32icon:logo.ico /resource:logo.ico,Hc05Pilote.logo.ico ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  hc05-pilote.cs
if errorlevel 1 exit /b 1
echo OK : hc05-pilote.exe
