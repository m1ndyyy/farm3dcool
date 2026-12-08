$log = 'C:\Users\yaros\Documents\farm3dcool-main\stage7_build_log.txt'
$lines = Get-Content $log -Encoding UTF8

$errors = $lines | Where-Object { $_ -match 'error CS' }
Write-Output ("ERRORS=" + $errors.Count)
if ($errors) { $errors | Select-Object -First 20 | ForEach-Object { Write-Output $_ } }

$warn = $lines | Where-Object { $_ -match 'warning CS' }
Write-Output ("WARNINGS=" + $warn.Count)

$ok = $lines | Where-Object { $_ -match 'FARM3D_BUILD_OK' }
Write-Output ("BUILD_OK_LINES=" + $ok.Count)
$ok | ForEach-Object { Write-Output $_ }

$lic = $lines | Where-Object { $_ -match 'No valid Unity Editor license|Token not found' }
Write-Output ("LICENSE_FAIL=" + $lic.Count)
