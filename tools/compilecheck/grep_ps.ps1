$root = 'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts'
$patterns = @('RegisterExternalCargo', 'SellPoint', 'SellPointMultiplier')
foreach ($pat in $patterns) {
    Write-Output ("=== " + $pat + " ===")
    Get-ChildItem $root -Recurse -Filter *.cs | ForEach-Object {
        $text = [IO.File]::ReadAllText($_.FullName, [Text.Encoding]::UTF8)
        if ($text -match [regex]::Escape($pat)) {
            Write-Output ("  " + $_.FullName.Substring($root.Length + 1))
        }
    }
}
