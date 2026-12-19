$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& .\build.cmd
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$zip = 'dist\Ultimate-ASI-Loader-NoPDB_x64.zip'
if (!(Test-Path $zip)) {
    Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/ThirteenAG/Ultimate-ASI-Loader/releases/download/v10.1.4/Ultimate-ASI-Loader-NoPDB_x64.zip' -OutFile $zip
}
if ((Get-FileHash $zip).Hash -ne 'D16E0FCCF13B92C07BAF41EF5B3394A085A03027F07186A1FC44085C574CA461') {
    throw 'Unexpected ASI loader archive. Check the download before packaging.'
}
$staging = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
$plugin = Join-Path $staging 'plugins\RavenswatchHUD'
New-Item -ItemType Directory -Path $plugin -Force | Out-Null
try {
    Expand-Archive $zip -DestinationPath $staging
    Rename-Item "$staging\dinput8.dll" 'winhttp.dll'
    foreach ($name in 'RavenswatchHUD.asi','RavenswatchHUD.dll','README.md','Ultimate-ASI-Loader-LICENSE.txt') {
        Copy-Item "dist\plugins\RavenswatchHUD\$name" $plugin
    }
    Compress-Archive "$staging\*" -DestinationPath 'RavenswatchHUD.zip' -Force
} finally {
    Remove-Item -LiteralPath $staging -Recurse -Force
}
