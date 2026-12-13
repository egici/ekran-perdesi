
@echo off
rem Ekran Perdesi - single-file, self-contained release build
rem Output: publish\release\EkranPerdesi.exe
rem Uses DOTNET_ROOT\dotnet.exe if DOTNET_ROOT is set, otherwise "dotnet" from PATH.
setlocal
set DOTNET_CLI_TELEMETRY_OPTOUT=1
set DOTNET_NOLOGO=1
set "DOTNET=dotnet"
if defined DOTNET_ROOT if exist "%DOTNET_ROOT%\dotnet.exe" set "DOTNET=%DOTNET_ROOT%\dotnet.exe"
"%DOTNET%" publish "%~dp0EkranPerdesi.csproj" -c Release -o "%~dp0publish\release" -nologo
set RESULT=%ERRORLEVEL%
rem Do not leave MSBuild / VBCSCompiler build servers running in the background.
"%DOTNET%" build-server shutdown >nul 2>&1
exit /b %RESULT%
