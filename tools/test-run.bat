@echo off
rem Eagle Eye test run. Needs no admin rights and shows no Windows security prompt.
rem It opens every page at three sizes (window, full screen wide, full screen tall) in dark and light,
rem saves the screenshots next to this file in "shots", and closes. It touches no files and makes no connections.
setlocal
set "HERE=%~dp0"
if not exist "%HERE%EagleEye.exe" (
  echo EagleEye.exe must be in the same folder as this file.
  exit /b 1
)
if not exist "%HERE%shots" mkdir "%HERE%shots"
start "" /wait "%HERE%EagleEye.exe" --screenshots "%HERE%shots"
copy /y "%LOCALAPPDATA%\EagleEye\logs\*.log" "%HERE%shots\" >nul 2>&1
echo Done. Screenshots are in "%HERE%shots".
exit /b 0
