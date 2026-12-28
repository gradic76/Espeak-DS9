# Runs espeak.exe with a real time limit (the process is killed on timeout,
# unlike "timeout" in Git Bash). Prints its output, or TIMEOUT.
# Usage: run-espeak.ps1 -Exe <espeak.exe> -Seconds 20 -Arguments '--path=... -v hr -q -x -b 1 -f file'
param(
    [Parameter(Mandatory)] [string] $Exe,
    [int] $Seconds = 20,
    [Parameter(Mandatory)] [string] $Arguments
)
$psi = New-Object Diagnostics.ProcessStartInfo
$psi.FileName = $Exe
$psi.Arguments = $Arguments
$psi.UseShellExecute = $false
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$p = [Diagnostics.Process]::Start($psi)
$out = $p.StandardOutput.ReadToEndAsync()
$err = $p.StandardError.ReadToEndAsync()
if (-not $p.WaitForExit($Seconds * 1000)) {
    $p.Kill()
    "TIMEOUT after $Seconds s"
    exit 1
}
$out.Result.TrimEnd()
if ($err.Result.Trim()) { $err.Result.TrimEnd() }
