Get-Process | Sort-Object -Property Name | Select-Object Id, Name, @{N='Path';E={$_.Path}} | Format-Table -AutoSize | Out-String -Width 200
