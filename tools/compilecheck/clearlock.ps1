$p = 'C:\Users\yaros\Documents\farm3dcool-main\Temp\UnityLockfile'
if (Test-Path $p) {
    try {
        Remove-Item -LiteralPath $p -Force -ErrorAction Stop
        Write-Output 'REMOVED'
    } catch {
        Write-Output ('FAILED: ' + $_.Exception.Message)
    }
} else {
    Write-Output 'ABSENT'
}
if (Test-Path $p) { Write-Output 'STILL_THERE' } else { Write-Output 'GONE' }
