@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "%CSC%" (
  echo csc.exe nao encontrado. Instale o .NET Framework 4.x.
  exit /b 1
)

"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 ^
  /out:PunkimExternal.exe ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /resource:assets\OrigPunkim.exe,OrigPunkim.exe ^
  /resource:assets\LightYagami.jpg,PanelPhoto.jpg ^
  src\*.cs

if errorlevel 1 (
  echo.
  echo BUILD FALHOU.
  exit /b 1
)

echo.
echo BUILD OK: PunkimExternal.exe
