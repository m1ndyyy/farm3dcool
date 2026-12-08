$root = 'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts'
$file = Join-Path $root 'Vehicles\VehicleManager.cs'
$lines = [IO.File]::ReadAllLines($file, [Text.Encoding]::UTF8)
Write-Output ("LINES=" + $lines.Count)
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'Combine|Header|Initialize\(|BodyHalf|bodyHalf|SizeFrom|bounds') {
        Write-Output ("{0}: {1}" -f ($i + 1), $lines[$i].Trim())
    }
}
