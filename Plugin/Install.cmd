@echo off
rem Builds GeodesicGrid, KethaneParticles and Kethane, in that order, and
rem installs them with the parts and configs into GameData\Kethane.
rem
rem   Install.cmd [Debug or Release] [KSP folder]
rem
rem Double-click it for a Release build. Without a KSP folder it uses the
rem KSPDIR environment variable, or else KSPDIR.props.user of each repository.
setlocal

set "CONFIG=%~1"
if not defined CONFIG set "CONFIG=Release"
if /i not "%CONFIG%"=="Debug" if /i not "%CONFIG%"=="Release" echo Unknown configuration "%CONFIG%": use Debug or Release.& pause & exit /b 1

if not "%~2"=="" set "KSPDIR=%~2"
if defined KSPDIR if "%KSPDIR:~-1%"=="\" set "KSPDIR=%KSPDIR:~0,-1%"
set "KSPARG="
if defined KSPDIR set KSPARG="-p:KSPDIR=%KSPDIR%"

set "GEODESICGRID=%~dp0..\..\GeodesicGrid\GeodesicGrid.csproj"
if not exist "%GEODESICGRID%" echo GeodesicGrid not found: clone it next to the Kethane repository.& pause & exit /b 1

rem KSP keeps the DLLs open while it runs
"%SystemRoot%\System32\tasklist.exe" /fi "imagename eq KSP_x64.exe" 2>nul | "%SystemRoot%\System32\find.exe" /i "KSP_x64.exe" >nul && echo KSP is running: close it first.&& pause && exit /b 1

echo === GeodesicGrid (%CONFIG%) ===
dotnet build "%GEODESICGRID%" -c %CONFIG% -t:Install -nologo -v:m %KSPARG% || (pause & exit /b 1)

echo.
echo === KethaneParticles and Kethane (%CONFIG%) ===
dotnet build "%~dp0Kethane\Kethane.csproj" -c %CONFIG% -t:Install -nologo -v:m %KSPARG% || (pause & exit /b 1)

echo.
echo Done.
rem leaves the window open for a moment after a double-click
"%SystemRoot%\System32\timeout.exe" /t 10 2>nul
exit /b 0
