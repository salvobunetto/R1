@echo off
setlocal
set "VSPATH="
for /f "usebackq delims=" %%I in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSPATH=%%I"
if not defined VSPATH (
    echo Installare Visual Studio o Build Tools con gli strumenti C++ x86/x64.
    exit /b 1
)
call "%VSPATH%\VC\Auxiliary\Build\vcvarsall.bat" x86
if errorlevel 1 exit /b 1
cl /nologo /std:c11 /O2 /MT /W4 /D_CRT_SECURE_NO_WARNINGS /Fo:"%~dpn1.obj" /Fe:"%~f1" "%~dp0..\driver\windows\r1_hid.c" /link /MACHINE:X86
exit /b %errorlevel%
