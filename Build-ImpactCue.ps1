param(
    [string]$SptPath = 'E:\SPT',
    [string]$Destination = "$PSScriptRoot\dist",
    [string]$RustcPath = 'rustc.exe'
)

$ErrorActionPreference = 'Stop'
$version = '2.0.4'
$name = "ImpactCue-UI-MOD-$version"
$root = $PSScriptRoot
$target = [IO.Path]::GetFullPath($Destination)
$native = Join-Path $root 'Native\lib.rs'
$rust = (Get-Command $RustcPath -CommandType Application -ErrorAction Stop).Source
$SptPath = (Resolve-Path -LiteralPath $SptPath).Path
New-Item -ItemType Directory -Path $target -Force | Out-Null
if (!(Test-Path -LiteralPath "$SptPath\BepInEx\interop\Assembly-CSharp.dll")) {
    throw 'Start SPT 5.0 once to generate BepInEx interop files.'
}
$stage = Join-Path "$root\obj" ("build-" + [guid]::NewGuid().ToString('N'))
$client = "$stage\release\BepInEx\plugins\ImpactCue-UI-MOD"
$server = "$stage\release\SPT_Runtime\user\mods\ImpactCue-WebConfig"
$source = "$stage\source\$name-Source"
foreach ($path in @("$client\Native",$server,$source)) {
    New-Item -ItemType Directory -Path $path -Force | Out-Null
}
& $rust --edition 2024 --test $native --target x86_64-pc-windows-msvc -C debuginfo=0 -o "$stage\tests.exe"
if ($LASTEXITCODE) { throw 'Rust test build failed' }
& "$stage\tests.exe"
if ($LASTEXITCODE) { throw 'Rust tests failed' }
& $rust --edition 2024 --crate-name impactcue_core --crate-type cdylib --target x86_64-pc-windows-msvc $native -C opt-level=3 -C panic=abort -C target-feature=+crt-static -C strip=symbols -C link-arg=/Brepro --remap-path-prefix "$root=/ImpactCue" -o "$stage\ImpactCue.Core.dll"
if ($LASTEXITCODE) { throw 'Rust build failed' }
foreach ($proj in @('Source','ServerMod')) {
    dotnet build "$root\$proj" --configuration Release "-p:SptPath=$SptPath" --nologo -warnaserror
    if ($LASTEXITCODE) { throw "$proj build failed" }
}
Copy-Item -LiteralPath "$root\Source\bin\Release\net10.0\ImpactCue-UI-MOD.dll" -Destination $client
Copy-Item -LiteralPath "$stage\ImpactCue.Core.dll" -Destination "$client\Native"
Copy-Item -LiteralPath "$root\ServerMod\bin\Release\net10.0\ImpactCue-WebConfig.dll" -Destination $server
Copy-Item -LiteralPath "$root\LICENSE" -Destination $server
foreach ($part in @('LICENSE','Crosshairs','FactionIcons','KillFeedLogos','sounds','locales')) {
    Copy-Item -LiteralPath "$root\$part" -Destination $client -Recurse
}
New-Item -ItemType Directory -Path "$client\Docs" | Out-Null
Copy-Item -LiteralPath "$root\Docs\ThirdParty" -Destination "$client\Docs" -Recurse
Copy-Item -LiteralPath "$root\README.md" -Destination $client
foreach ($part in @('LICENSE','README.md','Crosshairs','FactionIcons','KillFeedLogos','sounds','locales','Docs','Native','Source','ServerMod','BUILD_IMPACTCUE.bat','Build-ImpactCue.ps1')) {
    $item = Get-Item -LiteralPath "$root\$part"
    if (!$item.PSIsContainer) {
        Copy-Item -LiteralPath $item.FullName -Destination $source
        continue
    }
    foreach ($file in Get-ChildItem -LiteralPath $item.FullName -Recurse -File) {
        $relative = $file.FullName.Substring($root.Length+1)
        if ($relative -match '(^|\\)(bin|obj|\.vs|target)(\\|$)') { continue }
        $dest = Join-Path $source $relative
        New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $dest
    }
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory("$stage\release","$stage\$name.zip")
[IO.Compression.ZipFile]::CreateFromDirectory("$stage\source","$stage\$name-Source.zip")
foreach ($file in @("$name.zip","$name-Source.zip")) {
    Copy-Item -LiteralPath "$stage\$file" -Destination $target
}
$staging = Get-Item -LiteralPath $stage
$parent = [IO.Path]::GetFullPath("$root\obj")
if ($staging.Parent.FullName -eq $parent -and $staging.Name -match '^build-[0-9a-f]{32}$' -and
    -not ($staging.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    Remove-Item -LiteralPath $staging.FullName -Force -Recurse
}
Write-Output "Built $name at $target"
