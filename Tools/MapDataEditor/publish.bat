@echo off
REM Builds the editor into a standalone application at Tools\MapDataEditor\publish\DoW4CastTool.MapDataEditor.exe
REM Native AOT: a native executable, the target machine does not need the .NET runtime installed.
REM The native graphics libraries (SkiaSharp, HarfBuzz, ANGLE) are published next to it; copy the whole folder.
REM Requires Visual Studio with the "Desktop development with C++" workload (native linker).
setlocal
pushd "%~dp0"

REM The native linker setup (vcvarsall.bat) calls vswhere.exe by name.
set "PATH=%PATH%;%ProgramFiles(x86)%\Microsoft Visual Studio\Installer"

if exist publish rmdir /s /q publish
dotnet publish MapDataEditor.csproj -c Release -r win-x64 -p:DebugType=None -o publish
if %ERRORLEVEL% NEQ 0 (
    echo Publish FAILED
    goto :end
)

REM Remove the intermediate build output (the full .NET runtime copied for the native compiler). The executable does not need it.
rmdir /s /q bin\Release obj\Release

echo.
echo Publish OK: Tools\MapDataEditor\publish\DoW4CastTool.MapDataEditor.exe

:end
popd
