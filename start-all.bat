@echo off
rem Starts the back end, the workbench and the API documentation preview, each in a window of its own.
rem Close a window (or Ctrl+C in it) to stop that one.
rem
rem Nothing is set here. Each program reads its own git-ignored file:
rem   deploy\api\.env        the back end: client keys, Api__Owners__0, the folders
rem   deploy\workbench\.env  the workbench: Workbench__Api__Address/Key, the AI helper's key
rem The database connection (LINKEDART_PG) comes from your own environment, as before.

cd /d "%~dp0"

start "Back end (5300)" cmd /k dotnet run --project src\LinkedArtNet.Alignment.Api
start "Workbench (5200)" cmd /k dotnet run --project src\LinkedArtNet.Workbench
start "API docs (4321)" /d "%~dp0api-docs" cmd /k npm run dev -- --port 4321

echo.
echo   Back end    http://localhost:5300/healthz
echo   Workbench   http://localhost:5200/
echo   API docs    http://localhost:4321/linked-art-net/
echo.
echo The workbench says "the back end is not answering" until the back end is up (some seconds).
timeout /t 8 >nul
