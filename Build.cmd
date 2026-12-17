@echo off
setlocal
set "LANG=RU"
if /I "%~1"=="EN" set "LANG=EN"
echo Building %LANG%
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /codepage:65001 /langversion:5 /define:APEIRON_%LANG% /target:winexe /platform:x64 /optimize+ /out:Voice.exe /win32icon:Assets\APEIRON.ico /win32manifest:Source\app.manifest /resource:Assets\APEIRON.ico,APEIRON.ico /resource:Assets\APEIRON_icon.png,APEIRON_icon.png /r:System.dll /r:System.Core.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll Source\*.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /codepage:65001 /out:tests.exe /r:Voice.exe /r:System.Windows.Forms.dll /r:System.Xml.dll Tests\*.cs
if errorlevel 1 exit /b 1
tests.exe
