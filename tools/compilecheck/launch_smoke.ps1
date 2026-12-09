$runner = 'C:\Users\yaros\Documents\farm3dcool-main\tools\compilecheck\run_smoke.ps1'
Start-Process -FilePath 'powershell.exe' -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $runner -WindowStyle Hidden
Write-Output 'SMOKE_LAUNCHED_DETACHED'
