@echo off
rem Starts the back end, the workbench and the API documentation preview, each in a window of its own.
rem Close a window (or Ctrl+C in it) to stop that one.
rem
rem Nothing is set here. Each program reads its own git-ignored file:
rem   deploy\api\.env        the back end: LINKEDART_PG, client keys, Api__Owners__0, the folders, the AI helper's key
rem   deploy\workbench\.env  the workbench: Workbench__Api__Address/Key and nothing else (it has no database)
rem A variable already set in your environment is used instead of the file's.

cd /d "%~dp0"

rem Built here first, one after the other: started together, the two would both compile the client library they share, and one fails.
echo Building the back end and the workbench...
dotnet build src\LinkedArtNet.Alignment.Api -v q -nologo || goto :failed
dotnet build src\LinkedArtNet.Workbench -v q -nologo || goto :failed

start "Back end (5300)" cmd /k dotnet run --no-build --project src\LinkedArtNet.Alignment.Api
start "Workbench (5200)" cmd /k dotnet run --no-build --project src\LinkedArtNet.Workbench
start "API docs (4321)" /d "%~dp0api-docs" cmd /k npm run dev -- --port 4321

echo.
echo   Back end    http://localhost:5300/healthz
echo   Workbench   http://localhost:5200/
echo   API docs    http://localhost:4321/linked-art-net/
echo.
echo The workbench says "the back end is not answering" until the back end is up (some seconds).
timeout /t 8 >nul
exit /b 0

:failed
echo.
echo The build failed (is one of them already running?). Nothing was started.
pause
exit /b 1
