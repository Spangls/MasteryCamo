param(
    [string]$GameRoot = '',
    [string]$PluginDll = ''
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($GameRoot) -and -not [string]::IsNullOrWhiteSpace($env:SPT_DIR)) {
    $GameRoot = $env:SPT_DIR
}
if ([string]::IsNullOrWhiteSpace($GameRoot)) {
    $candidate = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
    if (Test-Path -LiteralPath (Join-Path $candidate 'EscapeFromTarkov.exe')) {
        $GameRoot = $candidate
    }
}
if ([string]::IsNullOrWhiteSpace($GameRoot) -or -not (Test-Path -LiteralPath (Join-Path $GameRoot 'EscapeFromTarkov.exe'))) {
    throw 'Could not locate SPT root (EscapeFromTarkov.exe). Pass -GameRoot <path> or set $env:SPT_DIR.'
}
if ([string]::IsNullOrWhiteSpace($PluginDll)) {
    $PluginDll = Join-Path $PSScriptRoot '..\Client\bin\Release\MasteryCamo.Client.dll'
}

$cecilPath = Join-Path $GameRoot 'BepInEx\core\Mono.Cecil.dll'
$asmPath = Join-Path $GameRoot 'BepInEx\interop\Assembly-CSharp.dll'
if (-not (Test-Path -LiteralPath $asmPath)) {
    $asmPath = Join-Path $GameRoot 'EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll'
}

if (-not (Test-Path -LiteralPath $cecilPath)) { throw "Mono.Cecil.dll not found at $cecilPath" }
if (-not (Test-Path -LiteralPath $asmPath)) { throw "Assembly-CSharp.dll not found at $asmPath" }
if (-not (Test-Path -LiteralPath $PluginDll)) { throw "Built plugin DLL not found at $PluginDll" }

Add-Type -Path $cecilPath
$eft = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($asmPath)
$plugin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path $PluginDll).Path)

function Assert-Type([string]$fullName) {
    $t = $eft.MainModule.GetType($fullName)
    if (-not $t) { throw "Missing EFT type: $fullName" }
    return $t
}

function Assert-Method($type, [string]$methodName, [int]$paramCount = -1) {
    $m = $type.Methods | Where-Object {
        $_.Name -eq $methodName -and ($paramCount -lt 0 -or $_.Parameters.Count -eq $paramCount)
    } | Select-Object -First 1
    if (-not $m) { throw "Missing method $($type.FullName)::$methodName (paramCount=$paramCount)" }
}

function Assert-Field($type, [string]$fieldName) {
    $f = $type.Fields | Where-Object { $_.Name -eq $fieldName } | Select-Object -First 1
    $p = $type.Properties | Where-Object { $_.Name -eq $fieldName } | Select-Object -First 1
    if (-not $f -and -not $p) { throw "Missing field/property $($type.FullName).$fieldName" }
}

# Step 1 hooks
$uiCtx = Assert-Type 'EFT.UI.ItemUiContext'
Assert-Method $uiCtx 'GetItemContextInteractions'
Assert-Method $uiCtx 'ModWeapon'

$ci = Assert-Type 'EFT.UI.ContextInteractions`1'
Assert-Field $ci '_dynamicInteractions'

$bci = Assert-Type 'EFT.UI.BaseItemContextInteractions'
Assert-Field $bci '_onCloseAction'

$ios = Assert-Type 'EFT.UI.ItemObserveScreen`2'
Assert-Method $ios 'CreateModSlotViews'
Assert-Method $ios 'Close'

$wp = Assert-Type 'EFT.UI.WeaponModding.WeaponPreview'
Assert-Method $wp 'Rotate'
Assert-Method $wp 'get_WeaponPreviewCamera'
Assert-Field $wp 'Rotator'
Assert-Field $wp '_currentItem'
Assert-Field $wp '_originalObject'
Assert-Field $wp '_weaponPreviewLights'

$cgSetup = $wp.NestedTypes | Where-Object { $_.Name -eq '__c__DisplayClass23_0' } | Select-Object -First 1
if (-not $cgSetup) { throw 'Missing nested type EFT.UI.WeaponModding.WeaponPreview/__c__DisplayClass23_0' }
Assert-Method $cgSetup 'Method_Internal_Void_Token_IEasyBundle_0' 1
Assert-Field $cgSetup '__4__this'

Assert-Method $wp 'Zoom' 1

$initOp = Assert-Type 'EFT.ClientApplicationInitOperation'
Assert-Method $initOp 'CursorVisibilityChangedHandler'

$ag = Assert-Type 'EFT.AbstractGame'
Assert-Method $ag 'get_InRaid'

# Step 2 hooks
$of = Assert-Type 'EFT.ObjectsFactory'
Assert-Method $of 'CreateItemAsync' 6

$fa = Assert-Type 'EFT.Firearms'
Assert-Method $fa 'SetupMod' 2
Assert-Method $fa 'RemoveMod' 1

$oih = Assert-Type 'EFT.ObjectInHands'
Assert-Field $oih '_weaponPrefab'
Assert-Field $oih 'ContainerCollectionView'

$wpref = Assert-Type 'WeaponPrefab'
Assert-Field $wpref '_localWeaponRoot'
Assert-Field $wpref '_objectInstance'

$ccv = Assert-Type 'ContainerCollectionView'
Assert-Field $ccv 'ContainerBones'
Assert-Method $ccv 'GetViewForSlot' 1
$slotView = $ccv.NestedTypes | Where-Object { $_.Name -eq 'SlotView' } | Select-Object -First 1
if (-not $slotView) { throw 'Missing nested type ContainerCollectionView/SlotView' }
Assert-Field $slotView 'Item'
Assert-Field $slotView 'ItemView'
Assert-Field $slotView 'Bone'

$apo = Assert-Type 'EFT.AssetsManager.AssetPoolObject'
Assert-Method $apo 'ReturnToPool' 0
Assert-Method $apo 'OnDestroy' 0

$ie = Assert-Type 'EFT.InventoryLogic.ItemExtensions'
Assert-Method $ie 'CloneItemInternal' 4

$hot = Assert-Type 'HotObject'
Assert-Method $hot 'SetTemperatureToRenderer' 2
Assert-Field $hot '_renderer'

$rain = Assert-Type 'RainCondensator'
Assert-Method $rain 'OnEnable' 0
Assert-Method $rain 'UpdateValues' 0
Assert-Method $rain 'OnDisable' 0
Assert-Field $rain '_renderer'

# Step 5 hooks
$ih = Assert-Type 'IconsHash'
Assert-Method $ih 'GetItemHash' 1
Assert-Method $ih 'HashForItem' 1

$itemType = Assert-Type 'EFT.InventoryLogic.Item'
Assert-Method $itemType 'RaiseRefreshEvent' 2

$sr = Assert-Type 'ShaderReplacer'
Assert-Method $sr 'Replace' 1
Assert-Field $sr '_replacedShaders'
$srPath = $sr.NestedTypes | Where-Object { $_.Name -eq 'MaterialPath' } | Select-Object -First 1
if (-not $srPath) { throw 'Missing nested type ShaderReplacer/MaterialPath' }
Assert-Field $srPath 'Renderer'
Assert-Field $srPath 'MaterialIndex'
Assert-Field $srPath 'OriginalShader'

# Step 7 hooks & progression metadata
$gw = Assert-Type 'EFT.GameWorld'
Assert-Method $gw 'OnGameStarted' 0
Assert-Method $gw 'Dispose' 0
Assert-Field $gw 'MainPlayer'

$player = Assert-Type 'EFT.Player'
Assert-Method $player 'OnBeenKilledByAggressor' 4
Assert-Method $player 'OnGameSessionEnd' 4
Assert-Method $player 'Init' 18
Assert-Type 'EFT.ExitStatus' | Out-Null

Assert-Field $uiCtx '_profile'

$profile = Assert-Type 'EFT.Profile'
Assert-Field $profile 'QuestsData'
Assert-Field $profile 'AchievementsData'
Assert-Field $profile 'Info'
Assert-Field $profile 'Inventory'

$profileInfo = Assert-Type 'EFT.ProfileInfo'
Assert-Method $profileInfo 'get_Side' 0
Assert-Method $profileInfo 'get_Level' 0
Assert-Method $profileInfo 'get_Settings' 0

$profileSettings = Assert-Type 'EFT.ProfileSettings'
Assert-Field $profileSettings 'Role'

$wildSpawn = Assert-Type 'EFT.WildSpawnType'
$inv = Assert-Type 'EFT.InventoryLogic.Inventory'
Assert-Method $inv 'get_AllRealPlayerItems' 0

$questData = Assert-Type 'EFT.Quests.QuestStatusData'
Assert-Field $questData 'Id'
Assert-Field $questData 'Status'

$countersCol = Assert-Type 'EFT.Counters.CountersCollection'
Assert-Method $countersCol 'GetAllInt' 1

# Step 8 sync & server insurance remap hooks
$chatScreen = Assert-Type 'EFT.UI.Chat.ChatScreen'
Assert-Method $chatScreen 'Show'

$transferScreen = Assert-Type 'EFT.UI.TransferItemsScreen'
Assert-Method $transferScreen 'Show' 1

# TasksScreen Challenges tab hooks
$tasksScreen = Assert-Type 'EFT.UI.TasksScreen'
Assert-Method $tasksScreen 'Show' 6
Assert-Method $tasksScreen 'ShowCurrentTab' 0
Assert-Method $tasksScreen 'ShowMainQuests' 1
Assert-Method $tasksScreen 'ShowSideQuests' 1
Assert-Method $tasksScreen 'ShowDailyQuests' 1
Assert-Field $tasksScreen '_mainQuestToggleSpawner'
Assert-Field $tasksScreen '_dailyQuestsToggleSpawner'
Assert-Field $tasksScreen '_defaultQuestsToggleSpawner'
Assert-Field $tasksScreen '_tasksPanel'
Assert-Field $tasksScreen '_mainQuestView'
Assert-Field $tasksScreen '_noActiveTasksObject'
Assert-Field $tasksScreen '_questSearchInputField'
Assert-Field $tasksScreen '_session'

$toggleSpawner = Assert-Type 'EFT.UI.UIAnimatedToggleSpawner'
Assert-Method $toggleSpawner 'SetHeaderText' 2
Assert-Method $toggleSpawner 'ToggleSilently' 1
Assert-Field $toggleSpawner '_toggleGroup'
Assert-Field $toggleSpawner 'SpawnableToggle'
Assert-Field $toggleSpawner 'IsToggled'

$spawnableToggle = Assert-Type 'EFT.UI.UISpawnableToggle'
Assert-Field $spawnableToggle '_headerLabel'
Assert-Field $spawnableToggle '_sizeLabel'
Assert-Field $spawnableToggle '_iconSprite'
Assert-Field $spawnableToggle 'Toggle'

Assert-Type 'EFT.UI.LocalizedText' | Out-Null

$serverCorePath = Join-Path $GameRoot 'SPT_Runtime\SPTarkov.Server.Core.dll'
if (-not (Test-Path -LiteralPath $serverCorePath)) { throw "SPTarkov.Server.Core.dll not found at $serverCorePath" }
$serverCore = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($serverCorePath)
$mailSendSvc = $serverCore.MainModule.GetType('SPTarkov.Server.Core.Services.Commerce.MailSendService')
if (-not $mailSendSvc) { throw 'Missing Server type: SPTarkov.Server.Core.Services.Commerce.MailSendService' }
Assert-Method $mailSendSvc 'ProcessItemsBeforeAddingToMail' 2

# Localization hooks
$locMgr = Assert-Type 'EFT.LocalizationManager'
Assert-Method $locMgr 'get_Instance' 0
Assert-Method $locMgr 'get_Culture' 0

$notifMgr = Assert-Type 'EFT.Communications.NotificationManager'
Assert-Method $notifMgr 'DisplayMessageNotification' 5

$psExt = Assert-Type 'EFT.ProfileSettingsExtension'
Assert-Method $psExt 'IsBoss' 1
Assert-Method $psExt 'IsBossOrFollower' 1

$wstExt = Assert-Type 'WildSpawnTypeExtension'
Assert-Method $wstExt 'IsPmcBot' 1

$weaponType = Assert-Type 'EFT.InventoryLogic.Weapon'
Assert-Method $weaponType 'get_WeapClass' 0

# Built plugin verification
$pluginType = $plugin.MainModule.GetType('MasteryCamo.Client.Plugin')
if (-not $pluginType) { throw 'Missing MasteryCamo.Client.Plugin in built DLL' }
$hasBepInPlugin = $pluginType.CustomAttributes | Where-Object { $_.AttributeType.Name -eq 'BepInPlugin' }
if (-not $hasBepInPlugin) { throw 'MasteryCamo.Client.Plugin is missing [BepInPlugin] attribute' }

$patchCount = ($plugin.MainModule.Types | Where-Object { $_.BaseType -and $_.BaseType.Name -eq 'ModulePatch' }).Count
if ($patchCount -lt 32) { throw "Expected at least 32 ModulePatch classes, found $patchCount" }

Write-Output "CheckClientHooks OK: verified all SPT 5.0 / EFT 1.3.5.1 targets and $patchCount ModulePatch classes in MasteryCamo.Client.dll."
