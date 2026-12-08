@echo off
setlocal
cd /d "%~dp0"

if not exist ".venv\Scripts\python.exe" (
  echo [Farm3D] Creating Python environment...
  py -3.14 -m venv .venv 2>nul || py -3 -m venv .venv 2>nul || python -m venv .venv
  if errorlevel 1 goto :error
  ".venv\Scripts\python.exe" -m pip install --disable-pip-version-check -r requirements.txt
  if errorlevel 1 goto :error
)

echo [Farm3D] Online Market Hub: http://127.0.0.1:8765
".venv\Scripts\python.exe" -m uvicorn api:app --host 127.0.0.1 --port 8765
goto :eof

:error
echo [Farm3D] Failed to prepare the Python environment.
pause
exit /b 1
