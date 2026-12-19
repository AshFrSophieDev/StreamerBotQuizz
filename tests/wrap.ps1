param(
    [string]$ProjectDir,
    [string]$OutDir
)

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$start = [IO.File]::ReadAllText((Join-Path $ProjectDir '..\QuizzStart.cs'))
$start = $start -replace 'private const string FILE_PATH = @"[^"]*";', 'public MockCPH CPH { get; set; } public string FILE_PATH = "";'
[IO.File]::WriteAllText((Join-Path $OutDir 'QuizzStart.g.cs'), "namespace QuizzStartNs {`r`n$start`r`n}")

$stop = [IO.File]::ReadAllText((Join-Path $ProjectDir '..\QuizzStop.cs'))
$stop = $stop -replace 'public class CPHInline\s*\{', 'public class CPHInline { public MockCPH CPH { get; set; }'
[IO.File]::WriteAllText((Join-Path $OutDir 'QuizzStop.g.cs'), "namespace QuizzStopNs {`r`n$stop`r`n}")
