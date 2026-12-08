$files = @(
  'C:\Users\yaros\Documents\farm3dcool-main\Logs\Editor.log',
  'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts\Vehicles\VehicleManager.cs',
  'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts\Vehicles\TrailerController.cs',
  'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts\Editor\MainSceneBuilder.cs',
  'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts\Core\Game.cs',
  'C:\Users\yaros\Documents\farm3dcool-main\Library\ScriptAssemblies\Assembly-CSharp.dll'
)
foreach ($f in $files) {
    if (Test-Path $f) {
        $i = Get-Item $f
        Write-Output ("{0}  {1}" -f $i.LastWriteTime.ToString('HH:mm:ss'), (Split-Path $f -Leaf))
    } else {
        Write-Output ("MISSING  " + (Split-Path $f -Leaf))
    }
}
Write-Output ('now=' + (Get-Date).ToString('HH:mm:ss'))
