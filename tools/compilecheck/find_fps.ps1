$root = 'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts'
$patterns = @('Fps', 'FPS', 'fps', 'Stats', 'stats', 'Hay Bale', 'HayBale')
foreach ($pat in $patterns) {
    Write-Output ("=== " + $pat + " ===")
    Get-ChildItem $root -Recurse -Filter *.cs | ForEach-Object {
        $text = [IO.File]::ReadAllText($_.FullName, [Text.Encoding]::UTF8)
        if ($text -match [regex]::Escape($pat)) {
            $rel = $_.FullName.Substring($root.Length + 1)
            $lines = [IO.File]::ReadAllLines($_.FullName, [Text.Encoding]::UTF8)
            for ($i = 0; $i -lt $lines.Count; $i++) {
                if ($lines[$i] -match [regex]::Escape($pat)) {
                    Write-Output ("  {0}:{1}: {2}" -f $rel, ($i + 1), $lines[$i].Trim())
                }
            }
        }
    }
}
