# Tests the process exit status of the real batch wrapper, without launching Unity.
param([string]$Pipeline=(Join-Path $PSScriptRoot '../hoshikujira.ps1'))
$ErrorActionPreference='Stop'
$root=Join-Path ([IO.Path]::GetTempPath()) ('hoshi-exit-test-'+[guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $root | Out-Null
    $driver=Join-Path $root 'driver.ps1'
    Set-Content -LiteralPath $driver -Value @'
param([string]$Repo,[string]$Stages,[string]$Codes)
$ErrorActionPreference='Stop'
$global:HoshiMockCodes=[Collections.Generic.Queue[int]]::new([int[]]($Codes -split ','))
function Get-Process { param($Name,$ErrorAction) }
function Start-Process {
    param($FilePath,$ArgumentList,[switch]$NoNewWindow,[switch]$PassThru,[switch]$Wait)
    [pscustomobject]@{ExitCode=$global:HoshiMockCodes.Dequeue()}
}
& (Join-Path $Repo 'tools/hoshikujira.ps1') -UnityPath (Join-Path $Repo 'dummy') -Stage $Stages -Slot ('a'*64)
exit $LASTEXITCODE
'@
    $cases=@(
        @{stages='TestDesktop';codes='0';want=0},
        @{stages='TestDuo';codes='6';want=6},
        @{stages='TestVR,TestJoin';codes='6,0';want=6},
        @{stages='TestDuo,TestVR';codes='6,7';want=1},
        @{stages='Proof';codes='6';want=1}
    )
    $shell=Get-Command pwsh -CommandType Application | Select-Object -First 1
    foreach ($c in $cases) {
        $repo=Join-Path $root ('repo-'+$c.codes+'-'+$c.stages)
        $tools=Join-Path $repo 'tools'
        New-Item -ItemType Directory -Path $tools -Force | Out-Null
        Copy-Item -LiteralPath $Pipeline -Destination (Join-Path $tools 'hoshikujira.ps1')
        Set-Content -LiteralPath (Join-Path $repo 'dummy') -Value 'placeholder'
        $out=& $shell.Path -NoProfile -NoLogo -File $driver -Repo $repo -Stages $c.stages -Codes $c.codes 2>&1
        $got=$LASTEXITCODE
        if ($got -ne $c.want) { throw "$($c.stages)/$($c.codes): expected $($c.want), got $got. $out" }
        $receipts=@(Get-ChildItem (Join-Path $repo 'logs/Hoshikujira') -Filter exit.txt -File -Recurse)
        if ($receipts.Count -ne ($c.codes -split ',').Count) { throw 'Not all requested stages ran' }
        Write-Output "PASS $($c.stages) / $($c.codes) -> $got"
    }
} finally {
    if (Test-Path -LiteralPath $root) { Remove-Item -LiteralPath $root -Recurse -Force }
}
