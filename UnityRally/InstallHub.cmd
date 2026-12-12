@echo off
where winget >nul 2>&1
if errorlevel 1 (
  echo Please download Unity Hub from https://unity.com/download
  start "" "https://unity.com/download"
) else (
  winget install --id Unity.UnityHub --exact --source winget
)
echo Open Unity Hub, sign in, and install the latest Unity 6.3 LTS patch.
pause
