$p = 'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts\Core\ModelLibrary.cs'
$lines = [IO.File]::ReadAllLines($p, [Text.Encoding]::UTF8)
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'public static') {
        Write-Output ("{0}: {1}" -f ($i + 1), $lines[$i].Trim())
    }
}
