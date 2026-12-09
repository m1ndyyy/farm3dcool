$log = 'C:\Users\yaros\Documents\farm3dcool-main\stage6_build_log.txt'
$lines = Get-Content $log -Encoding UTF8

Write-Output '=== WARNINGS (first 30) ==='
$warn = $lines | Where-Object { $_ -match 'warning' }
$warn | Select-Object -First 30 | ForEach-Object { Write-Output $_ }
Write-Output ("TOTAL_WARNINGS=" + $warn.Count)

Write-Output ''
Write-Output '=== STAGE 6 MARKERS ==='
$lines | Where-Object { $_ -match 'Land For Sale|Finance|Loan|Land|Stage 6|STAGE 6|BOM|Bootstrap' } |
    Select-Object -First 40 | ForEach-Object { Write-Output $_ }
