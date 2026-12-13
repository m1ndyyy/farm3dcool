$dn = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Data\DotNetSdk\dotnet.exe'
$proj = 'C:\Users\yaros\Documents\farm3dcool-main\tools\compilecheck\Runtime.csproj'
$out = 'C:\Users\yaros\Documents\farm3dcool-main\temp_runtime_build.txt'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$OutputEncoding = [Text.Encoding]::UTF8
$result = & $dn build $proj -v m -nologo /p:WarningLevel=0 2>&1
$code = $LASTEXITCODE
$result | Out-File -FilePath $out -Encoding utf8
"EXITCODE=$code" | Out-File -FilePath $out -Encoding utf8 -Append
Write-Output "EXITCODE=$code"
$errors = $result | Where-Object { $_ -match 'error CS' }
Write-Output ("ERRCOUNT=" + $errors.Count)
$errors | Select-Object -First 15 | ForEach-Object { Write-Output $_ }
