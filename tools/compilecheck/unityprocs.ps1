$procs = Get-Process | Where-Object { $_.Name -like 'Unity*' }
foreach ($p in $procs) {
    $start = 'n/a'
    try { $start = $p.StartTime.ToString('HH:mm:ss') } catch { $start = 'denied' }
    $title = ''
    try { $title = $p.MainWindowTitle } catch { $title = '' }
    Write-Output ("{0,-24} PID={1,-6} start={2,-10} title='{3}'" -f $p.Name, $p.Id, $start, $title)
}
Write-Output ('now=' + (Get-Date).ToString('HH:mm:ss'))
