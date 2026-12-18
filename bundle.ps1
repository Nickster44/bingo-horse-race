$ErrorActionPreference = 'Stop'
$out = "$PSScriptRoot/artifacts"
$files = "$out/player","$PSScriptRoot/docs/REVIEW.txt","$out/camera.mp4","$out/benchmark.txt"
foreach ($path in $files) {
    if (!(Test-Path -LiteralPath $path)) { throw "Run ./verify.ps1 -Clip and ./benchmark.ps1 first." }
}
$zip = "$out/Bingo-Horse-Race-Windows.zip"
Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    foreach ($item in 'player/Race.exe','player/Race_Data/Managed/Assembly-CSharp.dll','player/UnityPlayer.dll','camera.mp4','REVIEW.txt','benchmark.txt') {
        if (!$archive.GetEntry($item)) { throw "Missing $item" }
    }
} finally { $archive.Dispose() }
Get-FileHash $zip
