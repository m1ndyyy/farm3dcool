$log = 'C:\Users\yaros\Documents\farm3dcool-main\stage6_smoke_log.txt'
$lines = Get-Content $log -Encoding UTF8

Write-Output '=== ERRORS ==='
$errors = $lines | Where-Object { $_ -match 'error CS' }
if ($errors) { $errors | ForEach-Object { Write-Output $_ } } else { Write-Output 'none' }

Write-Output ''
Write-Output '=== SMOKE RESULT LINES ==='
$lines | Where-Object { $_ -match 'FARM3D_SMOKE|FARM3D_CONTACT|FARM3D_PUSH|FARM3D_SHOVE|FARM3D_PREVIEW' } |
    ForEach-Object { Write-Output $_ }

Write-Output ''
Write-Output '=== EXCEPTIONS ==='
$ex = $lines | Where-Object { $_ -match 'Exception|NullReference' }
if ($ex) { $ex | Select-Object -First 20 | ForEach-Object { Write-Output $_ } } else { Write-Output 'none' }
