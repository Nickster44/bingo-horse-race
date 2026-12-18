param([string]$Player = "$PSScriptRoot/artifacts/player/Race.exe")
$ErrorActionPreference = 'Stop'
$out = "$PSScriptRoot/artifacts"
New-Item -ItemType Directory -Force $out | Out-Null
if (Get-Process Race -ErrorAction SilentlyContinue) { throw "Close the running Race player before measuring." }
$gpu = Get-Command nvidia-smi -ErrorAction SilentlyContinue
function Get-DeviceSample {
    if ($gpu) {
        $row = & $gpu.Source --id=0 --query-gpu=utilization.gpu,memory.used --format=csv,noheader,nounits
        if ($LASTEXITCODE -eq 0) { return $row }
    }
    return ','
}
$results = foreach ($mode in '1080','720') {
    $log = "$out/bench-$mode.log"
    $extra = if ($mode -eq '720') { '-raceLow' } else { '' }
    $baseline = Get-DeviceSample
    $playerProcess = Start-Process $Player -ArgumentList "-raceBenchmark $extra -screen-fullscreen 0 -logFile `"$log`"" -WindowStyle Hidden -PassThru
    $stats = "$out/device-$mode.csv"
    "seconds,workingSetMiB,gpuPercent,deviceMemoryMiB","0,0,$baseline" | Set-Content $stats
    $timer = [Diagnostics.Stopwatch]::StartNew()
    while (!$playerProcess.WaitForExit(1000)) {
        if ($timer.Elapsed.TotalSeconds -gt 90) { throw "Benchmark timeout. Check $log" }
        $playerProcess.Refresh()
        $memory = [math]::Round($playerProcess.WorkingSet64 / 1MB)
        "$([int]$timer.Elapsed.TotalSeconds),$memory,$(Get-DeviceSample)" | Add-Content $stats
    }
    if ($playerProcess.ExitCode -ne 0) { throw "Player failed. Check $log" }
    $line = Select-String -Path $log -Pattern '^BENCH '
    if (!$line -or $line.Line -notmatch "x$mode ") { throw "Missing result. Check $log" }
    $line.Line
}
$results | Set-Content "$out/benchmark.txt"
$results
