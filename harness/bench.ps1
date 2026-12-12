#Requires -Version 5.1
<#
.SYNOPSIS
  Agent benchmark harness: compares Clean Architecture vs Vertical Slice
  by sending identical task prompts to headless Claude Code (claude -p),
  one fresh session per run, resetting each architecture to baseline first.

.EXAMPLE
  .\harness\bench.ps1 -TasksFile harness\tasks.example.txt -Runs 3 -Model opus
  # Recommended: pass --dangerously-skip-permissions via -ExtraArgs (it is the default)
  # so headless runs are not blocked by permission prompts.

.NOTES
  - Baseline = current HEAD of each architecture's folders. Commit your baseline first;
    uncommitted changes under those folders are discarded by the reset.
  - Each run appends one CSV row immediately, so partial results survive a Ctrl+C.
#>
param(
  [Parameter(Mandatory = $true)][string]$TasksFile,      # one task prompt per line; '#' lines and blanks ignored
  [int]$Runs = 3,                                        # runs per (architecture x task)
  [string]$Model = "",                                   # e.g. "opus"; empty = CLI default model
  [string]$ExtraArgs = "--dangerously-skip-permissions", # extra claude CLI args
  [string]$OutDir = "harness/results",
  [switch]$DryRun                                        # print the plan without running claude
)

$ErrorActionPreference = "Stop"

# Decode native (claude) stdout as UTF-8. PS 5.1 defaults to the OEM codepage (GBK on
# this machine); non-ASCII output then gets mis-decoded and corrupts the result JSON.
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)

# arch name -> working directory for the agent, and the git paths reset/scored for that arch
$archMap = [ordered]@{
  "CleanArch"     = @{
    Dir   = "src/CleanArch.Api"
    Reset = @("src/CleanArch.Domain", "src/CleanArch.Application", "src/CleanArch.Infrastructure", "src/CleanArch.Api", "tests/CleanArch.Tests")
  }
  "VerticalSlice" = @{
    Dir   = "src/VerticalSlice.Api"
    Reset = @("src/VerticalSlice.Api", "tests/VerticalSlice.Tests")
  }
}

if (-not (Get-Command claude -ErrorAction SilentlyContinue)) { throw "claude CLI not found in PATH" }
if (-not (Test-Path $TasksFile)) { throw "Tasks file not found: $TasksFile" }
git rev-parse --show-toplevel *> $null
if ($LASTEXITCODE -ne 0) { throw "Not inside a git repository" }

$tasks = @((Get-Content $TasksFile) | Where-Object { $_.Trim() -and -not $_.Trim().StartsWith("#") })
if ($tasks.Count -eq 0) { throw "No tasks found in $TasksFile" }

if (git status --porcelain) {
  Write-Warning "Working tree is dirty. Reset only covers each arch's src/tests folders - commit your baseline first."
}

# resolve once, absolutely: the script Push-Location's into project dirs later
$OutDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$stamp   = Get-Date -Format "yyyyMMdd-HHmmss"
$csvPath = Join-Path $OutDir "bench-$stamp.csv"

function Reset-Arch([string[]] $paths) {
  # checkout fails harmlessly for paths git doesn't track yet; clean handles those.
  $prev = $ErrorActionPreference
  $ErrorActionPreference = "Continue"
  git checkout -- @paths 2>$null
  $ErrorActionPreference = $prev
  git clean -fdq @paths | Out-Null
}

function Get-ChangedFileCount([string[]] $paths) {
  return @((git status --porcelain @paths) | Where-Object { $_ }).Count
}

$rows  = [System.Collections.Generic.List[object]]::new()
$total = $tasks.Count * $Runs * $archMap.Count
$done  = 0

foreach ($arch in $archMap.Keys) {
  $cfg = $archMap[$arch]
  for ($t = 0; $t -lt $tasks.Count; $t++) {
    $prompt = $tasks[$t].Trim()
    for ($run = 1; $run -le $Runs; $run++) {
      $done++
      Write-Host "[$done/$total] $arch | task $($t + 1) | run $run" -ForegroundColor Cyan

      Reset-Arch $cfg.Reset

      $row = [ordered]@{
        Timestamp   = (Get-Date -Format "yyyy-MM-dd HH:mm:ss")
        Arch        = $arch
        Task        = ($t + 1)
        Run         = $run
        Ok          = $false
        CostUsd     = $null
        NumTurns    = $null
        DurationSec = $null
        InputTokens = $null
        OutputTokens = $null
        FilesChanged = $null
      }

      if ($DryRun) {
        Write-Host "  DRY: cd $($cfg.Dir); claude -p `"<prompt $($t + 1)>`" --output-format json$(if ($Model) { " --model $Model" })$(if ($ExtraArgs) { " $ExtraArgs" })"
        $row.Ok = $true
        $rows.Add([pscustomobject] $row)
        continue
      }

      Push-Location $cfg.Dir
      try {
        $claudeArgs = @("-p", $prompt, "--output-format", "json")
        if ($Model)     { $claudeArgs += @("--model", $Model) }
        if ($ExtraArgs) { $claudeArgs += (($ExtraArgs -split "\s+") | Where-Object { $_ }) }
        # EAP=Continue: PS 5.1 turns native stderr into a terminating error otherwise.
        # Stdout only, joined raw: Out-String wraps at console width and breaks long JSON lines.
        $prevEap = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        $raw = ((& claude @claudeArgs) -join "`n").Trim()
        $ErrorActionPreference = $prevEap
        $raw | Set-Content -Path (Join-Path $OutDir ("raw-{0}-t{1}-r{2}.log" -f $arch, ($t + 1), $run)) -Encoding UTF8
        if ($LASTEXITCODE -ne 0) {
          Write-Warning "  claude exited with code $LASTEXITCODE"
        }
      }
      finally { Pop-Location }

      try {
        if (-not $raw.StartsWith("{")) {
          # stderr text may have leaked into the stream; keep the last JSON-looking line
          $jsonLine = ($raw -split "`r?`n") | Where-Object { $_.Trim().StartsWith("{") } | Select-Object -Last 1
          if ($jsonLine) { $raw = $jsonLine.Trim() }
        }
        $r = $raw | ConvertFrom-Json
        $row.CostUsd      = [math]::Round($r.total_cost_usd, 4)
        $row.NumTurns     = $r.num_turns
        $row.DurationSec  = [math]::Round($r.duration_ms / 1000.0, 1)
        $row.InputTokens  = $r.usage.input_tokens + $r.usage.cache_read_input_tokens + $r.usage.cache_creation_input_tokens
        $row.OutputTokens = $r.usage.output_tokens
        $row.Ok           = $true
      }
      catch {
        Write-Warning "  Failed to parse claude output for this run; recorded as failed."
        Write-Warning ($raw.Substring(0, [math]::Min(300, $raw.Length)))
      }

      $row.FilesChanged = Get-ChangedFileCount $cfg.Reset

      $rows.Add([pscustomobject] $row)
      # append only the new row - re-exporting $rows would duplicate every earlier row.
      # [pscustomobject] cast is required: PS 5.1 exports an OrderedDictionary's properties otherwise.
      $rowObj = [pscustomobject] $row
      if (Test-Path $csvPath) {
        $rowObj | Export-Csv -Path $csvPath -Append -NoTypeInformation -Encoding UTF8
      } else {
        $rowObj | Export-Csv -Path $csvPath -NoTypeInformation -Encoding UTF8
      }
    }
  }

  # leave the arch tree clean for the next one
  Reset-Arch $cfg.Reset
}

if ($DryRun) {
  Write-Host "`nDry run complete. Re-run without -DryRun to execute the benchmark."
  return
}

$ok = @($rows | Where-Object Ok)
Write-Host "`n=== Per-architecture averages ===" -ForegroundColor Green
$summary = $ok | Group-Object Arch | ForEach-Object {
  [pscustomobject]@{
    Architecture    = $_.Name
    SuccessfulRuns  = $_.Count
    AvgCostUsd      = [math]::Round(($_.Group | Measure-Object CostUsd -Average).Average, 4)
    AvgDurationSec  = [math]::Round(($_.Group | Measure-Object DurationSec -Average).Average, 1)
    AvgOutputTokens = [math]::Round(($_.Group | Measure-Object OutputTokens -Average).Average, 0)
    AvgTurns        = [math]::Round(($_.Group | Measure-Object NumTurns -Average).Average, 1)
  }
}
$summary | Format-Table -AutoSize

if ($summary.Count -eq 2) {
  $ca = $summary | Where-Object Architecture -eq "CleanArch"
  $vs = $summary | Where-Object Architecture -eq "VerticalSlice"
  Write-Host ("=== Vertical Slice vs Clean Architecture ===") -ForegroundColor Green
  foreach ($m in @(
    @{ Label = "Cost  "; Get = { param($s) $s.AvgCostUsd } },
    @{ Label = "Time  "; Get = { param($s) $s.AvgDurationSec } },
    @{ Label = "Tokens"; Get = { param($s) $s.AvgOutputTokens } }
  )) {
    $a = & $m.Get $ca
    $b = & $m.Get $vs
    if ($a -and $b -and $a -ne 0) {
      Write-Host ("  {0} CA={1,-10} VS={2,-10} delta={3:P1}" -f $m.Label, $a, $b, (($b - $a) / [math]::Abs($a)))
    }
  }
}

Write-Host "`nResults CSV: $csvPath"
