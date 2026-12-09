# Lab 00 — check the tools needed for the DDD labs.
# Usage:  pwsh ./labs/00-big-ball-of-mud/scripts/check-env.ps1   (or Windows PowerShell 5.1)

function Test-Tool($name, [scriptblock]$probe, $hint) {
    try {
        $out = & $probe 2>$null
        if ($LASTEXITCODE -ne 0 -or -not $out) { throw "missing" }
        Write-Host ("[OK]   {0,-10} {1}" -f $name, ($out | Select-Object -First 1))
    } catch {
        Write-Host ("[MISS] {0,-10} {1}" -f $name, $hint) -ForegroundColor Yellow
    }
}

Test-Tool ".NET 10"  { dotnet --list-sdks | Select-String "^10\." } "Install .NET SDK 10: https://dotnet.microsoft.com/download"
Test-Tool "git"      { git --version } "Install Git"
Test-Tool "docker"   { docker version --format '{{.Server.Version}}' } "Needed from Lab 16: start Rancher Desktop / Docker Desktop"
Write-Host ""
Write-Host "Labs 00-15 only need .NET 10. Docker is needed from Lab 16 (PostgreSQL) and Lab 29 (RabbitMQ)."
