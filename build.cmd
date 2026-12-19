@echo off
setlocal
cd /d "%~dp0"
if not defined VSCMD_VER (
  for /f "usebackq tokens=*" %%v in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do call "%%v\VC\Auxiliary\Build\vcvars64.bat"
)
if /i not "%VSCMD_ARG_TGT_ARCH%"=="x64" exit /b 1
set "OUT=dist\plugins\RavenswatchHUD"
if not exist "%OUT%" mkdir "%OUT%"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ /target:library /resource:src\Hud.ico,Hud.ico /out:"%OUT%\RavenswatchHUD.dll" src\*.cs || exit /b 1
cl /nologo /std:c++17 /MT /EHsc /O2 /LD /Fo:dist\HUD.obj src\RavenswatchHUD.cpp /link mscoree.lib /IMPLIB:dist\HUD.lib /OUT:"%OUT%\RavenswatchHUD.asi" || exit /b 1
copy /y Ultimate-ASI-Loader-LICENSE.txt "%OUT%\" >nul || exit /b 1
copy /y docs\INSTALL.md "%OUT%\README.md" >nul || exit /b 1
