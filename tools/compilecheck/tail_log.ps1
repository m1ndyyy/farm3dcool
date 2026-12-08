$log = 'C:\Users\yaros\Documents\farm3dcool-main\stage6_build_log.txt'
if (-not (Test-Path $log)) { Write-Output 'NO_LOG'; exit 0 }

$lines = Get-Content $log -Encoding UTF8
Write-Output ("LINES=" + $lines.Count)
Write-Output '=== TAIL 25 ==='
$lines | Select-Object -Last 25 | ForEach-Object { Write-Output $_ }

Write-Output ''
Write-Output '=== ERRORS (error CS) ==='
$errors = $lines | Where-Object { $_ -match 'error CS' }
if ($errors) { $errors | ForEach-Object { Write-Output $_ } } else { Write-Output 'none' }

Write-Output ''
Write-Output '=== MARKERS ==='
$lines | Where-Object { $_ -match 'FARM3D_BUILD_OK|FARM3D_SMOKE|Exiting batchmode|Aborting batchmode|LICENSE|License|entitlement' } |
    ForEach-Object { Write-Output $_ }
