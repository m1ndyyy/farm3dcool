$dn = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Data\DotNetSdk\dotnet.exe'
$proj = 'C:\Users\yaros\Documents\farm3dcool-main\tools\compilecheck\Editor.csproj'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
& $dn build $proj -v m -nologo /p:WarningLevel=0 2>&1 | ForEach-Object { Write-Output $_ }
Write-Output ('EXITCODE=' + $LASTEXITCODE)
