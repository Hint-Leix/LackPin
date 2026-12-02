@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
 echo The 64-bit .NET Framework 4.x compiler was not found.
 popd
 exit /b 1
)
if not exist build mkdir build
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32manifest:src\pin.manifest /win32icon:src\pin.ico /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:build\LackPin.exe src\Desk.cs src\Engine.cs src\Main.cs src\Native.cs src\Overlay.cs
set "result=%errorlevel%"
if "%result%"=="0" echo Built build\LackPin.exe
popd
exit /b %result%
