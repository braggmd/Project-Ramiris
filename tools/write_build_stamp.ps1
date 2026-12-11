# Writes the short git SHA the game falls back to when git is not available (an export).
# Same file as tools/write_build_stamp.sh. A missing git, or a failed write, must not be fatal:
# the C# reader uses "unknown" when the compiled stamp is empty.
$ErrorActionPreference = 'Continue'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$sha = 'unknown'
try {
    $out = & git -C $root rev-parse --short=7 HEAD 2>$null
    if ($LASTEXITCODE -eq 0 -and $out) {
        $sha = ([string]$out).Trim() -replace '\s', ''
    }
} catch {
    $sha = 'unknown'
}
$path = Join-Path $root 'scripts/Remiris/Core/BuildStamp.Generated.cs'
if ($sha -notmatch '^[0-9a-fA-F]{7}$') {
    # no git (a source zip): keep the stamp the zip was made with
    $sha = 'unknown'
    try { $m = [regex]::Match([System.IO.File]::ReadAllText($path), '"([0-9a-fA-F]{7})"'); if ($m.Success) { $sha = $m.Groups[1].Value } } catch { }
}
$content = @"
namespace Remiris.Core;

/// <summary>Written by tools/write_build_stamp.sh before each compile. Fallback when git is absent.</summary>
static class BuildStampGenerated
{
    public const string Sha = "$sha";
}
"@
$content = $content.Replace("`r`n", "`n").Replace("`r", "`n")
if (-not $content.EndsWith("`n")) { $content += "`n" }
$utf8 = New-Object System.Text.UTF8Encoding $false
[System.IO.File]::WriteAllText($path, $content, $utf8)
exit 0
