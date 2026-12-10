@echo off
REM Builds the mod and installs it into the game: {game}\BepInEx\plugins\DoW4CastTool\
REM Usage: publish.bat [game folder, holding DawnOfWar4.exe]
REM Needs Bundle\dow4casttool.bundle: in the Overlay project's editor, Tools ^> Export Mod Bundle. Close the game first.
setlocal
pushd "%~dp0"

set "GAME_DIR=S:\SteamLibrary\steamapps\common\Tischplatte\DawnOfWar4"
if not "%~1"=="" set "GAME_DIR=%~1"
set "INSTALL_DIR=%GAME_DIR%\BepInEx\plugins\DoW4CastTool"

dotnet build DoW4CastTool.Mod.csproj -c Release "-p:GameDir=%GAME_DIR%" -o bin\publish
if %ERRORLEVEL% NEQ 0 goto :failed

REM The files the mod reads: the factions' symbols and the placeholder image.
for %%F in (Content Shared) do (
    robocopy "..\%%F" "%INSTALL_DIR%\%%F" Symbol.png NotFound.png /s /njh /njs /ndl /nfl /np
    if errorlevel 8 goto :failed
)

if not exist "%INSTALL_DIR%" mkdir "%INSTALL_DIR%"
copy /y "bin\publish\DoW4CastTool.Mod.dll" "%INSTALL_DIR%\"
if %ERRORLEVEL% NEQ 0 goto :failed
copy /y "Bundle\dow4casttool.bundle" "%INSTALL_DIR%\"
if %ERRORLEVEL% NEQ 0 goto :failed

echo.
echo Publish OK: %INSTALL_DIR%
popd
exit /b 0

:failed
echo.
echo Publish FAILED
popd
exit /b 1
