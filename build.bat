@echo off
REM build.bat — build the solution in Release configuration
REM Usage: run from repository root: .\build.bat

setlocal
cd /d "%~dp0"
echo ==================================================
echo Building AutoSwitchKeyboard.sln (Configuration: Release)
echo ==================================================
echo Restoring NuGet packages...
dotnet restore AutoSwitchKeyboard.sln

echo Building solution (Release)...
dotnet build AutoSwitchKeyboard.sln -c Release --no-restore

if errorlevel 1 (
    echo.
    echo Build failed.
    endlocal
    exit /b 1
)
echo.
echo Build succeeded.
endlocal
exit /b 0
