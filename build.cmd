@echo off
rem Builds bin\TiaDark.exe and bin\TiaDark_Setup.exe with the C# compiler of .NET Framework 4.x (part of Windows).
cd /d "%~dp0"
set C=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist bin mkdir bin
set S=
for %%f in (TiaDark Recolorer IconSet IconTools IconMore IconBox Swap Signatures SigScale SigMore Photos PhotoData Tiles ModeButton Curtain Memo Pacer Progress) do call set S=%%S%% src\%%f.cs
"%C%" /nologo /nowarn:0108 /unsafe /target:winexe /platform:x64 /optimize+ /win32icon:setup\TiaDark.ico /out:bin\TiaDark.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll %S% || exit /b 1
"%C%" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:setup\TiaDark.ico /win32manifest:setup\setup.manifest /resource:bin\TiaDark.exe,TiaDark.exe /out:bin\TiaDark_Setup.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll setup\Setup.cs
