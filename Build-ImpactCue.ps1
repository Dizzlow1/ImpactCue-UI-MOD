[CmdletBinding()]
param([string]$SptRoot)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$ModVersion = '2.0.3'
$ProjectRoot = $PSScriptRoot

function Fail([string]$Message) { Write-Host "[ERROR] $Message" -ForegroundColor Red; exit 1 }
function Info([string]$Message) { Write-Host "[INFO] $Message" -ForegroundColor Cyan }
function Ok([string]$Message) { Write-Host "[OK] $Message" -ForegroundColor Green }


$CustomFolderSpecs = @(
    @{ Name = 'KillFeedLogos'; Extensions = @('.png','.jpg','.jpeg') },
    @{ Name = 'FactionIcons'; Extensions = @('.png') },
    @{ Name = 'sounds'; Extensions = @('.wav','.mp3','.ogg') },
    @{ Name = 'Crosshairs'; Extensions = @('.png','.jpg','.jpeg','.bmp','.tga') }
)

function Copy-AllowedCustomFiles([string]$SourceDir, [string]$DestinationDir, [string[]]$Extensions) {
    New-Item -ItemType Directory -Path $DestinationDir -Force | Out-Null
    if (!(Test-Path -LiteralPath $SourceDir -PathType Container)) { return }

    $allowed = @{}
    foreach ($extension in $Extensions) {
        if (![string]::IsNullOrWhiteSpace($extension)) {
            $allowed[$extension.ToLowerInvariant()] = $true
        }
    }

    foreach ($file in @(Get-ChildItem -LiteralPath $SourceDir -File -ErrorAction SilentlyContinue)) {
        $extension = $file.Extension.ToLowerInvariant()
        if ($file.Name -ieq 'README.txt' -or $allowed.ContainsKey($extension)) {
            Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $DestinationDir $file.Name) -Force
        }
    }
}

function Read-UInt32BigEndian([byte[]]$Bytes, [int]$Offset) {
    if ($null -eq $Bytes -or $Offset -lt 0 -or ($Offset + 4) -gt $Bytes.Length) {
        Fail "Invalid big-endian read request at offset $Offset"
    }

    return [uint32]((([uint32]$Bytes[$Offset]) -shl 24) -bor
                    (([uint32]$Bytes[$Offset + 1]) -shl 16) -bor
                    (([uint32]$Bytes[$Offset + 2]) -shl 8) -bor
                    ([uint32]$Bytes[$Offset + 3]))
}

function Test-EmbeddedPng([string]$Path) {
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -lt 33) { Fail "Embedded PNG is too small: $Path" }
    if ($bytes.Length -gt (16 * 1024 * 1024)) { Fail "Embedded PNG exceeds 16 MiB guard: $Path" }

    $signature = @(0x89,0x50,0x4E,0x47,0x0D,0x0A,0x1A,0x0A)
    for ($i = 0; $i -lt $signature.Count; $i++) {
        if ($bytes[$i] -ne $signature[$i]) { Fail "Embedded PNG signature is invalid: $Path" }
    }

    $ihdrLength = Read-UInt32BigEndian $bytes 8
    if ($ihdrLength -ne 13) { Fail "Embedded PNG IHDR length is invalid: $Path" }
    if ($bytes[12] -ne 0x49 -or $bytes[13] -ne 0x48 -or $bytes[14] -ne 0x44 -or $bytes[15] -ne 0x52) {
        Fail "Embedded PNG is missing IHDR as the first chunk: $Path"
    }

    $width = Read-UInt32BigEndian $bytes 16
    $height = Read-UInt32BigEndian $bytes 20
    if ($width -lt 1 -or $height -lt 1 -or $width -gt 8192 -or $height -gt 8192) {
        Fail "Embedded PNG dimensions are invalid: $Path ($width x $height)"
    }

    $bitDepth = [int]$bytes[24]
    $colorType = [int]$bytes[25]
    $compression = [int]$bytes[26]
    $filter = [int]$bytes[27]
    $interlace = [int]$bytes[28]
    if ($bitDepth -notin @(1,2,4,8,16)) { Fail "Embedded PNG bit depth is invalid: $Path ($bitDepth)" }
    if ($colorType -notin @(0,2,3,4,6)) { Fail "Embedded PNG color type is invalid: $Path ($colorType)" }
    if ($compression -ne 0 -or $filter -ne 0 -or $interlace -notin @(0,1)) {
        Fail "Embedded PNG IHDR flags are invalid: $Path"
    }
}

function Test-EmbeddedRgba([string]$Path) {
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -lt 12) { Fail "Embedded RGBA is too small: $Path" }

    $width = [System.BitConverter]::ToInt32($bytes, 0)
    $height = [System.BitConverter]::ToInt32($bytes, 4)
    if ($width -lt 1 -or $height -lt 1 -or $width -gt 512 -or $height -gt 512) {
        Fail "Embedded RGBA dimensions are invalid: $Path ($width x $height)"
    }

    $expected = 8 + ([int64]$width * [int64]$height * 4)
    if ([int64]$bytes.Length -ne $expected) {
        Fail "Embedded RGBA byte length is invalid: $Path (expected $expected, got $($bytes.Length))"
    }
}

function Resolve-SptRoot([string]$Requested) {
    if (![string]::IsNullOrWhiteSpace($Requested)) {
        $candidate = $Requested.Trim().Trim('"').Trim("'")
        try { $candidate = (Resolve-Path -LiteralPath $candidate).ProviderPath }
        catch { Fail "SPT root not found: $candidate" }
        if (Test-Path -LiteralPath (Join-Path $candidate 'BepInEx\core\BepInEx.dll')) { return $candidate }
        Fail "Not an SPT root: $candidate"
    }

    $candidates = @(
        $ProjectRoot,
        (Split-Path -Parent $ProjectRoot),
        $PSScriptRoot
    ) | Select-Object -Unique

    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath (Join-Path $candidate 'BepInEx\core\BepInEx.dll'))) {
            return (Resolve-Path -LiteralPath $candidate).ProviderPath
        }
    }

    Fail 'SPT root was not detected. Extract this buildable package into your SPT root, then run BUILD_IMPACTCUE.bat, or run Build-ImpactCue.ps1 -SptRoot D:\SPT'
}

$SptRoot = Resolve-SptRoot $SptRoot

Write-Host "ImpactCue-UI-MOD $ModVersion - standalone SPT 4.1.6 build"
Info "SPT root: $SptRoot"
Info 'Client runtime dependencies: BepInEx + Harmony + EFT/Unity assemblies only.'
Info 'Web Config server mod: SPT 4.1.6 / .NET 10, installed under SPT_Runtime\user\mods\ImpactCue-WebConfig.'
Info 'KmyTarkovApi: NOT USED'
Info 'GamePanelHUD: NOT USED'
Info 'Fika: OPTIONAL CLIENT 2.4.x / SERVER 2.4.x RUNTIME COMPATIBILITY (NO BUILD DEPENDENCY)'

$sourceDir = Join-Path $ProjectRoot 'Source'
$project = Join-Path $sourceDir 'ImpactCue-UI-MOD.csproj'
if (!(Test-Path -LiteralPath $project)) { Fail "Project missing: $project" }

$serverSourceDir = Join-Path $ProjectRoot 'ServerMod'
$serverProject = Join-Path $serverSourceDir 'ImpactCue-WebConfig.csproj'
if (!(Test-Path -LiteralPath $serverProject)) { Fail "Web Config server project missing: $serverProject" }

$licenseFile = Join-Path $ProjectRoot 'LICENSE'
if (!(Test-Path -LiteralPath $licenseFile -PathType Leaf)) { Fail "License missing: $licenseFile" }

$thirdPartyDir = Join-Path $ProjectRoot 'Docs\ThirdParty'
$tablerLicense = Join-Path $thirdPartyDir 'TablerIcons-MIT.txt'
if (!(Test-Path -LiteralPath $tablerLicense -PathType Leaf)) { Fail "Third-party license missing: $tablerLicense" }

$localesDir = Join-Path $ProjectRoot 'locales'
if (!(Test-Path -LiteralPath $localesDir -PathType Container)) { Fail "Locales directory missing: $localesDir" }

$localeFiles = @(Get-ChildItem -LiteralPath $localesDir -Filter '*.json' -File | Sort-Object Name)
if ($localeFiles.Count -eq 0) { Fail "No locale JSON files found: $localesDir" }

function Convert-LocaleObjectToHashtable($Object) {
    $table = @{}
    if ($null -eq $Object) { return $table }

    foreach ($property in $Object.PSObject.Properties) {
        $table[$property.Name] = $property.Value
    }
    return $table
}

$localeTables = @{}
foreach ($localeFile in $localeFiles) {
    if ($localeFile.Length -lt 16) { Fail "Locale file is invalid/empty: $($localeFile.FullName)" }

    try {
        $parsed = Get-Content -LiteralPath $localeFile.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
        $table = Convert-LocaleObjectToHashtable $parsed
    }
    catch {
        Fail "Locale JSON parse failed: $($localeFile.FullName) - $($_.Exception.Message)"
    }

    if ($null -eq $table -or $table.Count -eq 0) {
        Fail "Locale file has no entries: $($localeFile.FullName)"
    }

    $localeTables[$localeFile.BaseName] = $table
}

if (!$localeTables.ContainsKey('en')) { Fail "Required fallback locale missing: en.json" }

$enKeys = @($localeTables['en'].Keys | Sort-Object)
foreach ($localeCode in @($localeTables.Keys | Sort-Object)) {
    if ($localeCode -eq 'en') { continue }

    $localeTable = $localeTables[$localeCode]
    $localeKeys = @($localeTable.Keys | Sort-Object)
    $missing = @($enKeys | Where-Object { !$localeTable.ContainsKey($_) })
    $extra = @($localeKeys | Where-Object { !$localeTables['en'].ContainsKey($_) })

    if ($missing.Count -gt 0) {
        Fail ("{0}.json is missing {1} en.json key(s): {2}" -f $localeCode, $missing.Count, (($missing | Select-Object -First 8) -join ', '))
    }
    if ($extra.Count -gt 0) {
        Fail ("{0}.json has {1} unknown key(s): {2}" -f $localeCode, $extra.Count, (($extra | Select-Object -First 8) -join ', '))
    }
}

Ok ("Locale validation passed: {0}" -f (($localeFiles.Name) -join ', '))

$embeddedAudio = @(
    'ApexStyle1.wav','ApexStyle2.wav','ApexStyle3.wav','ApexStyle4.wav',
    'ValorantStyle1.wav','ValorantStyle2.wav','FortniteStyle1.wav','AmongUsStyle1.wav',
    'CODStyle1.wav','BattlefieldStyle1.wav'
)
foreach ($audioName in $embeddedAudio) {
    $audioPath = Join-Path $sourceDir (Join-Path 'Audio\Presets' $audioName)
    if (!(Test-Path -LiteralPath $audioPath)) { Fail "Embedded kill-sound file missing: $audioPath" }
    if ((Get-Item -LiteralPath $audioPath).Length -lt 44) { Fail "Embedded kill-sound file is invalid/empty: $audioPath" }
}
Ok 'Embedded kill-sound file guard passed.'

$embeddedHudIcons = @(
    'ImpactCueHeader.rgba',
    'PmcExtract.rgba','ScavExtract.rgba','Transit.rgba','Health.rgba','Hydration.rgba',
    'Energy.rgba','Weight.rgba','Ammo.rgba','Quest.rgba','Airdrop.rgba','Btr.rgba','Train.rgba',
    'GrenadeFrag.rgba','GrenadeSmokeGas.rgba',
    'BtrPassengerTopViewSimple.png',
    'HealthNormal.rgba','HealthHealing.rgba','HealthDamaged.rgba','AmmoAuto.rgba','AmmoSemi.rgba',
    'NavGeneral.rgba','NavCombat.rgba','NavKillFeed.rgba','NavAudio.rgba','NavTacticalHud.rgba','NavAdvanced.rgba',
    'ActionMore.rgba','ActionPlay.rgba','ActionSearch.rgba','CopyIcon.rgba','SliderThumb.rgba',
    'TargetBlackDivision.png','TargetWedgeBoss.png','TargetKilla.png','TargetTagilla.png'
)
foreach ($iconName in $embeddedHudIcons) {
    $iconPath = Join-Path $sourceDir (Join-Path 'UI\Assets' $iconName)
    if (!(Test-Path -LiteralPath $iconPath)) { Fail "Embedded HUD icon missing: $iconPath" }

    $extension = [System.IO.Path]::GetExtension($iconPath).ToLowerInvariant()
    if ($extension -eq '.png') {
        Test-EmbeddedPng $iconPath
    }
    elseif ($extension -eq '.rgba') {
        Test-EmbeddedRgba $iconPath
    }
    else {
        Fail "Unsupported embedded HUD icon format: $iconPath"
    }
}
Ok 'Embedded HUD icon guard passed (PNG signature/IHDR + RGBA header/length).'


$weaponIconDir = Join-Path $sourceDir 'UI\Assets\WeaponIcons'
if (!(Test-Path -LiteralPath $weaponIconDir)) {
    Fail "Weapon icon directory missing: $weaponIconDir"
}

[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$armorZoneNodes = @($projectXml.SelectNodes('//EmbeddedResource') |
    Where-Object { ([string]$_.Include) -like 'UI\ArmorZones\*.png' })
if ($armorZoneNodes.Count -ne 15) { Fail 'Armor Condition: expected 15 embedded PNG files.' }
foreach ($node in $armorZoneNodes) {
    $armorPath = Join-Path $sourceDir ([string]$node.Include)
    if (!(Test-Path -LiteralPath $armorPath)) { Fail "Armor Condition image missing: $armorPath" }
    Test-EmbeddedPng $armorPath
    $expectedName = 'ImpactCue.ArmorZones.' + [System.IO.Path]::GetFileName([string]$node.Include)
    if ([string]$node.LogicalName -ne $expectedName) { Fail "Armor Condition resource name mismatch: $armorPath" }
}
Ok 'Armor Condition resource guard passed: 15 PNG files and logical names verified.'

$weaponIconResourceNodes = @(
    $projectXml.SelectNodes('//EmbeddedResource') |
        Where-Object { ([string]$_.Include) -like 'UI\Assets\WeaponIcons\*.png' }
)
$embeddedWeaponIcons = @(
    $weaponIconResourceNodes |
        ForEach-Object { [System.IO.Path]::GetFileName([string]$_.Include) } |
        Sort-Object -Unique
)
$actualWeaponIcons = @(
    Get-ChildItem -LiteralPath $weaponIconDir -File -Filter '*.png' |
        Select-Object -ExpandProperty Name |
        Sort-Object -Unique
)

foreach ($node in $weaponIconResourceNodes) {
    $iconName = [System.IO.Path]::GetFileName([string]$node.Include)
    $expectedLogicalName = 'ImpactCue.WeaponIcons.' + $iconName
    if ([string]$node.LogicalName -ne $expectedLogicalName) {
        Fail "Weapon icon LogicalName mismatch: $iconName (expected '$expectedLogicalName', got '$([string]$node.LogicalName)')"
    }
}

foreach ($iconName in $embeddedWeaponIcons) {
    if ($actualWeaponIcons -notcontains $iconName) {
        Fail "Weapon icon is registered as EmbeddedResource but missing on disk: $iconName"
    }
}
foreach ($iconName in $actualWeaponIcons) {
    if ($embeddedWeaponIcons -notcontains $iconName) {
        Fail "Weapon icon exists on disk but is not registered as EmbeddedResource: $iconName"
    }

    $iconPath = Join-Path $weaponIconDir $iconName
    Test-EmbeddedPng $iconPath
    if ((Get-Item -LiteralPath $iconPath).Length -gt 2MB) {
        Fail "Embedded weapon icon exceeds runtime safety limit (2 MiB): $iconPath"
    }
}

Ok ("Embedded weapon icon guard passed: {0} PNG file(s), csproj sync OK." -f $actualWeaponIcons.Count)


$required = @(
    'BepInEx\core\BepInEx.dll',
    'BepInEx\core\0Harmony.dll',
    'EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll',
    'EscapeFromTarkov_Data\Managed\ItemComponent.Types.dll',
    'EscapeFromTarkov_Data\Managed\Comfort.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.CoreModule.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.IMGUIModule.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.ImageConversionModule.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.PhysicsModule.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.UIModule.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.AudioModule.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.UnityWebRequestModule.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.UnityWebRequestAudioModule.dll',
    'EscapeFromTarkov_Data\Managed\UnityEngine.TextRenderingModule.dll'
)
foreach ($relative in $required) {
    $full = Join-Path $SptRoot $relative
    if (!(Test-Path -LiteralPath $full)) { Fail "Required SPT file missing: $full" }
}

$forbidden = @('KmyTarkovApi', 'GamePanelHUDCore', 'GamePanelHUDHit', 'GamePanelHUDKill')
$sourceFiles = Get-ChildItem -LiteralPath $sourceDir -Recurse -File | Where-Object { $_.Extension -in @('.cs','.csproj') }
foreach ($file in $sourceFiles) {
    $text = Get-Content -LiteralPath $file.FullName -Raw
    foreach ($token in $forbidden) {
        if ($text -match [regex]::Escape($token)) {
            Fail "Forbidden dependency token '$token' found in source: $($file.FullName)"
        }
    }
}
Ok 'Standalone dependency guard passed.'

Info 'Tactical HUD: raid-gated status/ammo/grenades, inventory suppression, per-frame compass pose sampling, current-raid named extracts/transits, embedded HUD artwork, and external locale JSON files are included.'

$dotnet = (Get-Command dotnet.exe -ErrorAction SilentlyContinue).Source
if (!$dotnet) {
    $candidate = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $candidate) { $dotnet = $candidate }
}
if (!$dotnet) { Fail 'dotnet SDK not found.' }
Info "dotnet: $dotnet"

$backupRoot = Join-Path $SptRoot '_ImpactCue_Backups'
$pluginDir = Join-Path $SptRoot 'BepInEx\plugins\ImpactCue-UI-MOD'
New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
if (Test-Path -LiteralPath $pluginDir) {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $backup = Join-Path $backupRoot "ImpactCue-UI-MOD-$stamp"
    Copy-Item -LiteralPath $pluginDir -Destination $backup -Recurse -Force
    Ok "Existing ImpactCue backed up: $backup"
}

$legacyPluginDir = Join-Path $SptRoot 'BepInEx\plugins\Dizzlow-ImpactCue'
if (Test-Path -LiteralPath $legacyPluginDir) {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $legacyBackup = Join-Path $backupRoot "Dizzlow-ImpactCue-$stamp"
    Copy-Item -LiteralPath $legacyPluginDir -Destination $legacyBackup -Recurse -Force
    Remove-Item -LiteralPath $legacyPluginDir -Recurse -Force
    Ok "Legacy ImpactCue folder backed up and removed: $legacyBackup"
}

$serverModDir = Join-Path $SptRoot 'SPT_Runtime\user\mods\ImpactCue-WebConfig'
if (Test-Path -LiteralPath $serverModDir) {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $serverBackup = Join-Path $backupRoot "ImpactCue-WebConfig-$stamp"
    Copy-Item -LiteralPath $serverModDir -Destination $serverBackup -Recurse -Force
    Ok "Existing ImpactCue Web Config backed up: $serverBackup"
}

Info 'Building ImpactCue-UI-MOD against this SPT installation...'
& $dotnet build $project -c Release --nologo "/p:SptPath=$SptRoot"
if ($LASTEXITCODE -ne 0) { Fail "Build failed with exit code $LASTEXITCODE" }

$dll = Join-Path $sourceDir 'bin\Release\netstandard2.1\ImpactCue-UI-MOD.dll'
if (!(Test-Path -LiteralPath $dll)) { Fail "Build completed but DLL was not found: $dll" }

Info 'Building ImpactCue Web Config server mod for SPT 4.1.6...'
& $dotnet build $serverProject -c Release --nologo
if ($LASTEXITCODE -ne 0) { Fail "Web Config server build failed with exit code $LASTEXITCODE" }

$serverDll = Join-Path $serverSourceDir 'bin\Release\net10.0\ImpactCue-WebConfig.dll'
if (!(Test-Path -LiteralPath $serverDll)) { Fail "Web Config build completed but DLL was not found: $serverDll" }

New-Item -ItemType Directory -Path $pluginDir -Force | Out-Null
Copy-Item -LiteralPath $dll -Destination (Join-Path $pluginDir 'ImpactCue-UI-MOD.dll') -Force
Copy-Item -LiteralPath (Join-Path $ProjectRoot 'README.md') -Destination (Join-Path $pluginDir 'README.md') -Force
Copy-Item -LiteralPath $licenseFile -Destination (Join-Path $pluginDir 'LICENSE') -Force
$runtimeDocs = Join-Path $pluginDir 'Docs\ThirdParty'
New-Item -ItemType Directory -Path $runtimeDocs -Force | Out-Null
Copy-Item -Path (Join-Path $thirdPartyDir '*') -Destination $runtimeDocs -Recurse -Force
$runtimeLocales = Join-Path $pluginDir 'locales'
New-Item -ItemType Directory -Path $runtimeLocales -Force | Out-Null
Copy-Item -Path (Join-Path $localesDir '*.json') -Destination $runtimeLocales -Force
foreach ($spec in $CustomFolderSpecs) {
    $name = [string]$spec['Name']
    $extensions = [string[]]$spec['Extensions']
    Copy-AllowedCustomFiles (Join-Path $ProjectRoot $name) (Join-Path $pluginDir $name) $extensions
}
Ok "Installed runtime plugin: $pluginDir"

New-Item -ItemType Directory -Path $serverModDir -Force | Out-Null
Copy-Item -LiteralPath $serverDll -Destination (Join-Path $serverModDir 'ImpactCue-WebConfig.dll') -Force
Copy-Item -LiteralPath $licenseFile -Destination (Join-Path $serverModDir 'LICENSE') -Force
Ok "Installed Web Config server mod: $serverModDir"

$releaseRoot = Join-Path $SptRoot '_ImpactCue-UI-MOD-Release'
$releaseStage = Join-Path $releaseRoot 'release-stage'
$sourceStage = Join-Path $releaseRoot 'source-stage'
$releaseZip = Join-Path $releaseRoot "ImpactCue-UI-MOD-$ModVersion.zip"
$sourceZip = Join-Path $releaseRoot "ImpactCue-UI-MOD-$ModVersion-Source.zip"

New-Item -ItemType Directory -Path $releaseRoot -Force | Out-Null
Remove-Item -LiteralPath $releaseStage -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $sourceStage -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $releaseZip -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $sourceZip -Force -ErrorAction SilentlyContinue

$releasePlugin = Join-Path $releaseStage 'BepInEx\plugins\ImpactCue-UI-MOD'
New-Item -ItemType Directory -Path $releasePlugin -Force | Out-Null
Copy-Item -LiteralPath $dll -Destination (Join-Path $releasePlugin 'ImpactCue-UI-MOD.dll') -Force
Copy-Item -LiteralPath (Join-Path $ProjectRoot 'README.md') -Destination (Join-Path $releasePlugin 'README.md') -Force
Copy-Item -LiteralPath $licenseFile -Destination (Join-Path $releasePlugin 'LICENSE') -Force
$releaseDocs = Join-Path $releasePlugin 'Docs\ThirdParty'
New-Item -ItemType Directory -Path $releaseDocs -Force | Out-Null
Copy-Item -Path (Join-Path $thirdPartyDir '*') -Destination $releaseDocs -Recurse -Force
$releaseLocales = Join-Path $releasePlugin 'locales'
New-Item -ItemType Directory -Path $releaseLocales -Force | Out-Null
Copy-Item -Path (Join-Path $localesDir '*.json') -Destination $releaseLocales -Force
foreach ($spec in $CustomFolderSpecs) {
    $name = [string]$spec['Name']
    $extensions = [string[]]$spec['Extensions']
    Copy-AllowedCustomFiles (Join-Path $pluginDir $name) (Join-Path $releasePlugin $name) $extensions
}

$releaseServerMod = Join-Path $releaseStage 'SPT_Runtime\user\mods\ImpactCue-WebConfig'
New-Item -ItemType Directory -Path $releaseServerMod -Force | Out-Null
Copy-Item -LiteralPath $serverDll -Destination (Join-Path $releaseServerMod 'ImpactCue-WebConfig.dll') -Force
Copy-Item -LiteralPath $licenseFile -Destination (Join-Path $releaseServerMod 'LICENSE') -Force

Compress-Archive -Path (Join-Path $releaseStage '*') -DestinationPath $releaseZip -Force

$releaseAudit = Join-Path $releaseRoot 'release-audit'
Remove-Item -LiteralPath $releaseAudit -Recurse -Force -ErrorAction SilentlyContinue
Expand-Archive -LiteralPath $releaseZip -DestinationPath $releaseAudit -Force
$auditedPlugin = Join-Path $releaseAudit 'BepInEx\plugins\ImpactCue-UI-MOD'
$auditedServerMod = Join-Path $releaseAudit 'SPT_Runtime\user\mods\ImpactCue-WebConfig'
foreach ($requiredServerFile in @('ImpactCue-WebConfig.dll','LICENSE')) {
    if (!(Test-Path -LiteralPath (Join-Path $auditedServerMod $requiredServerFile) -PathType Leaf)) {
        Fail "Release ZIP is missing Web Config server file: SPT_Runtime/user/mods/ImpactCue-WebConfig/$requiredServerFile"
    }
}
foreach ($requiredRuntimeFile in @('ImpactCue-UI-MOD.dll','README.md','LICENSE')) {
    if (!(Test-Path -LiteralPath (Join-Path $auditedPlugin $requiredRuntimeFile) -PathType Leaf)) {
        Fail "Release ZIP is missing required runtime file: $requiredRuntimeFile"
    }
}
foreach ($localeFile in $localeFiles) {
    $relative = Join-Path 'locales' $localeFile.Name
    if (!(Test-Path -LiteralPath (Join-Path $auditedPlugin $relative) -PathType Leaf)) {
        Fail "Release ZIP is missing locale: $relative"
    }
}
$auditedThirdParty = Join-Path $auditedPlugin 'Docs\ThirdParty'
foreach ($requiredThirdPartyFile in @('TablerIcons-MIT.txt','Tabler-Armor-Hit-Icon-Source.svg','RaidInfoPanels-Attribution.txt')) {
    if (!(Test-Path -LiteralPath (Join-Path $auditedThirdParty $requiredThirdPartyFile) -PathType Leaf)) {
        Fail "Release ZIP is missing third-party notice/source: Docs/ThirdParty/$requiredThirdPartyFile"
    }
}
foreach ($spec in $CustomFolderSpecs) {
    $name = [string]$spec['Name']
    $extensions = [string[]]$spec['Extensions']
    $zipFolder = Join-Path $auditedPlugin $name
    $readme = Join-Path $zipFolder 'README.txt'
    if (!(Test-Path -LiteralPath $readme -PathType Leaf)) {
        Fail "Release ZIP is missing custom-folder README: $name/README.txt"
    }

    $runtimeFolder = Join-Path $pluginDir $name
    if (Test-Path -LiteralPath $runtimeFolder -PathType Container) {
        foreach ($file in @(Get-ChildItem -LiteralPath $runtimeFolder -File -ErrorAction SilentlyContinue)) {
            $ext = $file.Extension.ToLowerInvariant()
            if ($file.Name -ieq 'README.txt' -or $extensions -contains $ext) {
                if (!(Test-Path -LiteralPath (Join-Path $zipFolder $file.Name) -PathType Leaf)) {
                    Fail "Release ZIP dropped custom file: $name/$($file.Name)"
                }
            }
        }
    }
}
$sourceLeak = @(Get-ChildItem -LiteralPath $releaseAudit -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.Extension -in @('.cs','.csproj') })
if ($sourceLeak.Count -gt 0) {
    Fail "Release ZIP contains source files unexpectedly: $($sourceLeak[0].FullName)"
}
Remove-Item -LiteralPath $releaseAudit -Recurse -Force -ErrorAction SilentlyContinue
Ok 'Runtime ZIP content guard passed (DLL, README, locales, custom folders, custom files, no source).'

$sourcePackage = Join-Path $sourceStage "ImpactCue-UI-MOD-$ModVersion-Source"
New-Item -ItemType Directory -Path $sourcePackage -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $ProjectRoot 'Source') -Destination (Join-Path $sourcePackage 'Source') -Recurse -Force
Copy-Item -LiteralPath (Join-Path $ProjectRoot 'ServerMod') -Destination (Join-Path $sourcePackage 'ServerMod') -Recurse -Force
Copy-Item -LiteralPath $localesDir -Destination (Join-Path $sourcePackage 'locales') -Recurse -Force
Copy-Item -LiteralPath (Join-Path $ProjectRoot 'BUILD_IMPACTCUE.bat') -Destination (Join-Path $sourcePackage 'BUILD_IMPACTCUE.bat') -Force
Copy-Item -LiteralPath (Join-Path $ProjectRoot 'Build-ImpactCue.ps1') -Destination (Join-Path $sourcePackage 'Build-ImpactCue.ps1') -Force
if (Test-Path -LiteralPath (Join-Path $ProjectRoot 'Docs')) {
    Copy-Item -LiteralPath (Join-Path $ProjectRoot 'Docs') -Destination (Join-Path $sourcePackage 'Docs') -Recurse -Force
}
foreach ($doc in @('README.md','LICENSE','.gitignore')) {
    $src = Join-Path $ProjectRoot $doc
    if (Test-Path -LiteralPath $src) { Copy-Item -LiteralPath $src -Destination (Join-Path $sourcePackage $doc) -Force }
}
foreach ($spec in $CustomFolderSpecs) {
    $name = [string]$spec['Name']
    $extensions = [string[]]$spec['Extensions']
    Copy-AllowedCustomFiles (Join-Path $ProjectRoot $name) (Join-Path $sourcePackage $name) $extensions
}
Remove-Item -LiteralPath (Join-Path $sourcePackage 'Source\bin') -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath (Join-Path $sourcePackage 'Source\obj') -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath (Join-Path $sourcePackage 'ServerMod\bin') -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath (Join-Path $sourcePackage 'ServerMod\obj') -Recurse -Force -ErrorAction SilentlyContinue
foreach ($requiredSourceFile in @('README.md','LICENSE','BUILD_IMPACTCUE.bat','Build-ImpactCue.ps1')) {
    if (!(Test-Path -LiteralPath (Join-Path $sourcePackage $requiredSourceFile) -PathType Leaf)) {
        Fail "Source package is missing required file: $requiredSourceFile"
    }
}
$sourceThirdParty = Join-Path $sourcePackage 'Docs\ThirdParty'
foreach ($requiredThirdPartyFile in @('TablerIcons-MIT.txt','Tabler-Armor-Hit-Icon-Source.svg','RaidInfoPanels-Attribution.txt')) {
    if (!(Test-Path -LiteralPath (Join-Path $sourceThirdParty $requiredThirdPartyFile) -PathType Leaf)) {
        Fail "Source package is missing third-party notice/source: Docs/ThirdParty/$requiredThirdPartyFile"
    }
}
$sourceCompiledLeak = @(Get-ChildItem -LiteralPath $sourcePackage -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.Extension -in @('.dll','.pdb','.exe') })
if ($sourceCompiledLeak.Count -gt 0) {
    Fail "Source package contains compiled binaries unexpectedly: $($sourceCompiledLeak[0].FullName)"
}
Compress-Archive -Path $sourcePackage -DestinationPath $sourceZip -Force

$releaseHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $releaseZip).Hash
$sourceHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $sourceZip).Hash
"$releaseHash  ImpactCue-UI-MOD-$ModVersion.zip" | Set-Content -LiteralPath (Join-Path $releaseRoot "ImpactCue-UI-MOD-$ModVersion.sha256.txt") -Encoding ASCII
"$sourceHash  ImpactCue-UI-MOD-$ModVersion-Source.zip" | Set-Content -LiteralPath (Join-Path $releaseRoot "ImpactCue-UI-MOD-$ModVersion-Source.sha256.txt") -Encoding ASCII

Ok 'Build and packaging complete.'
Write-Host ''
Write-Host '=== END-USER / MOD UPLOAD ZIP ===' -ForegroundColor Green
Write-Host $releaseZip
Write-Host 'Contains: client runtime DLL + Web Config server DLL + README.md + LICENSE + Docs/ThirdParty + locales + KillFeedLogos/sounds/Crosshairs. NO SOURCE.'
Write-Host ''
Write-Host '=== DEVELOPER SOURCE ZIP ===' -ForegroundColor Cyan
Write-Host $sourceZip
Write-Host 'Contains: Source + ServerMod + locales + root build scripts + Docs + README.md + LICENSE + custom folders. NO COMPILED DLL.'
