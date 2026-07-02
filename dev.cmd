@echo off
title SoundMgr Build Tools
color 0A

:menu
cls
echo.
echo  ==========================================
echo     SoundMgr ^| Build Tools
echo  ==========================================
echo.
echo   [1] Clean project
echo   [2] Build  ^(output: dist\^)
echo   [3] Build ^& Run
echo   [4] Exit
echo.
set /p choice= Select option: 

if "%choice%"=="1" goto clean
if "%choice%"=="2" goto build
if "%choice%"=="3" goto buildrun
if "%choice%"=="4" exit
goto menu

:clean
cls
echo.
echo  Cleaning...
echo  ------------------------------------------
dotnet clean SoundMgr.csproj
if exist dist (
    rmdir /s /q dist
    echo  Removed dist\ folder.
)
echo.
echo  Done. Press any key to return to menu.
pause > nul
goto menu

:build
cls
echo.
echo  Building into dist\...
echo  ------------------------------------------
dotnet publish SoundMgr.csproj -c Release -o dist --self-contained false
echo.
echo  Done. Press any key to return to menu.
pause > nul
goto menu

:buildrun
cls
echo.
echo  Building into dist\...
echo  ------------------------------------------
dotnet publish SoundMgr.csproj -c Release -o dist --self-contained false
if errorlevel 1 (
    echo.
    echo  Build FAILED. Fix errors above.
    pause > nul
    goto menu
)
echo.
echo  Launching SoundMgr from dist\...
echo  ------------------------------------------
start "" "dist\SoundMgr.exe"
echo.
echo  App launched. Press any key to return to menu.
pause > nul
goto menu
