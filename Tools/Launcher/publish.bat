@echo off
REM Builds the launcher into a standalone executable at Tools\Launcher\publish\DoW4 Cast Tool Launcher.exe
REM Native AOT: a single native executable, the target machine does not need the .NET runtime installed.
REM Place it next to DoW4CastTool.WebServer.exe and DoW4 Cast Tool.exe in the published folder.
REM Requires Visual Studio with the "Desktop development with C++" workload (native linker).
setlocal
pushd "%~dp0"

REM The native linker setup (vcvarsall.bat) calls vswhere.exe by name.
set "PATH=%PATH%;%ProgramFiles(x86)%\Microsoft Visual Studio\Installer"

if exist publish rmdir /s /q publish
dotnet publish Launcher.csproj -c Release -r win-x64 -p:DebugType=None -o publish
if %ERRORLEVEL% NEQ 0 (
    echo Publish FAILED
    goto :end
)

REM Remove the intermediate build output (the full .NET runtime copied for the native compiler). The executable does not need it.
rmdir /s /q bin\Release obj\Release

echo.
echo Publish OK: Tools\Launcher\publish\DoW4 Cast Tool Launcher.exe

:end
popd
