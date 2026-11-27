@echo off
REM Builds the web server into a standalone executable at WebApp\publish\DoW4CastTool.WebServer.exe
REM Native AOT: a single native executable, the target machine does not need the .NET runtime installed.
REM Requires Visual Studio with the "Desktop development with C++" workload (native linker).
setlocal
pushd "%~dp0"

REM The native linker setup (vcvarsall.bat) calls vswhere.exe by name.
set "PATH=%PATH%;%ProgramFiles(x86)%\Microsoft Visual Studio\Installer"

if exist publish rmdir /s /q publish
dotnet publish WebServer\WebServer.csproj -c Release -r win-x64 -p:DebugType=None -o publish
if %ERRORLEVEL% NEQ 0 (
    echo Publish FAILED
    goto :end
)

REM Remove the intermediate build output (the full .NET runtime copied for the native compiler). The executable does not need it.
rmdir /s /q WebServer\bin\Release WebServer\obj\Release

echo.
echo Publish OK: WebApp\publish\DoW4CastTool.WebServer.exe

:end
popd
