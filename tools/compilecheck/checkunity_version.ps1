$ErrorActionPreference = 'Stop'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe'
$log = 'C:\Users\yaros\Documents\farm3dcool-main\unity_version_log.txt'

Write-Output "Starting Unity: $unity"
Write-Output "Log: $log"

Start-Process -FilePath $unity -ArgumentList '-batchmode', '-quit', '-version', '-logFile', $log -NoNewWindow -Wait
Write-Output "Exit code: $LASTEXITCODE"
