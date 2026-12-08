$log = 'C:\Users\yaros\Documents\farm3dcool-main\Logs\Editor.log'
if (-not (Test-Path $log)) { Write-Output 'NO_LOG'; exit }
$lines = Get-Content $log -Encoding UTF8
Write-Output ('lines=' + $lines.Count)
Write-Output '--- compile / error lines (last 60) ---'
$lines | Where-Object { $_ -match 'error CS|warning CS|Compilation|Compile|Assembly-CSharp' } |
    Select-Object -Last 60 | ForEach-Object { Write-Output $_ }
Write-Output '--- tail 25 ---'
$lines | Select-Object -Last 25 | ForEach-Object { Write-Output $_ }
