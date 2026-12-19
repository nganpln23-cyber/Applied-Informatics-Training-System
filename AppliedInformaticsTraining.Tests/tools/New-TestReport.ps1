<#
.SYNOPSIS
  Builds the result tables of docs/TEST_REPORT.md from the TRX files of a test run and docs/TEST_CASES.md.

.EXAMPLE
  pwsh AppliedInformaticsTraining.Tests/tools/New-TestReport.ps1 -Results AppliedInformaticsTraining.Tests/TestResults -Out docs/TEST_REPORT.generated.md
#>
param(
    [string]$Results = (Join-Path $PSScriptRoot '..\TestResults'),
    [string]$Cases = (Join-Path $PSScriptRoot '..\..\docs\TEST_CASES.md'),
    [string]$Bugs = (Join-Path $PSScriptRoot 'bug-map.psd1'),
    [string]$Out = (Join-Path $PSScriptRoot '..\..\docs\TEST_REPORT.generated.md')
)
$ErrorActionPreference = 'Stop'

# ---- test cases (ID, title, priority, module) from TEST_CASES.md
$tc = [ordered]@{}
$module = ''
foreach ($line in Get-Content $Cases -Encoding UTF8) {
    if ($line -match '^### (M\d\d)\. (.+?) — .*· (.+)$') { $module = $Matches[1]; $moduleName = $Matches[2]; $member = $Matches[3]; continue }
    if ($line -match '^\| (TC-[A-Z0-9]+-\d+) \| ([^|]+)\| (P\d) \| ([^|]+)\|') {
        $tc[$Matches[1]] = [pscustomobject]@{ Id = $Matches[1]; Title = $Matches[2].Trim(); Priority = $Matches[3]; Type = $Matches[4].Trim()
            Module = $module; ModuleName = $moduleName; Member = $member; Status = 'Not run'; Actual = ''; Evidence = ''; Bug = '' }
    }
}

$map = Import-PowerShellDataFile $Bugs   # @{ Bugs = @{ 'TC-..' = 'BUG-..' }; NeedsConfirmation = @{ 'TC-..' = 'reason' } }

# ---- results from the TRX files
$ns = @{ t = 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010' }
$supplementary = @()
foreach ($file in Get-ChildItem $Results -Filter *.trx) {
    [xml]$trx = Get-Content $file.FullName -Encoding UTF8
    foreach ($r in (Select-Xml -Xml $trx -XPath '//t:UnitTestResult' -Namespace $ns).Node) {
        if ($r.testName -notmatch 'TC_([A-Z0-9]+)_(\d+)') { continue }
        $id = "TC-$($Matches[1])-$($Matches[2])"
        $msg = ($r.Output.ErrorInfo.Message, $r.Output.StdOut | Where-Object { $_ } | Select-Object -First 1) -join ''
        $msg = ($msg -replace '\s+', ' ').Trim()
        if ($msg.Length -gt 220) { $msg = $msg.Substring(0, 220) + '…' }
        $short = ($r.testName -split '\.')[-1]
        if ($r.testName -match 'Supplementary') {
            $supplementary += [pscustomobject]@{ Id = $id; Test = $short; Outcome = $r.outcome; Message = $msg }
            continue
        }
        if (-not $tc.Contains($id)) { continue }
        $c = $tc[$id]
        $c.Evidence = "$short ($([math]::Round([timespan]::Parse($r.duration).TotalSeconds, 1)) s)"
        switch ($r.outcome) {
            'Passed' { $c.Status = 'Pass'; $c.Actual = 'Như mong đợi' }
            'Failed' {
                if ($map.NeedsConfirmation.ContainsKey($id)) { $c.Status = 'Cần xác nhận'; $c.Actual = $map.NeedsConfirmation[$id] }
                else { $c.Status = 'Fail'; $c.Actual = $msg }
            }
            'NotExecuted' {
                $reason = ($r.Output.StdOut, $r.Output.ErrorInfo.Message | Where-Object { $_ } | Select-Object -First 1)
                if (-not $reason) { $reason = '' }
                $reason = ($reason -replace '\s+', ' ').Trim()
                $c.Status = if ($reason -match '^Not run') { 'Not run' } elseif ($reason -match 'thời gian') { 'Blocked – thời gian' } else { 'Blocked – chưa triển khai' }
                if ($c.Status -eq 'Blocked – thời gian') { $reason = 'Không giả lập được thời gian: code dùng DateTime.Now / UtcNow / Today trực tiếp, không có TimeProvider. Xem test bổ sung bên dưới.' }
                $c.Actual = $reason
                $c.Evidence = $short
            }
        }
        if ($map.Bugs.ContainsKey($id)) { $c.Bug = if ($c.Status -eq 'Pass') { "$($map.Bugs[$id]) (đã sửa)" } else { $map.Bugs[$id] } }
    }
}

# ---- summary
function Count($items, $status) { @($items | Where-Object { $_.Status -like $status }).Count }
$sb = [System.Text.StringBuilder]::new()
[void]$sb.AppendLine('## Tổng hợp')
[void]$sb.AppendLine()
[void]$sb.AppendLine('| Module | Thành viên | Tổng | Pass | Fail | Blocked | Cần xác nhận | Not run |')
[void]$sb.AppendLine('|---|---|---|---|---|---|---|---|')
$all = $tc.Values
foreach ($g in $all | Group-Object Module) {
    $i = $g.Group
    [void]$sb.AppendLine("| $($g.Name) $($i[0].ModuleName) | $($i[0].Member) | $($i.Count) | $(Count $i 'Pass') | $(Count $i 'Fail') | $(Count $i 'Blocked*') | $(Count $i 'Cần xác nhận') | $(Count $i 'Not run') |")
}
[void]$sb.AppendLine("| **Tổng** | | **$($all.Count)** | **$(Count $all 'Pass')** | **$(Count $all 'Fail')** | **$(Count $all 'Blocked*')** | **$(Count $all 'Cần xác nhận')** | **$(Count $all 'Not run')** |")
[void]$sb.AppendLine()
$line = foreach ($p in 'P1', 'P2', 'P3') {
    $i = @($all | Where-Object Priority -eq $p)
    $run = @($i | Where-Object { $_.Status -in 'Pass', 'Fail', 'Cần xác nhận' })
    $pct = if ($run.Count) { [math]::Round(100 * (Count $i 'Pass') / $run.Count, 1) } else { 0 }
    "$p $pct% Pass ($(Count $i 'Pass')/$($run.Count) TC đã chạy, $($i.Count) TC)"
}
[void]$sb.AppendLine('Theo ưu tiên (tỉ lệ Pass trên số TC đã chạy, không tính Blocked / Not run): ' + ($line -join ' | '))
[void]$sb.AppendLine()

[void]$sb.AppendLine('## Chi tiết')
[void]$sb.AppendLine()
[void]$sb.AppendLine('| TC ID | Ưu tiên | Tiêu đề | Trạng thái | Kết quả thực tế | Bug ID | Bằng chứng (test) |')
[void]$sb.AppendLine('|---|---|---|---|---|---|---|')
foreach ($c in $all) {
    $actual = $c.Actual -replace '\|', '/'
    [void]$sb.AppendLine("| $($c.Id) | $($c.Priority) | $($c.Title) | $($c.Status) | $actual | $($c.Bug) | ``$($c.Evidence)`` |")
}
[void]$sb.AppendLine()
[void]$sb.AppendLine('## Kiểm tra bổ sung')
[void]$sb.AppendLine()
[void]$sb.AppendLine('Test thêm cho TC đang Blocked vì chưa triển khai: chỉ là bằng chứng phụ, không đổi trạng thái của TC.')
[void]$sb.AppendLine()
[void]$sb.AppendLine('| TC ID | Test bổ sung | Kết quả | Ghi chú |')
[void]$sb.AppendLine('|---|---|---|---|')
foreach ($s in $supplementary) { [void]$sb.AppendLine("| $($s.Id) | ``$($s.Test)`` | $($s.Outcome) | $($s.Message -replace '\|', '/') |") }

$sb.ToString() | Set-Content -Path $Out -Encoding UTF8
Write-Host "Written $Out"
$all | Group-Object Status | ForEach-Object { Write-Host "$($_.Name): $($_.Count)" }
