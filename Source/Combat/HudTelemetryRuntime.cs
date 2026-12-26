using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.Interactive;
using EFT.Quests;
using EFT.Vehicle;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dizzlow.ImpactCue
{
    internal static class HudTelemetryRuntime
    {
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly EBodyPart[] HealthParts =
        {
            EBodyPart.Head,
            EBodyPart.Chest,
            EBodyPart.Stomach,
            EBodyPart.LeftArm,
            EBodyPart.RightArm,
            EBodyPart.LeftLeg,
            EBodyPart.RightLeg
        };
        private static readonly string[] CurrentValueMemberNames = { "Current", "Value" };
        private static readonly string[] MaximumValueMemberNames = { "Maximum", "Max", "MaximumValue" };
        private static readonly string[] StaminaMaximumMemberNames = { "TotalCapacity", "Maximum", "Max", "Capacity" };
        private static readonly string[] StaminaCapacityMemberNames = { "StaminaCapacity" };
        private static readonly string[] StaminaNormalValueMemberNames = { "NormalValue" };
        private static readonly string[] HoldingBreathMemberNames = { "HoldingBreath", "holdingBreath" };
        private static readonly string[] BlockingUiVisibleMemberNames = { "IsShown", "IsVisible", "IsOpen", "Opened", "IsActive" };
        private static readonly string[] InternalMarkerNamePrefixes = { "EXFIL_", "EXTRACT_", "EXIT_", "TRANSIT_", "QUEST_" };
        private static readonly string[] TransitDisplayPrefixes = { "transit to ", "transition to ", "to " };
        private static readonly string[] TransitUiRejectTokens =
        {
            "Panel", "View", "Screen", "Canvas", "Widget", "Button", "Text", "Image",
            "Layout", "Timer", "GroupSize", "Counter", "Tooltip", "Menu", "Window",
            "Controller", "Manager", "Service", "Provider", "System", "Handler"
        };
        private static readonly string[] QuestLocationMemberNames =
        {
            "zoneId", "ZoneId", "ZoneID", "zone_id", "zoneIds", "ZoneIds", "ZoneIDs", "zone_ids",
            "triggerId", "TriggerId", "TriggerID", "trigger_id", "triggerIds", "TriggerIds", "trigger_ids",
            "placeId", "PlaceId", "PlaceID", "place_id", "objectiveId", "ObjectiveId", "ObjectiveID", "objective_id",
            "locationId", "LocationId", "LocationID", "location_id", "mapId", "MapId", "MapID", "map_id",
            "zone", "Zone", "location", "Location", "place", "Place",
            "target", "Target", "target_id", "targets", "Targets"
        };
        private static readonly string[] QuestWorldIdMemberNames =
        {
            "Id", "ID", "id", "_id", "ZoneId", "ZoneID", "zoneId", "zone_id",
            "TriggerId", "TriggerID", "triggerId", "trigger_id", "PlaceId", "PlaceID", "placeId", "place_id",
            "ExperienceId", "ExperienceID", "experienceId", "LocationId", "LocationID", "locationId",
            "PointId", "PointID", "pointId", "ObjectiveId", "ObjectiveID", "objectiveId", "Name", "PointName"
        };
        private static readonly string[] RuntimeQuestConditionNameHints =
        {
            "VisitPlace", "PlaceBeacon", "LeaveItemAtLocation", "PlaceItem", "CounterCreator",
            "FindItem", "QuestItem", "LaunchFlare", "Flare", "Signal", "Jammer",
            "ReachLocation", "Locate", "EnterZone", "Visit", "Zone", "Place"
        };
        private static readonly string[] QuestNestedContainerNames =
        {
            "Conditions", "conditions", "Children", "SubConditions", "Counter", "counter",
            "AvailableForFinish", "availableForFinish", "Finish", "Success", "Objective",
            "objective", "Objectives", "objectives", "Data", "data", "Mission", "mission",
            "Counters", "counters", "Requirements", "requirements", "Targets", "targets",
            "Condition", "condition", "SubCondition", "subCondition"
        };
        private static readonly string[] QuestWorldDecoratorTokens =
        {
            "triggervolume", "trigger", "collider", "objective", "marker", "volume", "zone", "point", "area"
        };

        private struct InventorySummary
        {
            internal float WeightKg;
            internal int ReserveAmmo;
            internal int LooseAmmo;
            internal int GrenadeCount;
        }

        internal static readonly HudTelemetrySnapshot Snapshot = new HudTelemetrySnapshot();
        internal static readonly List<CompassMarkerRecord> CompassMarkers = new List<CompassMarkerRecord>(32);
        private static readonly List<CompassMarkerRecord> PendingCompassMarkers = new List<CompassMarkerRecord>(32);
        private static readonly HashSet<string> PendingMarkerKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<CompassMarkerRecord> CachedExtractMarkers = new List<CompassMarkerRecord>(16);
        private static readonly List<CompassMarkerRecord> CachedTransitMarkers = new List<CompassMarkerRecord>(16);
        private static readonly List<CompassMarkerRecord> CachedQuestMarkers = new List<CompassMarkerRecord>(32);
        private static readonly List<QuestStatusData> RaidLocationBannerQuestScratch = new List<QuestStatusData>(32);
        private static float _nextRaidLocationBannerSummaryRefresh;
        private static int _raidLocationBannerQuestCount;
        private static int _raidLocationBannerBossCount;
        private const float RaidLocationBannerSummaryRefreshInterval = 0.50f;
        private static bool _extractMarkerCacheBuilt;
        private static bool _transitMarkerCacheBuilt;
        private static bool _questMarkerCacheBuilt;
        private static bool _questMarkersDirty = true;
        private static bool _transitMarkerCacheDirty = true;
        private static object _transitMarkerControllerReference;

        private static bool _transitTimerUiHookAvailable;
        private static readonly Dictionary<int, TransitPoint> StrictTransitPointsById =
            new Dictionary<int, TransitPoint>(16);

        private static readonly HashSet<ExfiltrationPoint> SubscribedExtractPoints =
            new HashSet<ExfiltrationPoint>();

        private sealed class RuntimeEventSubscription
        {
            internal object Source;
            internal EventInfo EventInfo;
            internal Delegate Handler;
        }

        private static readonly List<RuntimeEventSubscription> QuestEventSubscriptions =
            new List<RuntimeEventSubscription>(96);
        private static object _questEventController;
        private static bool _questEventHooksAvailable;
        private static bool _questEventHooksNeedResync;
        private static float _nextQuestEventHookRetry;
        private const float QuestEventHookRetryInterval = 0.25f;

        private static bool _buildingCompassSnapshot;
        private static int _markerRefreshStage;

        private const float RaidProbeInterval = 0.50f;
        private const float RaidReadyStabilizeSeconds = 1.25f;
        private const float RaidContextLossGraceSeconds = 5.00f;

        private const float BattleUiPostShowGuardSeconds = 0.10f;
        private const float PostDeployVisualGuardSeconds = 0.30f;

        private const float PostGameWorldStartedHudGuardSeconds = 0.35f;

        private const float BattleUiUnknownCountdownFallbackSeconds = 15.0f;
        private const float PreDeployUiResolveRetryInterval = 0.75f;
        private const int PreDeployUiMaxResolveAttempts = 4;

        private const float VitalRefreshInterval = 0.20f;
        private const float MetabolismRefreshInterval = 1.00f;
        private const float StaminaRefreshInterval = 0.05f;
        private const float BreathRefreshInterval = 0.05f;
        private const float WeaponRefreshInterval = 0.10f;
        private const float HeadingRefreshInterval = 1f / 30f;

        private const float InventoryRefreshInterval = 2.00f;
        private const float MagazineHudRefreshInterval = 0.50f;

        private static float _nextRaidProbe;
        private static float _nextStaminaRefresh;
        private static float _nextBreathRefresh;
        private static float _raidReadyCandidateSince = -1f;
        private static float _raidActivatedAt = -1f;
        private static float _raidContextLossSince = -1f;
        private static float _battleUiShownAt = -1f;
        private static float _postDeployReadySince = -1f;
        private static bool _battleUiShowHookAvailable;
        private static bool _gameWorldStartedHookAvailable;
        private static bool _missingRaidStartHooksWarningLogged;
        private static float _gameWorldStartedAt = -1f;
        private static GameWorld _gameWorldStartedWorld;
        private static bool _raidActivatedWithBattleUiSignal;
        private static int _tacticalHudRenderGateFrame = -1;
        private static bool _tacticalHudRenderGateValue;
        private static float _nextVitalRefresh;
        private static float _nextMetabolismRefresh;
        private static float _nextWeaponRefresh;
        private static float _nextHeadingRefresh;
        private static float _nextInventoryRefresh;
        private static float _nextMagazineHudRefresh;
        private static float _nextMarkerRefresh;
        private static float _nextDynamicMarkerStateRefresh;
        private static float _nextDynamicMarkerPositionRefresh;
        private static bool _dynamicMarkerStateCycleActive;
        private static int _dynamicMarkerStateCursor;
        private const int DynamicMarkerStatesPerFrame = 2;
        private const int DynamicMarkerEntriesInspectedPerFrame = 12;
        private const float DynamicMarkerStateRefreshInterval = 1.00f;
        private const float DynamicMarkerPositionRefreshInterval = 0.25f;
        private static object _cachedBtrRuntimeSource;
        private static bool _airdropLandingHookAvailable;
        private static readonly List<object> CachedAirdropRuntimeSources = new List<object>(4);
        private static float _raidHeavyWorkEarliestAt;
        private static bool _runtimeRaidCapturePending;
        private const float RaidHeavyWorkGraceSeconds = 3.00f;
        private static readonly Dictionary<string, string> TransitResolvedNameCache =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static bool _raidActive;
        private static bool _hideoutShootingRangeActive;
        private static object _hideoutPlayerOwner;
        private static Player _hideoutPlayer;
        private static float _nextHideoutShootingRangeProbe;
        private const float HideoutShootingRangeProbeInterval = 0.10f;
        private static bool _hideoutShootingRangeLogged;
        private static Type _hideoutGameOwnerAccessorType;
        private static PropertyInfo _hideoutGameOwnerProperty;
        private static FieldInfo _hideoutGameOwnerField;
        private static Type _hideoutOwnerAccessorType;
        private static PropertyInfo _hideoutInRangeProperty;
        private static FieldInfo _hideoutInRangeField;
        private static PropertyInfo _hideoutPlayerProperty;
        private static FieldInfo _hideoutPlayerField;
        private static bool _raidPlayerTemporarilyInactive;
        private static int _raidSceneHandle = int.MinValue;
        private static Player _raidPlayer;
        private static GameWorld _raidWorld;
        private static Weapon _cachedWeapon;
        private static object _cachedMagazineSlot;
        private static object _cachedMagazineInventoryController;
        private static readonly List<object> MagazineCandidates = new List<object>(16);
        private static readonly List<Magazine> CompatibleMagazineCandidates = new List<Magazine>(16);
        private static readonly List<MagazineHudRecord> CompatibleMagazineHudRecords = new List<MagazineHudRecord>(16);
        private static bool _magazineHudHasEquippedMagazine;
        private static int _magazineHudLooseAmmo;
        private static bool _magazineHudUnderbarrelActive;
        private static readonly Dictionary<Type, MethodInfo> ReachableMagazineMethods = new Dictionary<Type, MethodInfo>();
        private static readonly object[] ReachableMagazineArguments = { null };
        private static object _cachedAmmoSource;
        private static int _lastKnownMagazineCapacity;
        private static object _cachedHandsItem;
        private static object _cachedCurrentWeaponHudItem;
        private static object _cachedMovementContext;
        private static object _cachedPhysical;
        private static object _cachedStamina;
        // Per-inventory-refresh scratch. This runtime is updated on the Unity main thread.
        // Reuse the player item enumeration for the reserve-ammo fallback rather than
        // asking EFT to enumerate the profile inventory twice in the same refresh.
        private static readonly List<object> InventorySummaryItems = new List<object>(128);
        private static readonly HashSet<string> AmmoScanSeenIds = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<object> AmmoScanSeenObjects = new HashSet<object>();
        private static readonly Dictionary<string, string> NormalizedCaliberCache =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static Type _battleUiType;
        private const float BattleUiRootProbeInterval = 1.00f;
        private static float _nextBattleUiRootProbe;

        private static readonly List<MonoBehaviour> SceneBehaviours = new List<MonoBehaviour>(64);
        private static readonly List<GameObject> SceneScanRoots = new List<GameObject>(64);
        private static readonly List<GameObject> SceneRootScratch = new List<GameObject>(64);
        private static readonly List<Transform> SceneScanStack = new List<Transform>(2048);
        private static readonly List<MonoBehaviour> SceneScanComponents = new List<MonoBehaviour>(8);
        private static int _cachedSceneHandle = int.MinValue;
        private static int _cachedRaidSceneSignature;
        private static bool _sceneScanComplete;
        private static int _sceneScanLastFrame = -1;
        private const int SceneObjectsPerScanSlice = 32;
        private const int SceneObjectsPerWarmupSlice = 24;
        private const float RaidBackgroundWarmupDelaySeconds = 0.0f;

        private static int _nativeQuestTriggerIndexAttempts;
        private static int _nativeQuestTriggerStablePasses;
        private static float _nextNativeQuestTriggerIndexRetry;
        private static readonly HashSet<int> NativeQuestTriggerInstanceIds = new HashSet<int>();
        private const int MaxNativeQuestTriggerIndexAttempts = 12;
        private const int NativeQuestTriggerStablePassesToStop = 2;
        private const float NativeQuestTriggerEarlyStopAfterSeconds = 1.25f;
        private const float NativeQuestTriggerIndexRetryInterval = 0.40f;

        private static float _startupQuestConvergenceUntil;
        private static float _nextStartupQuestRuntimeProbe;
        private static int _lastStartupStartedQuestCount = -1;
        private const float StartupQuestConvergenceSeconds = 3.0f;
        private const float StartupQuestRuntimeProbeInterval = 0.20f;
        private static readonly HashSet<string> MarkerKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<object> EligibleExfils = new HashSet<object>();
        private static readonly HashSet<string> EligibleExfilNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<Component> BlockingRaidUiComponents = new List<Component>(8);
        private static readonly Dictionary<Component, CanvasGroup> BlockingRaidUiCanvasGroups = new Dictionary<Component, CanvasGroup>();
        private static readonly List<MonoBehaviour> BlockingRaidUiScratch = new List<MonoBehaviour>(64);
        private static readonly List<Component> PreDeployUiComponents = new List<Component>(8);
        private static readonly List<MonoBehaviour> PreDeployUiScratch = new List<MonoBehaviour>(96);
        private static bool _preDeployUiCandidatesResolved;
        private static int _preDeployUiResolveAttempts;
        private static float _nextPreDeployUiResolveAt;
        private const float BlockingUiProbeInterval = 0.20f;
        private const float BlockingUiCandidateRetryInterval = 5.00f;
        private static float _nextBlockingUiProbe;
        private static float _nextBlockingUiCandidateRetry;
        private static bool _hudSuppressedByGameUi;
        private static bool _hudSuppressedByBtr;
        private static bool _btrPassengerLifecycleHooksAvailable;
        private static bool _localBtrStateInitialized;
        private static EPlayerBtrState _lastLocalBtrState = EPlayerBtrState.Outside;
        private static readonly BtrPassengerHudSnapshot BtrPassengerSnapshot = new BtrPassengerHudSnapshot();
        private static BTRSide _localBtrSide;
        private static BTRView _localBtrView;
        private static int _localBtrSideId = -1;
        private static int _localBtrPlaceId = -1;
        private static float _btrTransitionGraceUntil;
        private static float _nextBtrExitRecoveryProbe;
        private static float _nextBtrStateSafetyProbe;
        private static int _btrOutsideSafetyConfirmations;
        private const float BtrStateSafetyProbeInterval = 0.25f;
        private const int BtrOutsideSafetyConfirmationsRequired = 2;
        private const float BtrTransitionGraceSeconds = 8f;
        private const float BtrExitRecoveryGraceSeconds = 5f;
        private const float BtrExitRecoveryProbeInterval = 0.05f;
        private static Component _battleUiRoot;
        private static bool _blockingUiCandidatesResolved;
        private static bool _eligibleExfilsResolved;
        private static bool _scavExfilMaskResolved;
        private static int _scavExfilMask;

        private static readonly Dictionary<Type, Dictionary<string, MemberInfo>> MemberLookupCache =
            new Dictionary<Type, Dictionary<string, MemberInfo>>();
        private static readonly Dictionary<Type, bool> JsonObjectLikeTypeCache = new Dictionary<Type, bool>();
        private static readonly Dictionary<Type, bool> KeyValueEnumerableTypeCache = new Dictionary<Type, bool>();
        private static readonly Dictionary<Type, bool> KeyValuePairTypeCache = new Dictionary<Type, bool>();
        private static readonly Dictionary<Type, PropertyInfo> KeyValueKeyPropertyCache = new Dictionary<Type, PropertyInfo>();
        private static readonly Dictionary<Type, PropertyInfo> KeyValueValuePropertyCache = new Dictionary<Type, PropertyInfo>();

        private readonly struct MethodLookupKey : IEquatable<MethodLookupKey>
        {
            internal readonly string Name;
            internal readonly int ArgumentCount;

            internal MethodLookupKey(string name, int argumentCount)
            {
                Name = name ?? string.Empty;
                ArgumentCount = argumentCount;
            }

            public bool Equals(MethodLookupKey other) =>
                ArgumentCount == other.ArgumentCount && string.Equals(Name, other.Name, StringComparison.Ordinal);
            public override bool Equals(object obj) => obj is MethodLookupKey other && Equals(other);
            public override int GetHashCode() => ((Name != null ? Name.GetHashCode() : 0) * 397) ^ ArgumentCount;
        }

        private static readonly Dictionary<Type, Dictionary<MethodLookupKey, MethodInfo[]>> MethodLookupCache =
            new Dictionary<Type, Dictionary<MethodLookupKey, MethodInfo[]>>();
        private static readonly object[] SingleInvokeArgument = new object[1];

        private static readonly List<object> ExfilPointsScratch = new List<object>(32);
        private static readonly List<object> TransitNearbyExfilScratch = new List<object>(32);
        private static readonly List<object> TransitPointsScratch = new List<object>(32);
        private static readonly HashSet<object> TransitRuntimeSeen = new HashSet<object>();
        private static readonly List<object> QuestScratch = new List<object>(64);
        private static readonly List<QuestStatusData> NativeQuestScratch = new List<QuestStatusData>(64);
        private static readonly List<object> QuestFingerprintScratch = new List<object>(64);
        private static readonly List<object> QuestConditionScratch = new List<object>(64);
        private static readonly HashSet<string> CompletedConditionScratch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> QuestTargetScratch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> QuestLocationScratch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<object> QuestLocationObjectScratch = new HashSet<object>();
        private static object _cachedLiveQuestCollection;
        private static float _nextLiveQuestCollectionProbe;
        private static float _nextQuestFingerprintProbe;
        private static int _lastQuestFingerprint;
        private static bool _questFingerprintInitialized;
        private const float QuestFingerprintProbeInterval = 1.00f;
        private static int _broadQuestProbeAttempts;
        private const int MaxBroadQuestProbeAttempts = 2;
        private static readonly Dictionary<Type, MethodInfo> QuestGetConditionsMethodCache = new Dictionary<Type, MethodInfo>();
        private static readonly Dictionary<Type, Dictionary<Type, MethodInfo>> QuestClosedGetConditionsMethodCache =
            new Dictionary<Type, Dictionary<Type, MethodInfo>>();
        private static readonly Dictionary<Type, object> QuestAvailableForFinishValueCache =
            new Dictionary<Type, object>();
        private static readonly ConditionalWeakTable<object, List<object>> QuestFinishConditionCache =
            new ConditionalWeakTable<object, List<object>>();
        private static readonly List<Type> RuntimeQuestConditionTypes = new List<Type>(24);
        private static bool _questMarkerBuildInitialized;
        private static int _questMarkerBuildIndex;
        private static int _questMarkerBuildActiveCount;
        private static int _questMarkerBuildMapMatchedCount;
        private static int _questMarkerBuildStartMarkerCount;
        private static bool _questMarkerPartialPublishActive;
        private const int QuestMarkersPerFrame = 6;
        private static Assembly _runtimeQuestConditionAssembly;
        private static string _currentRaidMapKey = string.Empty;
        private static readonly Dictionary<string, MonoBehaviour> ExperienceTriggers = new Dictionary<string, MonoBehaviour>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, MonoBehaviour> PlaceItemTriggers = new Dictionary<string, MonoBehaviour>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, MonoBehaviour> QuestTriggersById = new Dictionary<string, MonoBehaviour>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, List<MonoBehaviour>> QuestWorldTargetsById =
            new Dictionary<string, List<MonoBehaviour>>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<int> QuestWorldResolveScratchIds = new HashSet<int>();
        private static readonly Dictionary<string, MonoBehaviour> QuestSceneNameFallback = new Dictionary<string, MonoBehaviour>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<int> QuestFallbackIndexedTransforms = new HashSet<int>();
        private static readonly List<MonoBehaviour> TransitScenePoints = new List<MonoBehaviour>(32);
        private static readonly HashSet<int> TransitSceneObjectIds = new HashSet<int>();
        private static readonly Dictionary<int, string> StaticTransitSceneNameCache = new Dictionary<int, string>();
        private struct ResolvedTransitNameAtPosition
        {
            internal Vector3 Position;
            internal string Name;
        }
        private static readonly List<ResolvedTransitNameAtPosition> ResolvedTransitNamesByPosition =
            new List<ResolvedTransitNameAtPosition>(16);

        private static readonly Dictionary<string, List<Vector3>> QuestLootPositionsByTemplate =
            new Dictionary<string, List<Vector3>>(StringComparer.OrdinalIgnoreCase);
        private static bool _questLootIndexBuilt;
        private static bool _questLootIndexStarted;
        private static object _questLootCollection;
        private static int _questLootIndexCursor;
        private static int _questLootIndexCount;
        private static int _questLootIndexLastFrame = -1;
        private static int _questLootIndexStartAttempts;
        private static float _nextQuestLootIndexStartRetry;
        private const int MaxQuestLootIndexStartAttempts = 16;
        private const float QuestLootIndexStartRetryInterval = 0.25f;
        private const int QuestLootItemsPerSlice = 48;
        private static Type _lootCollectionType;
        private static MethodInfo _lootGetByIndexMethod;
        private static readonly object[] LootIndexInvokeArguments = new object[1];
        private static int _cachedFireModeHash = int.MinValue;

        internal static Player ArmorHudPlayer => CanRenderTacticalHudNow ? (_hideoutShootingRangeActive ? _hideoutPlayer : _raidPlayer) : null;
        internal static bool RaidActive => _raidActive;
        internal static bool HideoutShootingRangeActive => _hideoutShootingRangeActive;
        internal static IReadOnlyList<MagazineHudRecord> MagazineHudRecords => CompatibleMagazineHudRecords;
        internal static bool MagazineHudHasEquippedMagazine => _magazineHudHasEquippedMagazine;
        internal static int MagazineHudLooseAmmo => _magazineHudLooseAmmo;
        internal static bool HudSuppressedByGameUi => _hideoutShootingRangeActive ? false : _hudSuppressedByGameUi;
        internal static bool HudSuppressedByBtr => _hideoutShootingRangeActive ? false : _hudSuppressedByBtr;
        internal static bool HudSuppressed => _hideoutShootingRangeActive ? false : (_hudSuppressedByGameUi || _hudSuppressedByBtr);
        internal static BtrPassengerHudSnapshot CurrentBtrPassengerSnapshot => BtrPassengerSnapshot;

        internal static bool CanRenderTacticalHudNow
        {
            get
            {

                var frame = Time.frameCount;
                if (_tacticalHudRenderGateFrame == frame)
                    return _tacticalHudRenderGateValue;

                _tacticalHudRenderGateFrame = frame;
                _tacticalHudRenderGateValue = ComputeTacticalHudRenderGate();
                return _tacticalHudRenderGateValue;
            }
        }

        private static bool ComputeTacticalHudRenderGate()
        {
            if (_hideoutShootingRangeActive)
            {
                try
                {
                    return Snapshot.Valid && _hideoutPlayerOwner != null &&
                           _hideoutPlayer != null && _hideoutPlayer.IsYourPlayer && _hideoutPlayer.gameObject != null &&
                           _hideoutPlayer.gameObject.activeInHierarchy;
                }
                catch
                {
                    return false;
                }
            }

            if (FikaCompatibility.LocalPlayerDeadForHud || _hudSuppressedByBtr)
                return false;

            if (!_raidActive || !Snapshot.Valid || _raidWorld == null || _raidPlayer == null)
                return false;

            try
            {
                var playerObject = _raidPlayer.gameObject;
                if (!_raidPlayer.IsYourPlayer || playerObject == null || !playerObject.activeInHierarchy)
                    return false;

                var scene = playerObject.scene;
                if (!scene.IsValid() || !scene.isLoaded || GetSceneHandle(scene) != _raidSceneHandle)
                    return false;

                var currentWorld = Singleton<GameWorld>.Instance;
                if (currentWorld == null || !ReferenceEquals(currentWorld, _raidWorld))
                    return false;

                // Do not require one-shot raid-start signals after activation.
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static void NotifyCompatibilityLocalPlayerDeath()
        {
            NotifyCompatibilityLocalPlayerHudStateChanged();
        }

        internal static void NotifyCompatibilityLocalPlayerHudStateChanged()
        {
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;
        }

        internal static void SetGameWorldStartedHookAvailable(bool available)
        {
            _gameWorldStartedHookAvailable = available;
            if (!available)
            {
                _gameWorldStartedAt = -1f;
                _gameWorldStartedWorld = null;
            }
        }

        internal static void NotifyGameWorldStarted(GameWorld world)
        {
            if (world == null)
                return;

            _gameWorldStartedWorld = world;
            _gameWorldStartedAt = Time.realtimeSinceStartup;
            _postDeployReadySince = -1f;
            _tacticalHudRenderGateFrame = -1;
            Plugin.Debug("GameWorld.OnGameStarted received; tactical HUD gameplay gate armed.");
        }

        internal static void NotifyCompatibilityRuntimeSynchronized(GameWorld world)
        {
            if (world == null || !_raidActive || _raidWorld == null || !ReferenceEquals(world, _raidWorld))
                return;

            var now = Time.realtimeSinceStartup;
            try { RaidRuntimeData.TryCaptureFromWorld(world); } catch { }

            EligibleExfils.Clear();
            EligibleExfilNames.Clear();
            _eligibleExfilsResolved = false;
            _scavExfilMaskResolved = false;
            _extractMarkerCacheBuilt = false;
            CachedExtractMarkers.Clear();

            _transitMarkerControllerReference = world.TransitController;
            _transitMarkerCacheDirty = true;
            _transitMarkerCacheBuilt = false;

            _cachedLiveQuestCollection = null;
            _questMarkerCacheBuilt = false;
            _questMarkersDirty = true;
            _questEventHooksNeedResync = true;
            _nextQuestEventHookRetry = 0f;
            _nativeQuestTriggerIndexAttempts = 0;
            _nativeQuestTriggerStablePasses = 0;
            _nextNativeQuestTriggerIndexRetry = now;
            _startupQuestConvergenceUntil = Mathf.Max(_startupQuestConvergenceUntil, now + StartupQuestConvergenceSeconds);
            _nextStartupQuestRuntimeProbe = now;
            _lastStartupStartedQuestCount = -1;

            _nextMarkerRefresh = 0f;
            _nextDynamicMarkerStateRefresh = 0f;
            _nextDynamicMarkerPositionRefresh = 0f;
            Plugin.Debug("Compatibility runtime synchronization detected; compass/extract/transit/quest caches re-armed.");
        }

        internal static void NotifyCompatibilityExtractRuntimeChanged()
        {
            if (!_raidActive || _raidWorld == null)
                return;

            EligibleExfils.Clear();
            EligibleExfilNames.Clear();
            _eligibleExfilsResolved = false;
            _scavExfilMaskResolved = false;
            _extractMarkerCacheBuilt = false;
            CachedExtractMarkers.Clear();
            _nextMarkerRefresh = 0f;
            _nextDynamicMarkerStateRefresh = 0f;
        }

        internal static void NotifyCompatibilityQuestRuntimeChanged()
        {
            if (!_raidActive || _raidWorld == null)
                return;

            var now = Time.realtimeSinceStartup;
            _cachedLiveQuestCollection = null;
            _questMarkerCacheBuilt = false;
            _questMarkersDirty = true;
            _questEventHooksNeedResync = true;
            _nextQuestEventHookRetry = 0f;
            _nativeQuestTriggerIndexAttempts = 0;
            _nativeQuestTriggerStablePasses = 0;
            _nextNativeQuestTriggerIndexRetry = now;
            _startupQuestConvergenceUntil = Mathf.Max(_startupQuestConvergenceUntil, now + StartupQuestConvergenceSeconds);
            _nextStartupQuestRuntimeProbe = now;
            _lastStartupStartedQuestCount = -1;
            _nextQuestFingerprintProbe = 0f;
            _nextMarkerRefresh = 0f;
        }

        internal static void NotifyCompatibilityTransitRuntimeChanged()
        {
            if (!_raidActive || _raidWorld == null)
                return;

            _transitMarkerControllerReference = _raidWorld.TransitController;
            CachedTransitMarkers.Clear();

            if (!FikaCompatibility.AllowsTransits)
            {
                StrictTransitPointsById.Clear();
                _transitMarkerCacheBuilt = true;
                _transitMarkerCacheDirty = false;
            }
            else
            {
                _transitMarkerCacheBuilt = false;
                _transitMarkerCacheDirty = true;
            }

            _nextMarkerRefresh = 0f;
            _nextDynamicMarkerStateRefresh = 0f;
        }

        internal static void NotifyCompatibilityDynamicWorldChanged()
        {
            if (!_raidActive || _raidWorld == null)
                return;

            if (!FikaCompatibility.AllowsBtr)
                _cachedBtrRuntimeSource = null;

            _nextMarkerRefresh = 0f;
            _nextDynamicMarkerStateRefresh = 0f;
            _nextDynamicMarkerPositionRefresh = 0f;
        }

        internal static void SetAirdropLandingHookAvailable(bool available)
        {
            _airdropLandingHookAvailable = available;
            if (!available)
                CachedAirdropRuntimeSources.Clear();
        }

        internal static void NotifyAirdropLanded(object source)
        {
            if (source == null)
                return;

            for (var i = 0; i < CachedAirdropRuntimeSources.Count; i++)
            {
                if (ReferenceEquals(CachedAirdropRuntimeSources[i], source))
                    return;
            }

            CachedAirdropRuntimeSources.Add(source);

            if (!_raidActive || Plugin.CompassShowAirdrops == null || !Plugin.CompassShowAirdrops.Value)
                return;
            if (!IsRuntimeSourceAlive(source) || !TryGetPosition(source, out var position))
                return;

            AddMarker(CompassMarkerKind.Airdrop, "AIRDROP", position, true,
                CompassMarkerState.Open, source);
        }

        internal static void SetBattleUiShowHookAvailable(bool available)
        {
            _battleUiShowHookAvailable = available;
            if (!available)
                _battleUiShownAt = -1f;
        }

        internal static void NotifyBattleUiShown(object battleUiInstance)
        {
            _battleUiShownAt = Time.realtimeSinceStartup;
            _postDeployReadySince = -1f;
            _preDeployUiCandidatesResolved = false;
            _preDeployUiResolveAttempts = 0;
            _nextPreDeployUiResolveAt = 0f;
            PreDeployUiComponents.Clear();

            VanillaHudController.Bind(battleUiInstance);

            var component = battleUiInstance as Component;
            if (component != null && component.gameObject != null)
            {
                _battleUiRoot = component;
                _blockingUiCandidatesResolved = false;
                BlockingRaidUiComponents.Clear();
                BlockingRaidUiCanvasGroups.Clear();
            }

        }

        internal static void Update()
        {
            VanillaHudController.Update(Time.realtimeSinceStartup);

            if (Plugin.ImpactCueEnabled != null && !Plugin.ImpactCueEnabled.Value)
                return;

            var statusHudEnabled = Plugin.PlayerStatusHudEnabled != null && Plugin.PlayerStatusHudEnabled.Value;
            var statusPreset = Plugin.PlayerStatusHudPreset != null
                ? Plugin.PlayerStatusHudPreset.Value
                : CompactHudPreset.Default;
            var statusPresetUsesVitals = statusPreset != CompactHudPreset.TacticalGlass &&
                                         statusPreset != CompactHudPreset.CombatStrip;
            var currentWeaponHudEnabled = Plugin.CurrentWeaponHudEnabled != null && Plugin.CurrentWeaponHudEnabled.Value;
            var wantsHealthTelemetry = statusHudEnabled && statusPresetUsesVitals &&
                (Plugin.StatusShowHealth == null || Plugin.StatusShowHealth.Value);
            var wantsMetabolismTelemetry = statusHudEnabled && statusPresetUsesVitals &&
                ((Plugin.StatusShowEnergy == null || Plugin.StatusShowEnergy.Value) ||
                 (Plugin.StatusShowHydration == null || Plugin.StatusShowHydration.Value));
            var wantsStaminaTelemetry = Plugin.StaminaHudEnabled != null && Plugin.StaminaHudEnabled.Value;
            var wantsBreathTelemetry = statusHudEnabled &&
                (Plugin.StatusShowHoldBreath == null || Plugin.StatusShowHoldBreath.Value);
            var wantsMagazineHudTelemetry = Plugin.MagazineHudEnabled != null && Plugin.MagazineHudEnabled.Value;
            var wantsFastWeaponTelemetry = currentWeaponHudEnabled || (statusHudEnabled &&
                (!statusPresetUsesVitals || (Plugin.StatusShowAmmo == null || Plugin.StatusShowAmmo.Value) ||
                 (Plugin.StatusShowFireMode == null || Plugin.StatusShowFireMode.Value) ||
                 (Plugin.StatusShowGrenade == null || Plugin.StatusShowGrenade.Value) ||
                 (Plugin.StatusShowWeaponName == null || Plugin.StatusShowWeaponName.Value)));
            // Carried Ammo needs an inventory scan even when weight and grenade HUDs are hidden.
            // Skip that additional scan when the ammo counter itself is disabled.
            var wantsCarriedAmmoTelemetry = statusHudEnabled &&
                (!statusPresetUsesVitals || Plugin.StatusShowAmmo == null || Plugin.StatusShowAmmo.Value) &&
                Plugin.AmmoCounterMode != null && Plugin.AmmoCounterMode.Value == "Carried Ammo";
            // Magazine HUD loose rounds must refresh even when the Tactical HUD is off.
            var wantsMagazineLooseAmmo = wantsMagazineHudTelemetry &&
                Plugin.MagazineHudShowLooseAmmo != null && Plugin.MagazineHudShowLooseAmmo.Value;
            var wantsInventoryTelemetry = (statusHudEnabled &&
                ((Plugin.StatusShowWeight == null || Plugin.StatusShowWeight.Value) ||
                 (Plugin.StatusShowGrenade == null || Plugin.StatusShowGrenade.Value) ||
                 wantsCarriedAmmoTelemetry)) || wantsMagazineLooseAmmo;
            var wantsWeaponTelemetry = wantsFastWeaponTelemetry || wantsInventoryTelemetry || wantsMagazineHudTelemetry;
            var wantsStatus = wantsHealthTelemetry || wantsMetabolismTelemetry || wantsStaminaTelemetry || wantsBreathTelemetry || wantsWeaponTelemetry;
            var wantsCompass = Plugin.RaidCompassEnabled != null && Plugin.RaidCompassEnabled.Value;
            var wantsArmorZones = (Plugin.ArmorZonesEnabled != null && Plugin.ArmorZonesEnabled.Value) ||
                                  (Plugin.HudPositionEditMode != null && Plugin.HudPositionEditMode.Value);

            var now = Time.realtimeSinceStartup;
            if (UpdateHideoutShootingRange(
                    now,
                    wantsHealthTelemetry,
                    wantsMetabolismTelemetry,
                    wantsStaminaTelemetry,
                    wantsBreathTelemetry,
                    wantsFastWeaponTelemetry,
                    wantsInventoryTelemetry,
                    wantsMagazineHudTelemetry,
                    wantsWeaponTelemetry,
                    wantsStatus,
                    wantsCompass,
                    wantsArmorZones))
                return;

            if (!EnsureRaidReady(now))
                return;

            var player = _raidPlayer;
            if (player == null)
            {
                if (TryRestoreRaidContext(null, now, "local player reference missing after raid-ready check"))
                    player = _raidPlayer;

                if (player == null)
                {
                    if (HoldRaidContextDuringTransientLoss(now, "local player reference missing after raid-ready check"))
                        return;

                    SetRaidInactive();
                    return;
                }
            }

            if (_hudSuppressedByBtr)
            {
                // Only keep the lightweight UI suppression state alive while the
                // dedicated BTR HUD is enabled. When it is disabled there is nothing
                // to render over inventory/service UI, so avoid the per-frame probe.
                if (ShouldRefreshBtrPassengerSnapshot())
                    UpdateHudSuppression(now);
                return;
            }

            var deferredRuntimeCaptureRan = false;
            if (_runtimeRaidCapturePending && now >= _raidHeavyWorkEarliestAt)
            {
                _runtimeRaidCapturePending = false;
                if (RaidRuntimeData.ExfiltrationController == null && RaidRuntimeData.TryCaptureFromWorld(_raidWorld))
                {
                    _transitMarkerCacheDirty = true;
                    _nextMarkerRefresh = 0f;
                }
                deferredRuntimeCaptureRan = true;
            }

            if (UpdateHudSuppression(now))
                return;

            if (!wantsStatus && !wantsCompass && !wantsArmorZones)
                return;

            Snapshot.Valid = true;

            if (wantsCompass)
            {
                var currentTransitController = _raidWorld != null ? _raidWorld.TransitController : null;
                if (!ReferenceEquals(currentTransitController, _transitMarkerControllerReference))
                {
                    _transitMarkerControllerReference = currentTransitController;

                    _transitMarkerCacheDirty = true;
                    _transitMarkerCacheBuilt = false;
                    _nextMarkerRefresh = 0f;
                }
            }

            var wantsQuestMarkers = wantsCompass &&
                (Plugin.CompassShowQuests == null || Plugin.CompassShowQuests.Value);

            if (wantsQuestMarkers &&
                _nativeQuestTriggerIndexAttempts < MaxNativeQuestTriggerIndexAttempts &&
                now >= _nextNativeQuestTriggerIndexRetry)
                TryBuildNativeQuestTriggerIndex(now, false);

            if (wantsQuestMarkers && now <= _startupQuestConvergenceUntil &&
                now >= _nextStartupQuestRuntimeProbe && _markerRefreshStage == 0 && !_buildingCompassSnapshot)
            {
                _nextStartupQuestRuntimeProbe = now + StartupQuestRuntimeProbeInterval;
                if (QuestRuntimeCache.TryGetStartedQuestCount(player, out var startedQuestCount))
                {
                    var runtimeChanged = startedQuestCount != _lastStartupStartedQuestCount;
                    _lastStartupStartedQuestCount = startedQuestCount;
                    if (runtimeChanged || (startedQuestCount > 0 && !HasVisibleQuestMarkers()))
                    {
                        _cachedLiveQuestCollection = null;
                        _questMarkerCacheBuilt = false;
                        _questMarkersDirty = true;
                        _nextMarkerRefresh = 0f;
                    }
                }
            }

            var wantsSceneIndex = wantsQuestMarkers;
            if (wantsSceneIndex && !_sceneScanComplete &&
                now >= _raidActivatedAt + RaidBackgroundWarmupDelaySeconds &&
                !deferredRuntimeCaptureRan)
                CollectSceneBehaviours();

            if (wantsQuestMarkers && !_questLootIndexBuilt && !_questLootIndexStarted)
                EnsureQuestLootIndexStarted(_raidWorld);
            if (wantsQuestMarkers && _questLootIndexStarted && !_questLootIndexBuilt)
                AdvanceQuestLootIndex(_raidWorld);

            if (wantsCompass && (Plugin.CompassShowQuests == null || Plugin.CompassShowQuests.Value) &&
                !_questEventHooksAvailable && _questMarkerCacheBuilt &&
                _markerRefreshStage == 0 && !_buildingCompassSnapshot &&
                now >= _nextQuestFingerprintProbe)
                ProbeQuestMarkerFingerprint(now, player, _raidWorld);

            if (wantsCompass && (Plugin.CompassShowQuests == null || Plugin.CompassShowQuests.Value) &&
                _questEventHooksNeedResync && _markerRefreshStage == 0 && !_buildingCompassSnapshot &&
                now >= _nextQuestEventHookRetry)
            {
                if (TryAttachQuestEventHooks(player, _raidWorld, true))
                    _nextQuestEventHookRetry = 0f;
                else if (_questEventHooksNeedResync)
                    _nextQuestEventHookRetry = now + QuestEventHookRetryInterval;
            }

            var inventoryDue = wantsInventoryTelemetry && now >= _nextInventoryRefresh;
            if (inventoryDue)
                _nextInventoryRefresh = now + InventoryRefreshInterval;

            if (wantsHealthTelemetry && now >= _nextVitalRefresh)
            {
                _nextVitalRefresh = now + VitalRefreshInterval;
                RefreshHealth(player);
            }

            if (wantsMetabolismTelemetry && now >= _nextMetabolismRefresh)
            {
                _nextMetabolismRefresh = now + MetabolismRefreshInterval;
                RefreshMetabolism(player);
            }

            if (wantsStaminaTelemetry && now >= _nextStaminaRefresh)
            {
                _nextStaminaRefresh = now + StaminaRefreshInterval;
                RefreshStamina(player);
            }

            if (wantsBreathTelemetry && now >= _nextBreathRefresh)
            {
                _nextBreathRefresh = now + BreathRefreshInterval;
                RefreshHoldingBreath(player);
            }

            var fastWeaponDue = wantsFastWeaponTelemetry && now >= _nextWeaponRefresh;
            var magazineHudDue = wantsMagazineHudTelemetry && now >= _nextMagazineHudRefresh;
            if (magazineHudDue)
                _nextMagazineHudRefresh = now + MagazineHudRefreshInterval;
            if (wantsWeaponTelemetry && (inventoryDue || fastWeaponDue || magazineHudDue))
            {
                if (fastWeaponDue)
                    _nextWeaponRefresh = now + WeaponRefreshInterval;
                RefreshWeapon(player, inventoryDue, magazineHudDue, wantsMagazineHudTelemetry);
            }

            if (wantsCompass)
            {
                Snapshot.PlayerPosition = player.Transform.position;
                if (now >= _nextHeadingRefresh)
                {
                    _nextHeadingRefresh = now + HeadingRefreshInterval;
                    Snapshot.Heading = ResolveHeading(player);
                }
                RefreshDynamicCompassMarkerRuntimeState(now, player);
            }

            if (wantsCompass)
            {
                if (_markerRefreshStage == 0 && now >= _nextMarkerRefresh)
                    BeginCompassMarkerRefresh(now);

                if (_markerRefreshStage != 0)
                    AdvanceCompassMarkerRefresh();
            }
        }

        private static bool UpdateHideoutShootingRange(
            float now,
            bool wantsHealthTelemetry,
            bool wantsMetabolismTelemetry,
            bool wantsStaminaTelemetry,
            bool wantsBreathTelemetry,
            bool wantsFastWeaponTelemetry,
            bool wantsInventoryTelemetry,
            bool wantsMagazineHudTelemetry,
            bool wantsWeaponTelemetry,
            bool wantsStatus,
            bool wantsCompass,
            bool wantsArmorZones)
        {
            // Normal raids never use the Hideout player-owner path. Avoid the 0.10 s
            // reflection probe once a raid context is already active.
            if (_raidActive && !_hideoutShootingRangeActive)
                return false;

            if (!_hideoutShootingRangeActive && now < _nextHideoutShootingRangeProbe)
                return false;

            if (now >= _nextHideoutShootingRangeProbe)
            {
                _nextHideoutShootingRangeProbe = now + HideoutShootingRangeProbeInterval;
                var owner = FindHideoutPlayerOwner();
                Player player;
                var active = TryResolveHideoutShootingRangePlayer(owner, out player);
                try
                {
                    active = active && player != null && player.IsYourPlayer && player.gameObject != null &&
                             player.gameObject.activeInHierarchy;
                }
                catch
                {
                    active = false;
                    player = null;
                }

                if (!active)
                {
                    if (_hideoutShootingRangeActive)
                        LeaveHideoutShootingRange();
                    return false;
                }

                if (!_hideoutShootingRangeActive || !ReferenceEquals(_hideoutPlayer, player))
                    EnterHideoutShootingRange(owner, player, now);
                else
                    _hideoutPlayerOwner = owner;
            }

            if (!_hideoutShootingRangeActive || _hideoutPlayer == null)
                return false;

            // Hideout shooting range uses its own HUD-active context.
            _hudSuppressedByGameUi = false;
            _hudSuppressedByBtr = false;
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;
            Snapshot.Valid = true;
            Snapshot.IsScav = IsScavPlayer(_hideoutPlayer);

            if (!wantsStatus && !wantsCompass && !wantsArmorZones)
                return true;

            var inventoryDue = wantsInventoryTelemetry && now >= _nextInventoryRefresh;
            if (inventoryDue)
                _nextInventoryRefresh = now + InventoryRefreshInterval;

            if (wantsHealthTelemetry && now >= _nextVitalRefresh)
            {
                _nextVitalRefresh = now + VitalRefreshInterval;
                RefreshHealth(_hideoutPlayer);
            }

            if (wantsMetabolismTelemetry && now >= _nextMetabolismRefresh)
            {
                _nextMetabolismRefresh = now + MetabolismRefreshInterval;
                RefreshMetabolism(_hideoutPlayer);
            }

            if (wantsStaminaTelemetry && now >= _nextStaminaRefresh)
            {
                _nextStaminaRefresh = now + StaminaRefreshInterval;
                RefreshStamina(_hideoutPlayer);
            }

            if (wantsBreathTelemetry && now >= _nextBreathRefresh)
            {
                _nextBreathRefresh = now + BreathRefreshInterval;
                RefreshHoldingBreath(_hideoutPlayer);
            }

            var fastWeaponDue = wantsFastWeaponTelemetry && now >= _nextWeaponRefresh;
            var magazineHudDue = wantsMagazineHudTelemetry && now >= _nextMagazineHudRefresh;
            if (magazineHudDue)
                _nextMagazineHudRefresh = now + MagazineHudRefreshInterval;
            if (wantsWeaponTelemetry && (inventoryDue || fastWeaponDue || magazineHudDue))
            {
                if (fastWeaponDue)
                    _nextWeaponRefresh = now + WeaponRefreshInterval;
                RefreshWeapon(_hideoutPlayer, inventoryDue, magazineHudDue, wantsMagazineHudTelemetry);
            }

            if (wantsCompass)
            {
                Snapshot.PlayerPosition = _hideoutPlayer.Transform.position;
                if (now >= _nextHeadingRefresh)
                {
                    _nextHeadingRefresh = now + HeadingRefreshInterval;
                    Snapshot.Heading = ResolveHeading(_hideoutPlayer);
                }
            }

            return true;
        }

        private static object FindHideoutPlayerOwner()
        {
            try
            {
                var game = Singleton<AbstractGame>.Instance;
                if (game == null)
                    return null;

                var gameType = game.GetType();
                EnsureHideoutGameOwnerAccessor(gameType);

                if (_hideoutGameOwnerProperty != null)
                {
                    try
                    {
                        var value = _hideoutGameOwnerProperty.GetValue(game, null);
                        if (value != null)
                            return value;
                    }
                    catch
                    {
                    }
                }

                if (_hideoutGameOwnerField != null)
                {
                    try
                    {
                        var value = _hideoutGameOwnerField.GetValue(game);
                        if (value != null)
                            return value;
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }

            return null;
        }

        private static void EnsureHideoutGameOwnerAccessor(Type gameType)
        {
            if (gameType == null || ReferenceEquals(_hideoutGameOwnerAccessorType, gameType))
                return;

            _hideoutGameOwnerAccessorType = gameType;
            _hideoutGameOwnerProperty = null;
            _hideoutGameOwnerField = null;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (var type = gameType; type != null; type = type.BaseType)
            {
                if (_hideoutGameOwnerProperty == null)
                {
                    var property = type.GetProperty("PlayerOwner", flags);
                    if (property != null && property.GetIndexParameters().Length == 0)
                        _hideoutGameOwnerProperty = property;
                }

                if (_hideoutGameOwnerField == null)
                    _hideoutGameOwnerField = type.GetField("_playerOwner", flags) ?? type.GetField("PlayerOwner", flags);

                if (_hideoutGameOwnerProperty != null && _hideoutGameOwnerField != null)
                    break;
            }
        }

        private static bool TryResolveHideoutShootingRangePlayer(object owner, out Player player)
        {
            player = null;
            if (owner == null)
                return false;

            try
            {
                var ownerType = owner.GetType();
                if (ownerType == null || !string.Equals(ownerType.Name, "HideoutPlayerOwner", StringComparison.Ordinal))
                    return false;

                EnsureHideoutOwnerAccessors(ownerType);

                object inRangeValue = null;
                object playerValue = null;

                if (_hideoutInRangeProperty != null)
                {
                    try { inRangeValue = _hideoutInRangeProperty.GetValue(owner, null); }
                    catch { }
                }
                if (inRangeValue == null && _hideoutInRangeField != null)
                {
                    try { inRangeValue = _hideoutInRangeField.GetValue(owner); }
                    catch { }
                }

                if (_hideoutPlayerProperty != null)
                {
                    try { playerValue = _hideoutPlayerProperty.GetValue(owner, null); }
                    catch { }
                }
                if (playerValue == null && _hideoutPlayerField != null)
                {
                    try { playerValue = _hideoutPlayerField.GetValue(owner); }
                    catch { }
                }

                if (!(inRangeValue is bool) || !(bool)inRangeValue)
                    return false;

                player = playerValue as Player;
                return player != null;
            }
            catch
            {
                player = null;
                return false;
            }
        }

        private static void EnsureHideoutOwnerAccessors(Type ownerType)
        {
            if (ownerType == null || ReferenceEquals(_hideoutOwnerAccessorType, ownerType))
                return;

            _hideoutOwnerAccessorType = ownerType;
            _hideoutInRangeProperty = null;
            _hideoutInRangeField = null;
            _hideoutPlayerProperty = null;
            _hideoutPlayerField = null;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (var type = ownerType; type != null; type = type.BaseType)
            {
                if (_hideoutInRangeProperty == null)
                {
                    var property = type.GetProperty("InShootingRange", flags);
                    if (property != null && property.GetIndexParameters().Length == 0)
                        _hideoutInRangeProperty = property;
                }
                if (_hideoutInRangeField == null)
                    _hideoutInRangeField = type.GetField("InShootingRange", flags) ?? type.GetField("_inShootingRange", flags);

                if (_hideoutPlayerProperty == null)
                {
                    var property = type.GetProperty("Player", flags);
                    if (property != null && property.GetIndexParameters().Length == 0)
                        _hideoutPlayerProperty = property;
                }
                if (_hideoutPlayerField == null)
                    _hideoutPlayerField = type.GetField("Player", flags) ?? type.GetField("_player", flags);

                if ((_hideoutInRangeProperty != null || _hideoutInRangeField != null) &&
                    (_hideoutPlayerProperty != null || _hideoutPlayerField != null))
                    break;
            }
        }


        private static void EnterHideoutShootingRange(object owner, Player player, float now)
        {
            _hideoutShootingRangeActive = true;
            _hideoutPlayerOwner = owner;
            _hideoutPlayer = player;
            _cachedMovementContext = player != null ? ReadMember(player, "MovementContext") : null;
            _cachedPhysical = player != null ? (ReadMember(player, "Physical") ?? ReadMember(player, "physical")) : null;
            _cachedStamina = ReadMember(_cachedPhysical, "Stamina") ?? ReadMember(_cachedPhysical, "stamina");
            Snapshot.Valid = true;
            Snapshot.IsScav = IsScavPlayer(player);
            CompassMarkers.Clear();
            PendingCompassMarkers.Clear();
            MarkerKeys.Clear();
            PendingMarkerKeys.Clear();
            _markerRefreshStage = 0;
            _buildingCompassSnapshot = false;
            _hudSuppressedByGameUi = false;
            _hudSuppressedByBtr = false;
            _nextVitalRefresh = 0f;
            _nextStaminaRefresh = 0f;
            _nextBreathRefresh = 0f;
            _nextMetabolismRefresh = 0f;
            _nextWeaponRefresh = 0f;
            _nextHeadingRefresh = 0f;
            _nextInventoryRefresh = 0f;
            _nextMagazineHudRefresh = 0f;
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;

            if (!_hideoutShootingRangeLogged)
            {
                _hideoutShootingRangeLogged = true;
                Plugin.Debug("ImpactCue Hideout shooting range detected; HUD telemetry enabled.");
            }
        }

        private static void LeaveHideoutShootingRange()
        {
            _hideoutShootingRangeActive = false;
            _hideoutPlayerOwner = null;
            _hideoutPlayer = null;
            _cachedMovementContext = null;
            _cachedPhysical = null;
            _cachedStamina = null;
            Snapshot.Valid = false;
            Snapshot.HoldingBreath = false;
            Snapshot.OxygenCurrent = 0f;
            Snapshot.OxygenMaximum = 100f;
            MagazineCandidates.Clear();
            CompatibleMagazineCandidates.Clear();
            CompatibleMagazineHudRecords.Clear();
            _magazineHudUnderbarrelActive = false;
            _cachedMagazineInventoryController = null;
            _cachedWeapon = null;
            _cachedMagazineSlot = null;
            _cachedAmmoSource = null;
            _cachedCurrentWeaponHudItem = null;
            _lastKnownMagazineCapacity = 0;
            ClearWeaponSnapshot(false);
            CompassMarkers.Clear();
            PendingCompassMarkers.Clear();
            MarkerKeys.Clear();
            PendingMarkerKeys.Clear();
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;
            Plugin.Debug("ImpactCue Hideout shooting range exited; HUD returned to normal gating.");
        }

        internal static void Reset()
        {
            LowAmmoWarningManager.ResetObservation();
            ImpactGui.ResetRaidLocationBanner();
            ResetRaidLocationBannerSummary();
            MagazineCandidates.Clear();
            CompatibleMagazineCandidates.Clear();
            CompatibleMagazineHudRecords.Clear();
            _magazineHudUnderbarrelActive = false;
            ReachableMagazineMethods.Clear();
            _cachedMagazineInventoryController = null;
            // No raid-local ammo identities or rendered HUD numbers may survive
            // into the next player/scene context.
            NormalizedCaliberCache.Clear();
            InventorySummaryItems.Clear();
            AmmoScanSeenIds.Clear();
            AmmoScanSeenObjects.Clear();
            HudNumericTextCache.ResetForRaidTransition();
            VanillaHudController.Reset();
            DetachExtractStatusHooks();
            DetachQuestEventHooks();
            FactionIconResolver.EndRaid();
            Snapshot.Valid = false;
            Snapshot.IsScav = false;
            Snapshot.WeaponValid = false;
            Snapshot.HealthCurrent = 0f;
            Snapshot.HealthMaximum = 0f;
            Snapshot.EnergyCurrent = 0f;
            Snapshot.EnergyMaximum = 100f;
            Snapshot.HydrationCurrent = 0f;
            Snapshot.HydrationMaximum = 100f;
            Snapshot.StaminaCurrent = 0f;
            Snapshot.StaminaMaximum = 100f;
            Snapshot.HoldingBreath = false;
            Snapshot.OxygenCurrent = 0f;
            Snapshot.OxygenMaximum = 100f;
            Snapshot.WeightKg = 0f;
            Snapshot.MagazineAmmo = 0;
            Snapshot.MagazineCapacity = 0;
            Snapshot.ChamberAmmo = 0;
            Snapshot.ReserveAmmo = 0;
            _magazineHudLooseAmmo = 0;
            _magazineHudHasEquippedMagazine = false;
            Snapshot.GrenadeCount = 0;
            Snapshot.GrenadeLabel = string.Empty;
            Snapshot.GrenadeIconKind = GrenadeHudIconKind.Frag;
            Snapshot.WeaponName = string.Empty;
            Snapshot.CurrentHeldItemName = string.Empty;
            Snapshot.CurrentHeldItemTemplateId = string.Empty;
            Snapshot.AmmoLabel = string.Empty;
            Snapshot.FireMode = string.Empty;
            CompassMarkers.Clear();
            PendingCompassMarkers.Clear();
            MarkerKeys.Clear();
            PendingMarkerKeys.Clear();
            CachedExtractMarkers.Clear();
            CachedTransitMarkers.Clear();
            CachedQuestMarkers.Clear();
            _extractMarkerCacheBuilt = false;
            _transitMarkerCacheBuilt = false;
            _questMarkerCacheBuilt = false;
            _questMarkersDirty = true;
            _transitMarkerCacheDirty = true;
            _transitMarkerControllerReference = null;
            StrictTransitPointsById.Clear();
            _buildingCompassSnapshot = false;
            _markerRefreshStage = 0;
            TransitResolvedNameCache.Clear();
            ResolvedTransitNamesByPosition.Clear();
            ExfilPointsScratch.Clear();
            TransitNearbyExfilScratch.Clear();
            TransitPointsScratch.Clear();
            TransitRuntimeSeen.Clear();
            QuestScratch.Clear();
            NativeQuestScratch.Clear();
            QuestFingerprintScratch.Clear();
            QuestConditionScratch.Clear();
            _questMarkerBuildInitialized = false;
            _questMarkerBuildIndex = 0;
            _questMarkerBuildActiveCount = 0;
            _questMarkerBuildMapMatchedCount = 0;
            _questMarkerBuildStartMarkerCount = 0;
            _questMarkerPartialPublishActive = false;
            CompletedConditionScratch.Clear();
            QuestTargetScratch.Clear();
            QuestLocationScratch.Clear();
            _cachedLiveQuestCollection = null;
            _nextLiveQuestCollectionProbe = 0f;
            _nextQuestFingerprintProbe = 0f;
            _lastQuestFingerprint = 0;
            _questFingerprintInitialized = false;
            _broadQuestProbeAttempts = 0;
            _currentRaidMapKey = string.Empty;
            ExperienceTriggers.Clear();
            PlaceItemTriggers.Clear();
            QuestTriggersById.Clear();
            QuestWorldTargetsById.Clear();
            _nativeQuestTriggerIndexAttempts = 0;
            _nativeQuestTriggerStablePasses = 0;
            _nextNativeQuestTriggerIndexRetry = 0f;
            NativeQuestTriggerInstanceIds.Clear();
            _startupQuestConvergenceUntil = 0f;
            _nextStartupQuestRuntimeProbe = 0f;
            _lastStartupStartedQuestCount = -1;
            QuestWorldResolveScratchIds.Clear();
            QuestSceneNameFallback.Clear();
            QuestFallbackIndexedTransforms.Clear();
            TransitScenePoints.Clear();
            TransitSceneObjectIds.Clear();
            StaticTransitSceneNameCache.Clear();
            QuestLootPositionsByTemplate.Clear();
            _questLootIndexBuilt = false;
            _questLootIndexStarted = false;
            _questLootCollection = null;
            _questLootIndexCursor = 0;
            _questLootIndexCount = 0;
            _questLootIndexLastFrame = -1;
            _questLootIndexStartAttempts = 0;
            _nextQuestLootIndexStartRetry = 0f;
            _lootCollectionType = null;
            _lootGetByIndexMethod = null;
            LootIndexInvokeArguments[0] = null;
            _cachedFireModeHash = int.MinValue;
            EligibleExfils.Clear();
            EligibleExfilNames.Clear();
            _eligibleExfilsResolved = false;
            _scavExfilMaskResolved = false;
            _scavExfilMask = 0;
            _hudSuppressedByGameUi = false;
            _hudSuppressedByBtr = false;
            _hideoutShootingRangeActive = false;
            _hideoutPlayerOwner = null;
            _hideoutPlayer = null;
            _nextHideoutShootingRangeProbe = 0f;
            _hideoutShootingRangeLogged = false;
            _localBtrStateInitialized = false;
            _lastLocalBtrState = EPlayerBtrState.Outside;
            _btrOutsideSafetyConfirmations = 0;
            ResetBtrPassengerSnapshot();
            _btrTransitionGraceUntil = 0f;
            _nextBtrExitRecoveryProbe = 0f;
            _nextBtrStateSafetyProbe = 0f;
            _nextBlockingUiProbe = 0f;
            _nextBlockingUiCandidateRetry = 0f;
            _battleUiRoot = null;
            _blockingUiCandidatesResolved = false;
            BlockingRaidUiComponents.Clear();
            BlockingRaidUiCanvasGroups.Clear();
            BlockingRaidUiScratch.Clear();
            _preDeployUiCandidatesResolved = false;
            _preDeployUiResolveAttempts = 0;
            _nextPreDeployUiResolveAt = 0f;
            PreDeployUiComponents.Clear();
            PreDeployUiScratch.Clear();
            _battleUiType = null;
            _nextBattleUiRootProbe = 0f;
            _cachedWeapon = null;
            _cachedMagazineSlot = null;
            _cachedAmmoSource = null;
            _lastKnownMagazineCapacity = 0;
            _cachedHandsItem = null;
            _cachedCurrentWeaponHudItem = null;
            _cachedMovementContext = null;
            _cachedPhysical = null;
            _cachedStamina = null;
            _raidPlayer = null;
            _raidWorld = null;
            RaidRuntimeData.Reset();
            CombatIntrospection.ResetLocalPlayerCache();
            _raidActive = false;
            _raidPlayerTemporarilyInactive = false;
            _raidContextLossSince = -1f;
            _raidSceneHandle = int.MinValue;
            _raidReadyCandidateSince = -1f;
            _raidActivatedAt = -1f;
            _battleUiShownAt = -1f;
            _postDeployReadySince = -1f;
            _gameWorldStartedAt = -1f;
            _gameWorldStartedWorld = null;
            _raidActivatedWithBattleUiSignal = false;
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;
            _cachedSceneHandle = int.MinValue;
            _cachedRaidSceneSignature = 0;
            _sceneScanComplete = false;
            _sceneScanLastFrame = -1;
            SceneScanRoots.Clear();
            SceneRootScratch.Clear();
            SceneScanStack.Clear();
            SceneScanComponents.Clear();
            SceneBehaviours.Clear();
            _nextRaidProbe = 0f;
            _nextVitalRefresh = 0f;
            _nextStaminaRefresh = 0f;
            _nextBreathRefresh = 0f;
            _nextMetabolismRefresh = 0f;
            _nextWeaponRefresh = 0f;
            _nextHeadingRefresh = 0f;
            _nextInventoryRefresh = 0f;
            _nextMagazineHudRefresh = 0f;
            _nextMarkerRefresh = 0f;
            _nextDynamicMarkerStateRefresh = 0f;
            _nextDynamicMarkerPositionRefresh = 0f;
            _dynamicMarkerStateCycleActive = false;
            _dynamicMarkerStateCursor = 0;
            _cachedBtrRuntimeSource = null;
            CachedAirdropRuntimeSources.Clear();
            _raidHeavyWorkEarliestAt = 0f;
            _runtimeRaidCapturePending = false;
        }

        private static bool EnsureRaidReady(float now)
        {
            if (_raidActive)
            {
                if (_raidPlayer == null || _raidWorld == null)
                {
                    if (TryRestoreRaidContext(_raidPlayer, now, "active raid references missing"))
                    {
                        ClearRaidContextLossGrace();
                        return true;
                    }

                    if (HoldRaidContextDuringTransientLoss(now, "active raid references missing"))
                        return false;

                    SetRaidInactive();
                    return false;
                }

                // Use low-frequency BTR state polling as a lifecycle-hook fallback.
                if (!_btrPassengerLifecycleHooksAvailable || now >= _nextBtrStateSafetyProbe)
                {
                    _nextBtrStateSafetyProbe = now + BtrStateSafetyProbeInterval;
                    UpdateLocalBtrHudState(_raidPlayer);
                }
                var btrTransition = _hudSuppressedByBtr || now <= _btrTransitionGraceUntil;

                // Retry the local-player rebind briefly after BTR exit.
                if (btrTransition && !_hudSuppressedByBtr && now >= _nextBtrExitRecoveryProbe)
                {
                    _nextBtrExitRecoveryProbe = now + BtrExitRecoveryProbeInterval;
                    TryRestoreRaidContext(_raidPlayer, now, "BTR exit recovery probe");
                }

                if (!_raidPlayer.IsYourPlayer || _raidPlayer.gameObject == null)
                {
                    if (btrTransition)
                    {
                        _tacticalHudRenderGateFrame = -1;
                        _tacticalHudRenderGateValue = false;
                        return false;
                    }

                    if (TryRestoreRaidContext(_raidPlayer, now, "local player ownership/object reference changed"))
                    {
                        ClearRaidContextLossGrace();
                        return true;
                    }

                    if (HoldRaidContextDuringTransientLoss(now, "local player ownership/object reference changed"))
                        return false;

                    SetRaidInactive();
                    return false;
                }

                GameWorld currentWorld = null;
                try { currentWorld = Singleton<GameWorld>.Instance; }
                catch { currentWorld = null; }

                if (currentWorld == null || !ReferenceEquals(currentWorld, _raidWorld))
                {
                    if (btrTransition)
                    {
                        _tacticalHudRenderGateFrame = -1;
                        _tacticalHudRenderGateValue = false;
                        return false;
                    }

                    if (TryRestoreRaidContext(_raidPlayer, now, "GameWorld reference changed"))
                    {
                        ClearRaidContextLossGrace();
                        return true;
                    }

                    if (HoldRaidContextDuringTransientLoss(now, "GameWorld reference changed"))
                        return false;

                    SetRaidInactive();
                    return false;
                }

                var playerScene = _raidPlayer.gameObject.scene;
                if (!playerScene.IsValid() || !playerScene.isLoaded || IsNonRaidScene(playerScene.name))
                {
                    if (btrTransition)
                    {
                        _tacticalHudRenderGateFrame = -1;
                        _tacticalHudRenderGateValue = false;
                        return false;
                    }

                    if (playerScene.IsValid() && IsNonRaidScene(playerScene.name))
                    {
                        SetRaidInactive();
                        return false;
                    }

                    if (TryRestoreRaidContext(_raidPlayer, now, "local player scene temporarily unavailable"))
                    {
                        ClearRaidContextLossGrace();
                        return true;
                    }

                    if (HoldRaidContextDuringTransientLoss(now, "local player scene temporarily unavailable"))
                        return false;

                    SetRaidInactive();
                    return false;
                }

                if (GetSceneHandle(playerScene) != _raidSceneHandle)
                {
                    if (btrTransition)
                    {
                        // Ignore transient scene mismatches while the player is inside the BTR.
                        _tacticalHudRenderGateFrame = -1;
                        _tacticalHudRenderGateValue = false;
                        return false;
                    }

                    if (TryRestoreRaidContext(_raidPlayer, now, "local player raid scene handle changed"))
                    {
                        ClearRaidContextLossGrace();
                        return true;
                    }

                    if (HoldRaidContextDuringTransientLoss(now, "local player raid scene handle changed"))
                        return false;

                    SetRaidInactive();
                    return false;
                }

                if (!_raidPlayer.gameObject.activeInHierarchy)
                {
                    _raidPlayerTemporarilyInactive = true;
                    _tacticalHudRenderGateFrame = -1;
                    _tacticalHudRenderGateValue = false;
                    return false;
                }

                if (_raidPlayerTemporarilyInactive)
                {
                    _raidPlayerTemporarilyInactive = false;
                    ForceImmediateTelemetryRefresh();
                    _nextBlockingUiProbe = 0f;
                    _nextDynamicMarkerStateRefresh = 0f;
                    _nextDynamicMarkerPositionRefresh = 0f;
                    _tacticalHudRenderGateFrame = -1;
                    _tacticalHudRenderGateValue = false;
                    Plugin.Debug("Tactical HUD resumed after temporary local-player deactivation.");
                }

                ClearRaidContextLossGrace();
                return true;
            }

            if (now < _nextRaidProbe)
                return false;

            _nextRaidProbe = now + RaidProbeInterval;

            GameWorld world = null;
            try { world = Singleton<GameWorld>.Instance; }
            catch { world = null; }
            if (world == null)
            {
                _raidReadyCandidateSince = -1f;
                return false;
            }

            var player = ReadMember(world, "MainPlayer") as Player ??
                         ReadMember(world, "Player") as Player ??
                         ReadMember(world, "LocalPlayer") as Player;
            if (player != null && player.IsYourPlayer)
                CombatIntrospection.CacheLocalPlayer(player);

            if (player == null || !player.IsYourPlayer || player.Profile == null ||
                player.ActiveHealthController == null || player.HandsController == null ||
                player.gameObject == null || !player.gameObject.activeInHierarchy)
            {
                _raidReadyCandidateSince = -1f;
                return false;
            }

            var scene = player.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded || IsNonRaidScene(scene.name))
            {
                _raidReadyCandidateSince = -1f;
                return false;
            }

            var sceneHandle = GetSceneHandle(scene);
            if (_raidSceneHandle != sceneHandle)
            {
                _raidSceneHandle = sceneHandle;
                _raidReadyCandidateSince = now;
                return false;
            }

            if (_raidReadyCandidateSince < 0f)
            {
                _raidReadyCandidateSince = now;
                return false;
            }

            if (now - _raidReadyCandidateSince < RaidReadyStabilizeSeconds)
                return false;

            var battleUiSignalReady = false;
            if (_gameWorldStartedHookAvailable)
            {
                if (_gameWorldStartedAt < 0f || _gameWorldStartedWorld == null ||
                    !ReferenceEquals(_gameWorldStartedWorld, world) ||
                    now < _gameWorldStartedAt + PostGameWorldStartedHudGuardSeconds)
                    return false;

                battleUiSignalReady = _battleUiShownAt >= 0f;
            }
            else if (_battleUiShowHookAvailable)
            {

                var signalAge = _battleUiShownAt >= 0f ? now - _battleUiShownAt : float.MaxValue;
                var hasCurrentRaidBattleUiSignal = _battleUiShownAt >= 0f &&
                                                    signalAge >= BattleUiPostShowGuardSeconds;

                if (hasCurrentRaidBattleUiSignal)
                {
                    if (!IsPostDeployPlayerViewReady(now))
                        return false;

                    battleUiSignalReady = true;
                }
                else
                {

                    _postDeployReadySince = -1f;
                    return false;
                }
            }
            else
            {
                if (!_missingRaidStartHooksWarningLogged)
                {
                    _missingRaidStartHooksWarningLogged = true;
                    Plugin.Log?.LogWarning("ImpactCue: no reliable raid-start hook is available; tactical HUD stays hidden to avoid loading-screen HUD flashes.");
                }
                return false;
            }

            _raidWorld = world;
            _raidPlayer = player;
            RaidRuntimeData.ResetForNewRaid(GetSceneHandle(scene));
            _runtimeRaidCapturePending = true;
            _cachedMovementContext = ReadMember(player, "MovementContext");
            _cachedPhysical = ReadMember(player, "Physical") ?? ReadMember(player, "physical");
            _cachedStamina = ReadMember(_cachedPhysical, "Stamina") ?? ReadMember(_cachedPhysical, "stamina");
            _raidActive = true;
            _raidPlayerTemporarilyInactive = false;
            _raidContextLossSince = -1f;
            InitializeLocalBtrHudState(player);
            _raidActivatedAt = now;
            _raidActivatedWithBattleUiSignal = battleUiSignalReady;
            Snapshot.Valid = true;
            Snapshot.IsScav = IsScavPlayer(player);
            _raidHeavyWorkEarliestAt = now + RaidHeavyWorkGraceSeconds;
            FactionIconResolver.BeginRaid(_raidHeavyWorkEarliestAt + 2.0f);
            Snapshot.GrenadeCount = 0;
            Snapshot.GrenadeLabel = string.Empty;
            Snapshot.GrenadeIconKind = GrenadeHudIconKind.Frag;
            _currentRaidMapKey = ResolveCurrentRaidMapKey(world, player, scene.name);
            ImpactGui.BeginRaidLocationBanner(_currentRaidMapKey, scene.name, GetSceneHandle(scene));
            _cachedLiveQuestCollection = null;
            _nextLiveQuestCollectionProbe = 0f;
            _nextQuestFingerprintProbe = 0f;
            _lastQuestFingerprint = 0;
            _questFingerprintInitialized = false;
            _broadQuestProbeAttempts = 0;
            Plugin.Debug("Tactical HUD raid map: " + (string.IsNullOrWhiteSpace(_currentRaidMapKey) ? scene.name : _currentRaidMapKey));
            _nextVitalRefresh = 0f;
            _nextStaminaRefresh = 0f;
            _nextMetabolismRefresh = 0f;
            _nextWeaponRefresh = 0f;
            _nextHeadingRefresh = 0f;
            _nextInventoryRefresh = 0f;
            _nextMagazineHudRefresh = 0f;
            CachedExtractMarkers.Clear();
            CachedTransitMarkers.Clear();
            CachedQuestMarkers.Clear();
            _extractMarkerCacheBuilt = false;
            _transitMarkerCacheBuilt = false;
            _questMarkerCacheBuilt = false;
            _questMarkersDirty = true;
            _transitMarkerCacheDirty = true;
            _transitMarkerControllerReference = world.TransitController;
            TryAttachQuestEventHooks(player, world, false);

            _nextMarkerRefresh = 0f;
            _nextDynamicMarkerStateRefresh = 0f;
            _nextDynamicMarkerPositionRefresh = 0f;
            _dynamicMarkerStateCycleActive = false;
            _dynamicMarkerStateCursor = 0;
            _cachedBtrRuntimeSource = null;
            CachedAirdropRuntimeSources.Clear();
            TransitResolvedNameCache.Clear();
            ResolvedTransitNamesByPosition.Clear();
            _cachedSceneHandle = int.MinValue;
            _cachedRaidSceneSignature = 0;
            _sceneScanComplete = false;
            _sceneScanLastFrame = -1;
            SceneScanRoots.Clear();
            SceneRootScratch.Clear();
            SceneScanStack.Clear();
            SceneScanComponents.Clear();

            QuestTriggersById.Clear();
            QuestWorldTargetsById.Clear();
            QuestWorldResolveScratchIds.Clear();
            _nativeQuestTriggerIndexAttempts = 0;
            _nativeQuestTriggerStablePasses = 0;
            _nextNativeQuestTriggerIndexRetry = 0f;
            NativeQuestTriggerInstanceIds.Clear();
            _startupQuestConvergenceUntil = 0f;
            _nextStartupQuestRuntimeProbe = 0f;
            _lastStartupStartedQuestCount = -1;
            QuestLootPositionsByTemplate.Clear();
            _questLootIndexBuilt = false;
            _questLootIndexStarted = false;
            _questLootCollection = null;
            _questLootIndexCursor = 0;
            _questLootIndexCount = 0;
            _questLootIndexLastFrame = -1;
            _questLootIndexStartAttempts = 0;
            _nextQuestLootIndexStartRetry = 0f;

            _startupQuestConvergenceUntil = now + StartupQuestConvergenceSeconds;
            _nextStartupQuestRuntimeProbe = now;
            _lastStartupStartedQuestCount = -1;
            TryBuildNativeQuestTriggerIndex(now, true);
            EnsureQuestLootIndexStarted(world);

            Plugin.Debug("Tactical HUD activated after raid world/player stabilization.");
            return true;
        }

        private static bool IsPostDeployPlayerViewReady(float now)
        {

            if (!_preDeployUiCandidatesResolved ||
                (PreDeployUiComponents.Count == 0 &&
                 _preDeployUiResolveAttempts < PreDeployUiMaxResolveAttempts &&
                 now >= _nextPreDeployUiResolveAt))
            {
                ResolvePreDeployUiComponents(now);
            }

            if (IsPreDeployUiVisible())
            {
                _postDeployReadySince = -1f;
                return false;
            }

            var knownCountdown = PreDeployUiComponents.Count > 0;
            if (!knownCountdown)
            {
                var signalAge = _battleUiShownAt >= 0f ? now - _battleUiShownAt : 0f;
                if (signalAge < BattleUiUnknownCountdownFallbackSeconds)
                {
                    _postDeployReadySince = -1f;
                    return false;
                }
            }

            if (_postDeployReadySince < 0f)
            {
                _postDeployReadySince = now;
                return false;
            }

            return now - _postDeployReadySince >= PostDeployVisualGuardSeconds;
        }

        private static void ResolvePreDeployUiComponents(float now)
        {
            _preDeployUiCandidatesResolved = true;
            _preDeployUiResolveAttempts++;
            _nextPreDeployUiResolveAt = now + PreDeployUiResolveRetryInterval;
            PreDeployUiComponents.Clear();

            if (_battleUiRoot == null || _battleUiRoot.gameObject == null)
                return;

            try
            {
                PreDeployUiScratch.Clear();
                var foundPreDeploy = _battleUiRoot.GetComponentsInChildren<MonoBehaviour>(true);
                if (foundPreDeploy != null)
                {
                    for (var idx = 0; idx < foundPreDeploy.Length; idx++)
                    {
                        if (foundPreDeploy[idx] != null)
                            PreDeployUiScratch.Add(foundPreDeploy[idx]);
                    }
                }
            }
            catch
            {
                PreDeployUiScratch.Clear();
                return;
            }

            for (var i = 0; i < PreDeployUiScratch.Count; i++)
            {
                var component = PreDeployUiScratch[i];
                if (component == null || component.gameObject == null)
                    continue;

                var typeName = component.GetType().Name ?? string.Empty;
                var objectName = component.gameObject.name ?? string.Empty;
                if (LooksLikePreDeployCountdown(typeName) || LooksLikePreDeployCountdown(objectName) ||
                    LooksLikePreDeployCountdownText(TryReadUiText(component)))
                {
                    if (!PreDeployUiComponents.Contains(component))
                        PreDeployUiComponents.Add(component);
                }
            }

            PreDeployUiScratch.Clear();
            Plugin.Debug("Pre-deploy HUD blockers resolved: " + PreDeployUiComponents.Count);
        }

        private static bool IsPreDeployUiVisible()
        {
            for (var i = PreDeployUiComponents.Count - 1; i >= 0; i--)
            {
                var component = PreDeployUiComponents[i];
                if (component == null || component.gameObject == null)
                {
                    PreDeployUiComponents.RemoveAt(i);
                    continue;
                }

                if (!component.gameObject.activeInHierarchy)
                    continue;
                if (component is Behaviour behaviour && !behaviour.enabled)
                    continue;
                if (IsHiddenByCanvasGroup(component.transform))
                    continue;

                return true;
            }

            return false;
        }

        private static bool IsHiddenByCanvasGroup(Transform transform)
        {

            for (var current = transform; current != null; current = current.parent)
            {
                var canvasGroup = current.GetComponent<CanvasGroup>();
                if (canvasGroup != null && canvasGroup.alpha <= 0.01f)
                    return true;
            }

            return false;
        }

        private static bool LooksLikePreDeployCountdown(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            var text = value.Replace("_", string.Empty).Replace("-", string.Empty).Replace(" ", string.Empty);
            return text.IndexOf("countdown", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("predeploy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("deployment", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("deploytimer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("deployscreen", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("raidstart", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("startcount", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("spawncount", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool LooksLikePreDeployCountdownText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            return value.IndexOf("deploy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf("deployment", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf("raid starts", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf("starting raid", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf("get ready", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf("出撃", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string TryReadUiText(Component component)
        {
            if (component == null)
                return string.Empty;

            var typeName = component.GetType().Name ?? string.Empty;
            if (typeName.IndexOf("Text", StringComparison.OrdinalIgnoreCase) < 0 &&
                typeName.IndexOf("Label", StringComparison.OrdinalIgnoreCase) < 0)
                return string.Empty;

            try
            {
                return ReadMember(component, "text") as string ??
                       ReadMember(component, "Text") as string ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void TryCacheBattleUiRoot()
        {
            if (_battleUiRoot != null && _battleUiRoot.gameObject != null)
                return;

            if (_battleUiShowHookAvailable)
                return;

            var now = Time.realtimeSinceStartup;
            if (now < _nextBattleUiRootProbe)
                return;
            _nextBattleUiRootProbe = now + BattleUiRootProbeInterval;

            try
            {
                if (_battleUiType == null)
                    _battleUiType = typeof(GameWorld).Assembly.GetType("EFT.UI.EftBattleUIScreen", false);
                if (_battleUiType == null)
                    return;

                var screens = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.From(_battleUiType));
                for (var i = 0; i < screens.Length; i++)
                {
                    var component = screens[i] != null ? screens[i].TryCast<Component>() : null;
                    if (component == null || component.gameObject == null || !component.gameObject.activeInHierarchy)
                        continue;

                    _battleUiRoot = component;
                    _blockingUiCandidatesResolved = false;
                    BlockingRaidUiComponents.Clear();
                    BlockingRaidUiCanvasGroups.Clear();
                    return;
                }
            }
            catch
            {
                _battleUiRoot = null;
            }
        }

        internal static void SetBtrPassengerLifecycleHookAvailable(bool available)
        {
            _btrPassengerLifecycleHooksAvailable = available;
            _nextBtrStateSafetyProbe = 0f;
        }

        internal static void NotifyLocalBtrPassengerAttached(Player player, BTRSide side, int placeId)
        {
            if (player == null || !player.IsYourPlayer)
                return;

            var passengerHudEnabled = ShouldRefreshBtrPassengerSnapshot();
            if (passengerHudEnabled)
                CacheLocalBtrPassenger(side, placeId);
            else
                ResetBtrPassengerSnapshot();

            _hudSuppressedByBtr = true;
            _localBtrStateInitialized = true;
            _lastLocalBtrState = ReadLocalBtrState(player);
            var now = Time.realtimeSinceStartup;
            _btrTransitionGraceUntil = now + BtrTransitionGraceSeconds;
            _nextBtrExitRecoveryProbe = 0f;
            _nextBtrStateSafetyProbe = now + BtrStateSafetyProbeInterval;
            _btrOutsideSafetyConfirmations = 0;
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;

            if (_raidPlayer == null || !ReferenceEquals(_raidPlayer, player))
                _raidPlayer = player;

            if (passengerHudEnabled)
                RefreshBtrPassengerSnapshot(player);

            Plugin.Debug("ImpactCue BTR passenger attached; persistent HUD render gate suspended.");
        }

        internal static void NotifyLocalBtrPassengerDetached(Player player)
        {
            if (player == null || !player.IsYourPlayer)
                return;

            _btrOutsideSafetyConfirmations = 0;
            ResetBtrPassengerSnapshot();
            RecoverHudAfterBtrExit(player);
            _nextBtrStateSafetyProbe = Time.realtimeSinceStartup + BtrStateSafetyProbeInterval;
            Plugin.Debug("ImpactCue BTR passenger detached; persistent HUD render gate re-armed.");
        }

        private static bool ShouldRefreshBtrPassengerSnapshot()
        {
            return Plugin.ImpactCueEnabled != null && Plugin.ImpactCueEnabled.Value &&
                   Plugin.BtrPassengerHudEnabled != null && Plugin.BtrPassengerHudEnabled.Value;
        }

        private static void CacheLocalBtrPassenger(BTRSide side, int placeId)
        {
            _localBtrSide = side;
            _localBtrView = side != null ? side.BtrView : null;
            _localBtrPlaceId = placeId >= 0 && placeId < 2 ? placeId : -1;
            _localBtrSideId = -1;

            if (_localBtrView == null || side == null)
                return;

            try
            {
                _localBtrSideId = _localBtrView.GetSideId(side);
            }
            catch
            {
                _localBtrSideId = -1;
            }
        }

        private static void TryRecoverLocalBtrPassenger(Player player)
        {
            if (_localBtrSide != null && _localBtrView != null && _localBtrPlaceId >= 0)
                return;
            if (player == null)
                return;

            try
            {
                var side = player.BtrInteractionSide;
                if (side == null)
                    return;

                byte placeId;
                if (!side.TryGetCachedPlace(out placeId))
                    return;

                CacheLocalBtrPassenger(side, placeId);
            }
            catch
            {
            }
        }

        private static void RefreshBtrPassengerSnapshot(Player player)
        {
            var playerState = ReadLocalBtrState(player);
            if (playerState == EPlayerBtrState.Outside)
            {
                ResetBtrPassengerSnapshot();
                return;
            }

            TryRecoverLocalBtrPassenger(player);

            var side = _localBtrSide;
            var view = _localBtrView;
            if (side == null || view == null || _localBtrSideId < 0 || _localBtrPlaceId < 0)
            {
                BtrPassengerSnapshot.Valid = false;
                BtrPassengerSnapshot.PlayerState = playerState;
                return;
            }

            try
            {
                var left = view.GetBtrSide(0)?.SideInfo();
                var right = view.GetBtrSide(1)?.SideInfo();
                if (left == null || left.Length < 2 || right == null || right.Length < 2)
                {
                    BtrPassengerSnapshot.Valid = false;
                    BtrPassengerSnapshot.PlayerState = playerState;
                    return;
                }

                BtrPassengerSnapshot.Valid = true;
                BtrPassengerSnapshot.PlayerState = playerState;
                BtrPassengerSnapshot.SideId = _localBtrSideId;
                BtrPassengerSnapshot.PlaceId = _localBtrPlaceId;
                BtrPassengerSnapshot.LeftSeat0Occupied = !left[0];
                BtrPassengerSnapshot.LeftSeat1Occupied = !left[1];
                BtrPassengerSnapshot.RightSeat0Occupied = !right[0];
                BtrPassengerSnapshot.RightSeat1Occupied = !right[1];

                // The local AddPassenger hook is authoritative for our own seat.
                // SideInfo() is server-synchronized and can lag by one update during entry,
                // so force the local seat occupied to avoid transient 0/4 or a blank self seat.
                if (_localBtrSideId == 0)
                {
                    if (_localBtrPlaceId == 0) BtrPassengerSnapshot.LeftSeat0Occupied = true;
                    else if (_localBtrPlaceId == 1) BtrPassengerSnapshot.LeftSeat1Occupied = true;
                }
                else if (_localBtrSideId == 1)
                {
                    if (_localBtrPlaceId == 0) BtrPassengerSnapshot.RightSeat0Occupied = true;
                    else if (_localBtrPlaceId == 1) BtrPassengerSnapshot.RightSeat1Occupied = true;
                }

                BtrPassengerSnapshot.PassengerCount =
                    (BtrPassengerSnapshot.LeftSeat0Occupied ? 1 : 0) +
                    (BtrPassengerSnapshot.LeftSeat1Occupied ? 1 : 0) +
                    (BtrPassengerSnapshot.RightSeat0Occupied ? 1 : 0) +
                    (BtrPassengerSnapshot.RightSeat1Occupied ? 1 : 0);
                BtrPassengerSnapshot.VehicleState = view.BtrState;
                BtrPassengerSnapshot.RouteState = view.RouteState;
                BtrPassengerSnapshot.MoveDirection = view.VehicleMoveDirection;
                BtrPassengerSnapshot.CurrentSpeed = Mathf.Max(0f, view.CurrentSpeed);
                BtrPassengerSnapshot.MoveSpeed = Mathf.Max(0f, view.MoveSpeed);
                BtrPassengerSnapshot.TimeToEndPause = Math.Max(0, view.TimeToEndPause);
                BtrPassengerSnapshot.LastUpdatedRealtime = Time.realtimeSinceStartup;
            }
            catch (Exception ex)
            {
                BtrPassengerSnapshot.Valid = false;
                BtrPassengerSnapshot.PlayerState = playerState;
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("ImpactCue BTR passenger snapshot refresh failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void ResetBtrPassengerSnapshot()
        {
            _localBtrSide = null;
            _localBtrView = null;
            _localBtrSideId = -1;
            _localBtrPlaceId = -1;
            BtrPassengerSnapshot.Reset();
        }

        private static void InitializeLocalBtrHudState(Player player)
        {
            var state = ReadLocalBtrState(player);
            _lastLocalBtrState = state;
            _localBtrStateInitialized = true;
            _btrOutsideSafetyConfirmations = 0;
            _hudSuppressedByBtr = state != EPlayerBtrState.Outside;
            if (_hudSuppressedByBtr)
                _btrTransitionGraceUntil = Time.realtimeSinceStartup + BtrTransitionGraceSeconds;
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;
        }

        private static void UpdateLocalBtrHudState(Player player)
        {
            EPlayerBtrState state;
            if (!TryReadLocalBtrState(player, out state))
                return;

            if (ShouldRefreshBtrPassengerSnapshot())
            {
                RefreshBtrPassengerSnapshot(player);
            }
            else if (BtrPassengerSnapshot.Valid || _localBtrSide != null || _localBtrView != null)
            {
                ResetBtrPassengerSnapshot();
            }

            if (!_localBtrStateInitialized)
            {
                InitializeLocalBtrHudState(player);
                return;
            }

            // AddPassenger/RemovePassenger are authoritative when the lifecycle hooks exist.
            // A single server-synchronized Outside sample can occur during a transient BTR
            // transition/rebind; accepting it immediately briefly re-enables the normal HUD
            // and can make the Raid Compass flash. Require two consecutive safety samples
            // before using polling as an exit fallback.
            if (_btrPassengerLifecycleHooksAvailable && _hudSuppressedByBtr &&
                state == EPlayerBtrState.Outside && _lastLocalBtrState != EPlayerBtrState.Outside)
            {
                _btrOutsideSafetyConfirmations++;
                if (_btrOutsideSafetyConfirmations < BtrOutsideSafetyConfirmationsRequired)
                    return;
            }
            else
            {
                _btrOutsideSafetyConfirmations = 0;
            }

            if (state == _lastLocalBtrState)
                return;

            var previous = _lastLocalBtrState;
            _lastLocalBtrState = state;
            _btrOutsideSafetyConfirmations = 0;
            _hudSuppressedByBtr = state != EPlayerBtrState.Outside;
            if (_hudSuppressedByBtr)
                _btrTransitionGraceUntil = Time.realtimeSinceStartup + BtrTransitionGraceSeconds;
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;

            if (previous != EPlayerBtrState.Outside && state == EPlayerBtrState.Outside)
            {
                RecoverHudAfterBtrExit(player);
                return;
            }

            Plugin.Debug("ImpactCue BTR state: " + previous + " -> " + state + ".");
        }

        private static bool TryReadLocalBtrState(Player player, out EPlayerBtrState state)
        {
            state = _localBtrStateInitialized ? _lastLocalBtrState : EPlayerBtrState.Outside;
            if (player == null)
                return false;

            try
            {
                state = player.BtrState;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static EPlayerBtrState ReadLocalBtrState(Player player)
        {
            EPlayerBtrState state;
            return TryReadLocalBtrState(player, out state)
                ? state
                : (_localBtrStateInitialized ? _lastLocalBtrState : EPlayerBtrState.Outside);
        }

        private static void RecoverHudAfterBtrExit(Player player)
        {
            LowAmmoWarningManager.ResetObservation();
            ResetBtrPassengerSnapshot();
            MagazineCandidates.Clear();
            CompatibleMagazineCandidates.Clear();
            CompatibleMagazineHudRecords.Clear();
            _magazineHudUnderbarrelActive = false;
            _nextMagazineHudRefresh = 0f;
            _cachedMagazineInventoryController = null;
            var now = Time.realtimeSinceStartup;
            if (!TryRestoreRaidContext(player, now, "BTR RemovePassenger recovery"))
                TryRebindLocalPlayerAfterBtr(player);

            _hudSuppressedByBtr = false;
            _hudSuppressedByGameUi = false;
            _localBtrStateInitialized = true;
            _lastLocalBtrState = EPlayerBtrState.Outside;
            _btrOutsideSafetyConfirmations = 0;
            _btrTransitionGraceUntil = now + BtrExitRecoveryGraceSeconds;
            _nextBtrExitRecoveryProbe = now + BtrExitRecoveryProbeInterval;
            _nextBtrStateSafetyProbe = now + BtrStateSafetyProbeInterval;
            _nextBlockingUiProbe = 0f;
            _nextBlockingUiCandidateRetry = 0f;
            if (_battleUiRoot == null || _battleUiRoot.gameObject == null)
            {
                _blockingUiCandidatesResolved = false;
                BlockingRaidUiComponents.Clear();
                BlockingRaidUiCanvasGroups.Clear();
                BlockingRaidUiScratch.Clear();
                _battleUiRoot = null;
                _nextBattleUiRootProbe = 0f;
            }

            _cachedWeapon = null;
            _cachedMagazineSlot = null;
            _cachedAmmoSource = null;
            _lastKnownMagazineCapacity = 0;
            _cachedHandsItem = null;
            _cachedCurrentWeaponHudItem = null;
            _cachedMovementContext = _raidPlayer != null ? ReadMember(_raidPlayer, "MovementContext") : null;
            _cachedPhysical = _raidPlayer != null ? (ReadMember(_raidPlayer, "Physical") ?? ReadMember(_raidPlayer, "physical")) : null;
            _cachedStamina = ReadMember(_cachedPhysical, "Stamina") ?? ReadMember(_cachedPhysical, "stamina");
            _cachedFireModeHash = int.MinValue;

            AdoptCurrentRaidSceneAfterBtrExit();
            Snapshot.Valid = _raidActive && _raidWorld != null && _raidPlayer != null;
            ForceImmediateTelemetryRefresh();
            _buildingCompassSnapshot = false;
            _markerRefreshStage = 0;
            PendingCompassMarkers.Clear();
            PendingMarkerKeys.Clear();
            _nextDynamicMarkerStateRefresh = 0f;
            _nextDynamicMarkerPositionRefresh = 0f;
            _dynamicMarkerStateCycleActive = false;
            _dynamicMarkerStateCursor = 0;
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;

            if (_raidPlayer != null)
                CombatIntrospection.CacheLocalPlayer(_raidPlayer);

            CrosshairTargetDetector.Reset();
            Plugin.Debug("ImpactCue HUD recovered after BTR exit.");
        }

        private static bool TryRestoreRaidContext(Player fallbackPlayer, float now, string reason)
        {
            GameWorld world = null;
            try { world = Singleton<GameWorld>.Instance; }
            catch { world = null; }
            if (world == null)
                return false;

            Player current = null;
            try { current = GamePlayerOwner.MyPlayer; }
            catch { current = null; }

            if (current == null || !current.IsYourPlayer || current.gameObject == null)
            {
                try
                {
                    current = ReadMember(world, "MainPlayer") as Player ??
                              ReadMember(world, "Player") as Player ??
                              ReadMember(world, "LocalPlayer") as Player;
                }
                catch
                {
                    current = null;
                }
            }

            var cachedWorldMatches = _raidWorld != null && ReferenceEquals(_raidWorld, world);
            if ((current == null || !current.IsYourPlayer || current.gameObject == null) && cachedWorldMatches)
                current = fallbackPlayer;
            if (current == null || !current.IsYourPlayer || current.gameObject == null)
                return false;

            var scene = current.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded || IsNonRaidScene(scene.name))
                return false;

            var contextWasLost = !_raidActive || _raidWorld == null || !ReferenceEquals(_raidWorld, world);
            _raidWorld = world;
            _raidPlayer = current;
            _raidSceneHandle = GetSceneHandle(scene);
            _raidActive = true;
            _raidPlayerTemporarilyInactive = false;
            Snapshot.Valid = true;
            Snapshot.IsScav = IsScavPlayer(current);
            _raidContextLossSince = -1f;
            _cachedMovementContext = ReadMember(current, "MovementContext");
            _cachedPhysical = ReadMember(current, "Physical") ?? ReadMember(current, "physical");
            _cachedStamina = ReadMember(_cachedPhysical, "Stamina") ?? ReadMember(_cachedPhysical, "stamina");

            if (!contextWasLost)
                return true;

            // Reinitialize raid caches after a BTR transition.
            RaidRuntimeData.ResetForNewRaid(GetSceneHandle(scene));
            _runtimeRaidCapturePending = true;
            _raidHeavyWorkEarliestAt = now;
            _raidActivatedAt = now;
            _raidActivatedWithBattleUiSignal = true;
            _currentRaidMapKey = ResolveCurrentRaidMapKey(world, current, scene.name);
            ImpactGui.BeginRaidLocationBanner(_currentRaidMapKey, scene.name, GetSceneHandle(scene));
            FactionIconResolver.BeginRaid(now + 0.25f);

            EligibleExfils.Clear();
            EligibleExfilNames.Clear();
            _eligibleExfilsResolved = false;
            _scavExfilMaskResolved = false;
            _extractMarkerCacheBuilt = false;
            _transitMarkerCacheBuilt = false;
            _transitMarkerCacheDirty = true;
            _questMarkerCacheBuilt = false;
            _questMarkersDirty = true;
            _questEventHooksNeedResync = true;
            _nextQuestEventHookRetry = 0f;
            _transitMarkerControllerReference = world.TransitController;
            _nextMarkerRefresh = 0f;
            _nextDynamicMarkerStateRefresh = 0f;
            _nextDynamicMarkerPositionRefresh = 0f;
            _nextNativeQuestTriggerIndexRetry = now;
            _startupQuestConvergenceUntil = now + StartupQuestConvergenceSeconds;
            _nextStartupQuestRuntimeProbe = now;
            _lastStartupStartedQuestCount = -1;

            Plugin.Debug("ImpactCue restored raid context: " + (string.IsNullOrWhiteSpace(reason) ? "runtime lifecycle recovery" : reason) + ".");
            return true;
        }

        private static bool HoldRaidContextDuringTransientLoss(float now, string reason)
        {
            if (_raidContextLossSince < 0f)
            {
                _raidContextLossSince = now;
                Plugin.Debug("ImpactCue preserving active raid context after transient runtime loss: " + reason + ".");
            }

            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;

            if (now - _raidContextLossSince < RaidContextLossGraceSeconds)
                return true;

            Plugin.Debug("ImpactCue raid-context recovery grace expired: " + reason + ".");
            _raidContextLossSince = -1f;
            return false;
        }

        private static void ClearRaidContextLossGrace()
        {
            if (_raidContextLossSince < 0f)
                return;

            Plugin.Debug("ImpactCue active raid context stabilized after transient runtime loss.");
            _raidContextLossSince = -1f;
        }

        private static void AdoptCurrentRaidSceneAfterBtrExit()
        {
            if (_raidPlayer == null || _raidPlayer.gameObject == null)
                return;

            try
            {
                var scene = _raidPlayer.gameObject.scene;
                if (!scene.IsValid() || !scene.isLoaded || IsNonRaidScene(scene.name))
                    return;

                var adoptedSceneHandle = GetSceneHandle(scene);
                if (_raidSceneHandle != adoptedSceneHandle)
                {
                    _raidSceneHandle = adoptedSceneHandle;
                    _cachedSceneHandle = int.MinValue;
                    _cachedRaidSceneSignature = 0;
                    _sceneScanComplete = false;
                    _sceneScanLastFrame = -1;
                    SceneScanRoots.Clear();
                    SceneRootScratch.Clear();
                    SceneScanStack.Clear();
                    SceneScanComponents.Clear();
                    SceneBehaviours.Clear();
                    Plugin.Debug("ImpactCue adopted local-player raid scene after BTR exit: " + adoptedSceneHandle);
                }
            }
            catch
            {
            }
        }

        private static void TryRebindLocalPlayerAfterBtr(Player fallbackPlayer)
        {
            if (_raidWorld == null)
                return;

            Player current = null;
            try { current = GamePlayerOwner.MyPlayer; }
            catch { current = null; }

            if (current == null || !current.IsYourPlayer || current.gameObject == null)
            {
                try
                {
                    current = ReadMember(_raidWorld, "MainPlayer") as Player ??
                              ReadMember(_raidWorld, "Player") as Player ??
                              ReadMember(_raidWorld, "LocalPlayer") as Player;
                }
                catch
                {
                    current = null;
                }
            }

            if (current == null || !current.IsYourPlayer || current.gameObject == null)
                current = fallbackPlayer;

            if (current == null || !current.IsYourPlayer || current.gameObject == null)
                return;

            var scene = current.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded || GetSceneHandle(scene) != _raidSceneHandle)
                return;

            if (!ReferenceEquals(current, _raidPlayer))
            {
                _raidPlayer = current;
                Plugin.Debug("ImpactCue rebound local player reference after BTR exit.");
            }
        }

        private static bool UpdateHudSuppression(float now)
        {
            if (Plugin.HideHudWhenInventoryOpen == null || !Plugin.HideHudWhenInventoryOpen.Value ||
                (Plugin.HudPositionEditMode != null && Plugin.HudPositionEditMode.Value))
            {
                _hudSuppressedByGameUi = false;
                return false;
            }

            var playerInventoryOpen = false;
            try
            {
                playerInventoryOpen = _raidPlayer != null && _raidPlayer.IsInventoryOpened;
            }
            catch
            {
                playerInventoryOpen = false;
            }

            if (playerInventoryOpen)
            {
                _hudSuppressedByGameUi = true;
                return true;
            }

            if (now < _nextBlockingUiProbe && !_hudSuppressedByGameUi)
                return false;

            _nextBlockingUiProbe = now + BlockingUiProbeInterval;

            if (!Cursor.visible)
            {
                if (_hudSuppressedByGameUi)
                    ForceImmediateTelemetryRefresh();
                _hudSuppressedByGameUi = false;
                return false;
            }

            if (_battleUiRoot == null)
            {

                if (now < _raidHeavyWorkEarliestAt)
                {
                    _hudSuppressedByGameUi = false;
                    return false;
                }

                TryCacheBattleUiRoot();
            }

            var blocked = IsBlockingRaidUiOpen(now);
            if (_hudSuppressedByGameUi && !blocked)
                ForceImmediateTelemetryRefresh();

            _hudSuppressedByGameUi = blocked;
            return blocked;
        }

        private static void ForceImmediateTelemetryRefresh()
        {
            _nextVitalRefresh = 0f;
            _nextStaminaRefresh = 0f;
            _nextMetabolismRefresh = 0f;
            _nextWeaponRefresh = 0f;
            _nextHeadingRefresh = 0f;
            _nextInventoryRefresh = 0f;
            _nextMagazineHudRefresh = 0f;
            _nextMarkerRefresh = 0f;
            _nextDynamicMarkerStateRefresh = 0f;
            _nextDynamicMarkerPositionRefresh = 0f;
        }

        private static bool IsBlockingRaidUiOpen(float now)
        {
            try
            {
                if (!_blockingUiCandidatesResolved || (BlockingRaidUiComponents.Count == 0 && now >= _nextBlockingUiCandidateRetry))
                    ResolveBlockingRaidUiComponents(now);

                if (BlockingRaidUiComponents.Count == 0)
                    return false;

                for (var i = BlockingRaidUiComponents.Count - 1; i >= 0; i--)
                {
                    var component = BlockingRaidUiComponents[i];
                    if (component == null || component.gameObject == null)
                    {
                        BlockingRaidUiComponents.RemoveAt(i);
                        continue;
                    }
                    if (!component.gameObject.activeInHierarchy)
                        continue;
                    if (component is Behaviour behaviour && !behaviour.enabled)
                        continue;

                    var visible = TryReadBoolMember(component, BlockingUiVisibleMemberNames);
                    if (visible.HasValue && !visible.Value)
                        continue;

                    if (!BlockingRaidUiCanvasGroups.TryGetValue(component, out var canvasGroup))
                    {
                        canvasGroup = component.GetComponent<CanvasGroup>();
                        BlockingRaidUiCanvasGroups[component] = canvasGroup;
                    }
                    if (canvasGroup != null && canvasGroup.alpha <= 0.01f)
                        continue;

                    return true;
                }
            }
            catch
            {

            }

            return false;
        }

        private static void ResolveBlockingRaidUiComponents(float now)
        {
            _blockingUiCandidatesResolved = true;
            _nextBlockingUiCandidateRetry = now + BlockingUiCandidateRetryInterval;
            BlockingRaidUiComponents.Clear();
            BlockingRaidUiCanvasGroups.Clear();

            TryCacheBattleUiRoot();
            if (_battleUiRoot == null || _battleUiRoot.gameObject == null)
                return;

            try
            {

                BlockingRaidUiScratch.Clear();
                var foundBlocking = _battleUiRoot.GetComponentsInChildren<MonoBehaviour>(true);
                if (foundBlocking != null)
                {
                    for (var idx = 0; idx < foundBlocking.Length; idx++)
                    {
                        if (foundBlocking[idx] != null)
                            BlockingRaidUiScratch.Add(foundBlocking[idx]);
                    }
                }
            }
            catch
            {
                BlockingRaidUiScratch.Clear();
                return;
            }

            for (var i = 0; i < BlockingRaidUiScratch.Count; i++)
            {
                var component = BlockingRaidUiScratch[i];
                if (component == null || component.gameObject == null)
                    continue;

                var typeName = component.GetType().Name ?? string.Empty;
                var objectName = component.gameObject.name ?? string.Empty;
                if (!LooksLikeBlockingInventoryUi(typeName) && !LooksLikeBlockingInventoryUi(objectName))
                    continue;

                BlockingRaidUiComponents.Add(component);
                BlockingRaidUiCanvasGroups[component] = component.GetComponent<CanvasGroup>();
            }
        }

        private static bool LooksLikeBlockingInventoryUi(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            return name.IndexOf("InventoryScreen", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("LootingScreen", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("LootScreen", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("InventoryView", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static bool TryGetRaidLocationBannerSummary(out int questCount, out int bossCount)
        {
            questCount = _raidLocationBannerQuestCount;
            bossCount = _raidLocationBannerBossCount;

            if (!_raidActive || _raidWorld == null || _raidPlayer == null)
                return false;

            var now = Time.realtimeSinceStartup;
            if (now >= _nextRaidLocationBannerSummaryRefresh)
            {
                _nextRaidLocationBannerSummaryRefresh = now + RaidLocationBannerSummaryRefreshInterval;
                RefreshRaidLocationBannerSummary();
                questCount = _raidLocationBannerQuestCount;
                bossCount = _raidLocationBannerBossCount;
            }

            return true;
        }

        private static void RefreshRaidLocationBannerSummary()
        {
            var needQuestCount =
                (Plugin.RaidLocationQuestDisplayEnabled == null || Plugin.RaidLocationQuestDisplayEnabled.Value) &&
                (Plugin.RaidLocationQuestCountEnabled == null || Plugin.RaidLocationQuestCountEnabled.Value);
            var needBossCount =
                (Plugin.RaidLocationBossDisplayEnabled == null || Plugin.RaidLocationBossDisplayEnabled.Value) &&
                (Plugin.RaidLocationBossCountEnabled == null || Plugin.RaidLocationBossCountEnabled.Value);

            _raidLocationBannerQuestCount = needQuestCount ? CountRaidLocationQuests(_raidPlayer) : 0;
            _raidLocationBannerBossCount = needBossCount ? CountAliveRaidBosses(_raidWorld) : 0;
        }

        private static int CountRaidLocationQuests(Player player)
        {
            if (player == null)
                return 0;

            try
            {
                RaidLocationBannerQuestScratch.Clear();
                if (!QuestRuntimeCache.TryCopyStartedQuests(player, RaidLocationBannerQuestScratch, out _))
                    return 0;

                var count = 0;
                for (var i = 0; i < RaidLocationBannerQuestScratch.Count; i++)
                {
                    var quest = RaidLocationBannerQuestScratch[i];
                    if (quest?.Template != null && QuestExplicitlyMatchesCurrentMap(quest.Template))
                        count++;
                }
                return count;
            }
            catch
            {
                return 0;
            }
            finally
            {
                RaidLocationBannerQuestScratch.Clear();
            }
        }

        // Raid-start summary is intentionally stricter than the compass quest filter:
        // only quests whose template explicitly names the current map are counted.
        // Global/any-map quests and quests without usable location metadata are excluded.
        private static bool QuestExplicitlyMatchesCurrentMap(object template)
        {
            if (template == null || string.IsNullOrWhiteSpace(_currentRaidMapKey))
                return false;

            var location =
                ReadMember(template, "Location") ??
                ReadMember(template, "location") ??
                ReadMember(template, "LocationId") ??
                ReadMember(template, "LocationID") ??
                ReadMember(template, "locationId") ??
                ReadMember(template, "Locations") ??
                ReadMember(template, "locations") ??
                ReadMember(template, "Map") ??
                ReadMember(template, "map") ??
                ReadMember(template, "DescriptiveLocation") ??
                ReadMember(template, "descriptive_location");

            QuestLocationScratch.Clear();
            FillStringSet(location, QuestLocationScratch);
            if (QuestLocationScratch.Count == 0)
                return false;

            foreach (var raw in QuestLocationScratch)
            {
                if (string.IsNullOrWhiteSpace(raw))
                    continue;

                var value = raw.Trim();
                if (string.Equals(value, "any", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(value, "all", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(value, "-1", StringComparison.OrdinalIgnoreCase))
                    continue;

                var key = CanonicalMapKey(value);
                if (!string.IsNullOrWhiteSpace(key) &&
                    string.Equals(key, _currentRaidMapKey, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static int CountAliveRaidBosses(GameWorld world)
        {
            if (world == null)
                return 0;

            try
            {
                var players =
                    ReadMember(world, "RegisteredPlayers") ??
                    ReadMember(world, "AllAlivePlayersList") ??
                    ReadMember(world, "AllAlivePlayers") ??
                    ReadMember(world, "AllPlayers") ??
                    ReadMember(world, "Players");

                if (players == null || players is string || !(players is IEnumerable enumerable))
                    return 0;

                var count = 0;
                var inspected = 0;
                foreach (var actor in enumerable)
                {
                    if (actor == null)
                        continue;
                    if (++inspected > 128)
                        break;
                    if (CombatIntrospection.IsLocalActor(actor) || !IsRaidLocationActorAlive(actor))
                        continue;

                    var identity = CombatIntrospection.GetIdentity(actor);
                    if (identity.Boss != ImpactBoss.None)
                        count++;
                }
                return count;
            }
            catch
            {
                return 0;
            }
        }

        private static bool IsRaidLocationActorAlive(object actor)
        {
            if (actor == null)
                return false;

            var alive = TryReadBoolMember(actor, "IsAlive", "Alive");
            if (alive.HasValue)
                return alive.Value;

            var dead = TryReadBoolMember(actor, "IsDead", "Dead");
            if (dead.HasValue)
                return !dead.Value;

            var health =
                ReadMember(actor, "HealthController") ??
                ReadMember(actor, "Health") ??
                ReadMember(actor, "HealthControllerClass");
            if (health != null)
            {
                alive = TryReadBoolMember(health, "IsAlive", "Alive");
                if (alive.HasValue)
                    return alive.Value;

                dead = TryReadBoolMember(health, "IsDead", "Dead");
                if (dead.HasValue)
                    return !dead.Value;
            }

            return true;
        }

        private static void ResetRaidLocationBannerSummary()
        {
            RaidLocationBannerQuestScratch.Clear();
            _nextRaidLocationBannerSummaryRefresh = 0f;
            _raidLocationBannerQuestCount = 0;
            _raidLocationBannerBossCount = 0;
        }

        private static bool IsNonRaidScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                return true;

            var name = sceneName.ToLowerInvariant();
            return name.Contains("menu") || name.Contains("ui") || name.Contains("login") ||
                   name.Contains("preloader") || name.Contains("loading") || name.Contains("hideout");
        }

        private static void SetRaidInactive()
        {
            LowAmmoWarningManager.ResetObservation();
            ImpactGui.ResetRaidLocationBanner();
            ResetRaidLocationBannerSummary();
            MagazineCandidates.Clear();
            CompatibleMagazineCandidates.Clear();
            CompatibleMagazineHudRecords.Clear();
            _magazineHudUnderbarrelActive = false;
            _nextMagazineHudRefresh = 0f;
            _cachedMagazineInventoryController = null;
            DetachExtractStatusHooks();
            DetachQuestEventHooks();
            FactionIconResolver.EndRaid();

            _cachedBtrRuntimeSource = null;
            CachedAirdropRuntimeSources.Clear();
            StrictTransitPointsById.Clear();
            _nextDynamicMarkerStateRefresh = 0f;
            _nextDynamicMarkerPositionRefresh = 0f;
            _dynamicMarkerStateCycleActive = false;
            _dynamicMarkerStateCursor = 0;

            if (!_raidActive && !Snapshot.Valid && CompassMarkers.Count == 0)
                return;

            // A confirmed raid boundary must not carry combat feedback, hit correlation,
            // or delayed hit/kill audio into the menu or the next raid. Keep shared
            // textures/audio clips cached; CombatRuntime.Reset() only clears raid-scoped state.
            CombatRuntime.Reset();

            _raidActive = false;
            _raidContextLossSince = -1f;
            _raidPlayer = null;
            _raidWorld = null;
            RaidRuntimeData.Reset();
            CombatIntrospection.ResetLocalPlayerCache();
            CrosshairTargetDetector.Reset();
            _cachedWeapon = null;
            _cachedMagazineSlot = null;
            _cachedAmmoSource = null;
            _lastKnownMagazineCapacity = 0;
            _cachedHandsItem = null;
            _cachedCurrentWeaponHudItem = null;
            _cachedMovementContext = null;
            _cachedPhysical = null;
            _cachedStamina = null;
            _raidReadyCandidateSince = -1f;
            _raidActivatedAt = -1f;
            _battleUiShownAt = -1f;
            _postDeployReadySince = -1f;
            _gameWorldStartedAt = -1f;
            _gameWorldStartedWorld = null;
            _raidActivatedWithBattleUiSignal = false;
            _tacticalHudRenderGateFrame = -1;
            _tacticalHudRenderGateValue = false;
            Snapshot.Valid = false;
            Snapshot.IsScav = false;
            Snapshot.HoldingBreath = false;
            Snapshot.OxygenCurrent = 0f;
            Snapshot.OxygenMaximum = 100f;
            Snapshot.GrenadeCount = 0;
            Snapshot.GrenadeLabel = string.Empty;
            Snapshot.GrenadeIconKind = GrenadeHudIconKind.Frag;
            Snapshot.WeaponName = string.Empty;
            Snapshot.CurrentHeldItemName = string.Empty;
            Snapshot.CurrentHeldItemTemplateId = string.Empty;
            Snapshot.WeaponValid = false;
            CompassMarkers.Clear();
            PendingCompassMarkers.Clear();
            MarkerKeys.Clear();
            PendingMarkerKeys.Clear();
            CachedExtractMarkers.Clear();
            CachedTransitMarkers.Clear();
            CachedQuestMarkers.Clear();
            _extractMarkerCacheBuilt = false;
            _transitMarkerCacheBuilt = false;
            _questMarkerCacheBuilt = false;
            _questMarkersDirty = true;
            _transitMarkerCacheDirty = true;
            _transitMarkerControllerReference = null;
            _buildingCompassSnapshot = false;
            _markerRefreshStage = 0;
            ExfilPointsScratch.Clear();
            TransitNearbyExfilScratch.Clear();
            TransitPointsScratch.Clear();
            QuestScratch.Clear();
            NativeQuestScratch.Clear();
            QuestFingerprintScratch.Clear();
            QuestConditionScratch.Clear();
            _questMarkerBuildInitialized = false;
            _questMarkerBuildIndex = 0;
            _questMarkerBuildActiveCount = 0;
            _questMarkerBuildMapMatchedCount = 0;
            _questMarkerBuildStartMarkerCount = 0;
            _questMarkerPartialPublishActive = false;
            CompletedConditionScratch.Clear();
            QuestTargetScratch.Clear();
            QuestLocationScratch.Clear();
            _cachedLiveQuestCollection = null;
            _nextLiveQuestCollectionProbe = 0f;
            _nextQuestFingerprintProbe = 0f;
            _lastQuestFingerprint = 0;
            _questFingerprintInitialized = false;
            _broadQuestProbeAttempts = 0;
            _currentRaidMapKey = string.Empty;
            ExperienceTriggers.Clear();
            PlaceItemTriggers.Clear();
            QuestTriggersById.Clear();
            QuestWorldTargetsById.Clear();
            _nativeQuestTriggerIndexAttempts = 0;
            _nativeQuestTriggerStablePasses = 0;
            _nextNativeQuestTriggerIndexRetry = 0f;
            NativeQuestTriggerInstanceIds.Clear();
            _startupQuestConvergenceUntil = 0f;
            _nextStartupQuestRuntimeProbe = 0f;
            _lastStartupStartedQuestCount = -1;
            QuestWorldResolveScratchIds.Clear();
            QuestSceneNameFallback.Clear();
            QuestFallbackIndexedTransforms.Clear();
            TransitScenePoints.Clear();
            TransitSceneObjectIds.Clear();
            StaticTransitSceneNameCache.Clear();
            QuestLootPositionsByTemplate.Clear();
            _questLootIndexBuilt = false;
            _questLootIndexStarted = false;
            _questLootCollection = null;
            _questLootIndexCursor = 0;
            _questLootIndexCount = 0;
            _questLootIndexLastFrame = -1;
            _questLootIndexStartAttempts = 0;
            _nextQuestLootIndexStartRetry = 0f;
            _lootCollectionType = null;
            _lootGetByIndexMethod = null;
            LootIndexInvokeArguments[0] = null;
            _cachedFireModeHash = int.MinValue;
            EligibleExfils.Clear();
            EligibleExfilNames.Clear();
            _eligibleExfilsResolved = false;
            _scavExfilMaskResolved = false;
            _scavExfilMask = 0;
            _hudSuppressedByGameUi = false;
            _hudSuppressedByBtr = false;
            _localBtrStateInitialized = false;
            _lastLocalBtrState = EPlayerBtrState.Outside;
            _btrOutsideSafetyConfirmations = 0;
            ResetBtrPassengerSnapshot();
            _btrTransitionGraceUntil = 0f;
            _nextBtrExitRecoveryProbe = 0f;
            _nextBtrStateSafetyProbe = 0f;
            _nextBlockingUiProbe = 0f;
            _nextBlockingUiCandidateRetry = 0f;
            _battleUiRoot = null;
            _blockingUiCandidatesResolved = false;
            BlockingRaidUiComponents.Clear();
            BlockingRaidUiCanvasGroups.Clear();
            BlockingRaidUiScratch.Clear();
            _preDeployUiCandidatesResolved = false;
            _preDeployUiResolveAttempts = 0;
            _nextPreDeployUiResolveAt = 0f;
            PreDeployUiComponents.Clear();
            PreDeployUiScratch.Clear();
            _cachedSceneHandle = int.MinValue;
            _cachedRaidSceneSignature = 0;
            _sceneScanComplete = false;
            _sceneScanLastFrame = -1;
            SceneScanRoots.Clear();
            SceneRootScratch.Clear();
            SceneScanStack.Clear();
            SceneScanComponents.Clear();
            SceneBehaviours.Clear();
            _raidHeavyWorkEarliestAt = 0f;
            _runtimeRaidCapturePending = false;
        }

        private static void RefreshHealth(Player player)
        {
            try
            {
                var controller = player.ActiveHealthController;
                if (controller == null)
                    return;

                var current = 0f;
                var maximum = 0f;
                for (var i = 0; i < HealthParts.Length; i++)
                {
                    var value = controller.GetBodyPartHealth(HealthParts[i]);
                    current += ReadNumericMember(value, CurrentValueMemberNames);
                    maximum += ReadNestedNumericMember(value, MaximumValueMemberNames);
                }

                if (maximum > 0.01f)
                {
                    Snapshot.HealthCurrent = Mathf.Max(0f, current);
                    Snapshot.HealthMaximum = maximum;
                }

            }
            catch (Exception ex)
            {
                Plugin.Debug("Player Status health read failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void RefreshMetabolism(Player player)
        {
            try
            {
                var controller = player != null ? player.ActiveHealthController : null;
                if (controller == null)
                    return;

                var energy = controller.Energy;
                Snapshot.EnergyCurrent = ReadNumericMember(energy, CurrentValueMemberNames);
                var energyMaximum = ReadNestedNumericMember(energy, MaximumValueMemberNames);
                Snapshot.EnergyMaximum = energyMaximum > 0.01f ? energyMaximum : 100f;

                var hydration = controller.Hydration;
                Snapshot.HydrationCurrent = ReadNumericMember(hydration, CurrentValueMemberNames);
                var hydrationMaximum = ReadNestedNumericMember(hydration, MaximumValueMemberNames);
                Snapshot.HydrationMaximum = hydrationMaximum > 0.01f ? hydrationMaximum : 100f;
            }
            catch (Exception ex)
            {
                Plugin.Debug("Player Status metabolism read failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void RefreshHoldingBreath(Player player)
        {
            Snapshot.HoldingBreath = false;
            Snapshot.OxygenCurrent = 0f;
            Snapshot.OxygenMaximum = 100f;
            if (player == null)
                return;

            try
            {
                // Cache reflection metadata, not the mutable resource instance. A
                // controller replacement or boxed value must be read again each tick.
                var physical = ReadMember(player, "Physical") ?? ReadMember(player, "physical");
                _cachedPhysical = physical;

                var holdingBreath = TryReadBoolMember(physical, HoldingBreathMemberNames);
                if (holdingBreath.HasValue)
                {
                    Snapshot.HoldingBreath = holdingBreath.Value;
                }
                else
                {
                    var movementContext = ReadMember(player, "MovementContext") ?? ReadMember(player, "movementContext");
                    _cachedMovementContext = movementContext;

                    var fallback = TryInvokeNoArgs(movementContext, "IsHoldingBreath");
                    if (fallback is bool value)
                        Snapshot.HoldingBreath = value;
                }

                var oxygen = ReadMember(physical, "Oxygen") ?? ReadMember(physical, "oxygen");
                if (oxygen == null)
                    return;

                var hasMaximum = TryReadBreathNumericMember(oxygen, StaminaMaximumMemberNames, out var maximum) && maximum > 0.01f;
                maximum = hasMaximum ? maximum : 100f;
                // The resource's normalized value already accounts for its active
                // capacity. Keep raw Current/Value as a compatibility fallback.
                var hasNormal = TryReadBreathNumericMember(oxygen, StaminaNormalValueMemberNames, out var normal) &&
                                normal >= 0f && normal <= 1.001f;
                var current = 0f;
                if (hasNormal)
                    current = Mathf.Clamp01(normal) * maximum;
                else
                    TryReadBreathNumericMember(oxygen, CurrentValueMemberNames, out current);

                Snapshot.OxygenMaximum = maximum;
                Snapshot.OxygenCurrent = Mathf.Clamp(current, 0f, Snapshot.OxygenMaximum);
            }
            catch
            {
                Snapshot.HoldingBreath = false;
                Snapshot.OxygenCurrent = 0f;
                Snapshot.OxygenMaximum = 100f;
                _cachedPhysical = null;
                _cachedMovementContext = null;
            }
        }

        private static bool TryReadBreathNumericMember(object instance, string[] names, out float number)
        {
            number = 0f;
            if (instance == null)
                return false;
            for (var i = 0; i < names.Length; i++)
            {
                if (TryReadBreathNumber(ReadMember(instance, names[i]), out number))
                    return true;
            }
            return false;
        }

        private static bool TryReadBreathNumber(object value, out float number)
        {
            number = 0f;
            // Capacity/current can be wrapped in a Value/Current container. Limit
            // unwrapping so self-referencing or malformed objects cannot loop.
            for (var depth = 0; value != null && depth < 3; depth++)
            {
                var type = value.GetType();
                if (!type.IsEnum)
                {
                    switch (Type.GetTypeCode(type))
                    {
                        case TypeCode.SByte:
                        case TypeCode.Byte:
                        case TypeCode.Int16:
                        case TypeCode.UInt16:
                        case TypeCode.Int32:
                        case TypeCode.UInt32:
                        case TypeCode.Int64:
                        case TypeCode.UInt64:
                        case TypeCode.Single:
                        case TypeCode.Double:
                        case TypeCode.Decimal:
                            try
                            {
                                var converted = Convert.ToSingle(value);
                                if (!float.IsNaN(converted) && !float.IsInfinity(converted))
                                {
                                    number = converted;
                                    return true;
                                }
                            }
                            catch { }
                            return false;
                    }
                }
                value = ReadMember(value, "Current") ?? ReadMember(value, "Value");
            }
            return false;
        }

        private static void RefreshStamina(Player player)
        {
            try
            {
                var physical = _cachedPhysical;
                if (physical == null)
                {
                    physical = ReadMember(player, "Physical") ?? ReadMember(player, "physical");
                    _cachedPhysical = physical;
                }

                var stamina = _cachedStamina;
                if (stamina == null)
                {
                    stamina = ReadMember(physical, "Stamina") ?? ReadMember(physical, "stamina");
                    _cachedStamina = stamina;
                }
                if (stamina == null)
                    return;

                var current = ReadNumericMember(stamina, CurrentValueMemberNames);
                var maximum = ReadNestedNumericMember(stamina, StaminaMaximumMemberNames);

                if (maximum <= 0.01f)
                    maximum = ReadNumericMember(physical, StaminaCapacityMemberNames);

                var normal = -1f;
                if (current <= 0f || maximum <= 0.01f)
                    normal = ReadNumericMember(stamina, StaminaNormalValueMemberNames);

                if (current <= 0f && normal >= 0f && normal <= 1.001f && maximum > 0.01f)
                    current = normal * maximum;

                if (maximum <= 0.01f && normal >= 0f && normal <= 1.001f)
                {
                    maximum = 100f;
                    current = normal * maximum;
                }

                Snapshot.StaminaMaximum = maximum > 0.01f ? maximum : 100f;
                Snapshot.StaminaCurrent = Mathf.Clamp(current, 0f, Snapshot.StaminaMaximum);
            }
            catch (Exception ex)
            {
                // Drop stale telemetry references after controller transitions.
                _cachedPhysical = null;
                _cachedStamina = null;
                Plugin.Debug("Player stamina read failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void RefreshWeapon(Player player, bool refreshInventory, bool refreshMagazineHud, bool magazineHudEnabled)
        {
            try
            {
                object heldItem = null;
                try
                {
                    heldItem = player.HandsController != null ? player.HandsController.Item : null;
                }
                catch
                {
                    heldItem = null;
                }

                RefreshHeldGrenadeLabel(heldItem);
                RefreshCurrentHeldItemIdentity(heldItem);

                if (!(heldItem is Weapon weapon))
                {
                    MagazineCandidates.Clear();
                    CompatibleMagazineCandidates.Clear();
                CompatibleMagazineHudRecords.Clear();
                    _magazineHudUnderbarrelActive = false;
                    if (refreshInventory)
                        ApplyInventorySummary(ScanInventorySummary(player, null, string.Empty, false));

                    ClearWeaponSnapshot(false);
                    _cachedWeapon = null;
                    _cachedMagazineSlot = null;
                    _cachedAmmoSource = null;
                    _lastKnownMagazineCapacity = 0;
                    _magazineHudHasEquippedMagazine = false;
                    _magazineHudLooseAmmo = 0;
                    return;
                }

                var weaponChanged = _cachedWeapon == null || !ReferenceEquals(_cachedWeapon, weapon);
                var magazineControllerChanged = false;
                // The reachable-magazine list is sampled every 0.5s. Resolve its
                // controller only when that list can be refreshed, or when the
                // weapon/controller is first discovered. Preserve immediate weapon
                // switch handling; don't add extra reflection on the 0.1s ammo path.
                if (magazineHudEnabled &&
                    (refreshMagazineHud || refreshInventory || weaponChanged ||
                     _cachedMagazineInventoryController == null))
                {
                    var previousController = _cachedMagazineInventoryController;
                    _cachedMagazineInventoryController = ResolveCurrentPlayerInventoryController(player);
                    magazineControllerChanged = !ReferenceEquals(previousController, _cachedMagazineInventoryController);
                    if (magazineControllerChanged || _cachedMagazineInventoryController == null)
                    {
                        MagazineCandidates.Clear();
                        CompatibleMagazineCandidates.Clear();
                        CompatibleMagazineHudRecords.Clear();
                    }
                }
                if (weaponChanged)
                {
                    _lastKnownMagazineCapacity = 0;
                    _cachedMagazineSlot = ResolveCurrentWeaponMagazineSlot(weapon);
                }
                _cachedWeapon = weapon;
                var magazine = weapon.GetCurrentMagazine();
                if (magazineHudEnabled && (weaponChanged || magazineControllerChanged || refreshInventory || refreshMagazineHud))
                    RefreshMagazineCandidates(_cachedMagazineInventoryController, magazine);
                if (weaponChanged || string.IsNullOrWhiteSpace(Snapshot.WeaponName))
                    RefreshWeaponIdentity(weapon);

                object activeAmmoSource = weapon;
                object inventoryMagazine = magazine;
                var usingUnderbarrel = false;

                try
                {
                    var launcherModeValue = TryInvokeNoArgs(player.HandsController, "IsInLauncherMode");
                    if (launcherModeValue is bool launcherMode && launcherMode)
                    {
                        var launcher = weapon.GetUnderbarrelWeapon();
                        if (launcher != null)
                        {
                            usingUnderbarrel = true;
                            activeAmmoSource = launcher;
                            inventoryMagazine = null;

                            var launcherCountValue = TryInvokeNoArgs(launcher, "GetCurrentMagazineCount");
                            Snapshot.MagazineAmmo = Math.Max(0, ConvertToInt(launcherCountValue));
                            if (Snapshot.MagazineAmmo <= 0)
                                Snapshot.MagazineAmmo = Math.Max(0, ReadIntMember(launcher, "ChamberAmmoCount", "ShellsInLauncherCount"));

                            Snapshot.MagazineCapacity = CountContainerEntries(ReadMember(launcher, "Chambers"));
                            if (Snapshot.MagazineCapacity <= 0)
                                Snapshot.MagazineCapacity = Math.Max(0, ReadIntMember(launcher, "MaxCount", "Capacity"));

                            Snapshot.ChamberAmmo = 0;
                            Snapshot.FireMode = "SINGLE";
                        }
                    }
                }
                catch
                {
                    usingUnderbarrel = false;
                    activeAmmoSource = weapon;
                    inventoryMagazine = magazine;
                }

                // Hide main-weapon magazine records while the underbarrel launcher is active.
                var magazineHudUnderbarrelChanged = _magazineHudUnderbarrelActive != usingUnderbarrel;
                _magazineHudUnderbarrelActive = usingUnderbarrel;
                _magazineHudHasEquippedMagazine = !usingUnderbarrel && magazine != null &&
                    weapon.ReloadMode != Weapon.EReloadMode.OnlyBarrel;
                if (usingUnderbarrel)
                {
                    MagazineCandidates.Clear();
                    CompatibleMagazineCandidates.Clear();
                    CompatibleMagazineHudRecords.Clear();
                }
                else if (magazineHudEnabled && magazineHudUnderbarrelChanged &&
                         !(weaponChanged || magazineControllerChanged || refreshInventory))
                {
                    RefreshMagazineCandidates(_cachedMagazineInventoryController, magazine);
                }

                var ammoSourceChanged = _cachedAmmoSource == null || !ReferenceEquals(_cachedAmmoSource, activeAmmoSource);
                if (ammoSourceChanged)
                {
                    _cachedAmmoSource = activeAmmoSource;
                    _lastKnownMagazineCapacity = 0;
                    _cachedFireModeHash = int.MinValue;
                    Snapshot.AmmoLabel = string.Empty;
                }

                Snapshot.WeaponValid = true;
                if (!usingUnderbarrel)
                {
                    if (weapon.ReloadMode == Weapon.EReloadMode.OnlyBarrel)
                    {
                        Snapshot.MagazineAmmo = Math.Max(0, weapon.ChamberAmmoCount);
                        Snapshot.MagazineCapacity = weapon.Chambers != null ? Math.Max(0, weapon.Chambers.Length) : 0;
                        Snapshot.ChamberAmmo = 0;
                    }
                    else
                    {
                        Snapshot.ChamberAmmo = Math.Max(0, weapon.ChamberAmmoCount);
                        if (magazine != null)
                        {
                            // The installed magazine is the final source of truth in the existing path.
                            // Read it directly instead of first fetching the same ammo count through Weapon.
                            Snapshot.MagazineAmmo = Math.Max(0, magazine.Count);
                            if (magazine.MaxCount > 0)
                            {
                                Snapshot.MagazineCapacity = magazine.MaxCount;
                            }
                            else
                            {
                                Snapshot.MagazineCapacity = Math.Max(0, weapon.GetMaxMagazineCount());
                                if (Snapshot.MagazineCapacity <= 0)
                                    Snapshot.MagazineCapacity = ResolveMagazineCapacity(magazine);
                            }
                        }
                        else
                        {
                            // Preserve the existing weapon-level fallback for weapons without an installed magazine.
                            Snapshot.MagazineAmmo = Math.Max(0, weapon.GetCurrentMagazineCount());
                            Snapshot.MagazineCapacity = Math.Max(0, weapon.GetMaxMagazineCount());
                        }
                    }
                }

                if (Snapshot.MagazineCapacity > 0)
                    _lastKnownMagazineCapacity = Snapshot.MagazineCapacity;
                else if (_lastKnownMagazineCapacity > 0)
                    Snapshot.MagazineCapacity = _lastKnownMagazineCapacity;

                var suppressLowAmmoShotTracking = false;
                try
                {
                    suppressLowAmmoShotTracking = player.IsInventoryOpened;
                }
                catch
                {
                    suppressLowAmmoShotTracking = false;
                }

                if (suppressLowAmmoShotTracking)
                {
                    LowAmmoWarningManager.ResetObservation();
                }
                else
                {
                    LowAmmoWarningManager.Observe(
                        activeAmmoSource,
                        inventoryMagazine ?? activeAmmoSource,
                        Snapshot.MagazineAmmo,
                        Snapshot.MagazineCapacity,
                        Snapshot.ChamberAmmo);
                }

                if (!usingUnderbarrel)
                {
                    var fireModeHash = weapon.SelectedFireMode.GetHashCode();
                    if (weaponChanged || ammoSourceChanged || fireModeHash != _cachedFireModeHash)
                    {
                        _cachedFireModeHash = fireModeHash;
                        Snapshot.FireMode = CleanFireMode(weapon.SelectedFireMode.ToString());
                    }
                }

                if (refreshInventory || weaponChanged || ammoSourceChanged || string.IsNullOrEmpty(Snapshot.AmmoLabel))
                {
                    var caliber = ResolveCarriedAmmoCaliber(activeAmmoSource, inventoryMagazine);
                    Snapshot.AmmoLabel = ResolveAmmoLabel(activeAmmoSource, inventoryMagazine, caliber);
                    var countCarriedAmmo = (Plugin.AmmoCounterMode != null &&
                        Plugin.AmmoCounterMode.Value == "Carried Ammo") ||
                        (magazineHudEnabled && Plugin.MagazineHudShowLooseAmmo != null &&
                         Plugin.MagazineHudShowLooseAmmo.Value);
                    ApplyInventorySummary(ScanInventorySummary(player, inventoryMagazine, caliber, countCarriedAmmo));
                }
            }
            catch (Exception ex)
            {
                // A failed read must not leave partially updated counts available
                // to the HUD or create a false shot delta on the next refresh.
                ClearWeaponAmmoSnapshot();
                Plugin.Debug("Compact HUD weapon read failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void RefreshMagazineCandidates(object controller, Magazine installedMagazine)
        {
            MagazineCandidates.Clear();
            CompatibleMagazineCandidates.Clear();
            CompatibleMagazineHudRecords.Clear();
            if (_magazineHudUnderbarrelActive || controller == null)
                return;

            try
            {
                if (!(_cachedMagazineSlot is Slot magazineSlot) || !(controller is ItemController itemController))
                    return;

                var invController = controller as InventoryController;
                if (invController == null && controller is Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase il2Ctrl)
                    invController = il2Ctrl.TryCast<InventoryController>();
                if (invController == null)
                    return;

                // Direct IL2CPP call: avoids Predicate<T> vs Il2CppSystem.Predicate<T> and
                // IEnumerable vs Il2CppSystem.Collections.Generic.IEnumerable<T> reflection mismatches.
                var reachable = invController.GetReachableItemsOfType<Magazine>((Il2CppSystem.Predicate<Magazine>)null);
                if (reachable != null)
                {
                    var enumerator = reachable.GetEnumerator();
                    while (enumerator != null && enumerator.MoveNext())
                    {
                        var mag = enumerator.Current;
                        if (mag != null)
                            MagazineCandidates.Add(mag);
                    }
                }

                // Reuse the installed magazine already read by RefreshWeapon instead of fetching it again.
                var installedMagazineId = installedMagazine != null ? installedMagazine.Id : null;

                for (var i = 0; i < MagazineCandidates.Count; i++)
                {
                    var magazine = MagazineCandidates[i] as Magazine;
                    if (magazine == null && MagazineCandidates[i] is Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase il2Obj)
                        magazine = il2Obj.TryCast<Magazine>();
                    if (magazine == null)
                        continue;

                    if (installedMagazine != null &&
                        (ReferenceEquals(magazine, installedMagazine) ||
                         (!string.IsNullOrEmpty(installedMagazineId) && string.Equals(magazine.Id, installedMagazineId, StringComparison.Ordinal))))
                        continue;

                    // Reuse the game slot check; empty compatible magazines remain valid.
                    if (!ItemManipulator.CheckMoveIgnoringTargetItem(magazine, magazineSlot, itemController).Succeeded)
                        continue;

                    // Store only stable Magazine/Item data used by the HUD.
                    var record = new MagazineHudRecord
                    {
                        Ammo = magazine.Count,
                        Capacity = magazine.MaxCount,
                        ItemId = magazine.Id ?? string.Empty,
                        TemplateId = magazine.StringTemplateId ?? string.Empty
                    };
                    CompatibleMagazineCandidates.Add(magazine);
                    CompatibleMagazineHudRecords.Add(record);
                }
            }
            catch (Exception ex)
            {
                // Discard partial inventory snapshots.
                MagazineCandidates.Clear();
                CompatibleMagazineCandidates.Clear();
                CompatibleMagazineHudRecords.Clear();
                Plugin.Debug("Magazine HUD candidate read failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static object ResolveCurrentPlayerInventoryController(Player player)
        {
            if (player == null)
                return null;

            return ReadMember(player, "InventoryController");
        }

        private static object ResolveCurrentWeaponMagazineSlot(Weapon weapon)
        {
            if (weapon == null)
                return null;

            try
            {
                return weapon.GetMagazineSlot();
            }
            catch (Exception ex)
            {
                Plugin.Debug("Magazine HUD slot read failed: " + ex.GetType().Name + ": " + ex.Message);
                return null;
            }
        }

        private static int ConvertToInt(object value)
        {
            if (value == null)
                return 0;
            try { return Convert.ToInt32(value); }
            catch { return 0; }
        }

        private static int CountContainerEntries(object container)
        {
            if (container == null)
                return 0;
            if (container is Array array)
                return array.Length;
            if (container is ICollection collection)
                return collection.Count;
            if (container is IEnumerable enumerable && !(container is string))
            {
                var count = 0;
                foreach (var ignored in enumerable)
                    count++;
                return count;
            }
            return ReadIntMember(container, "Length", "Count");
        }

        private static int ResolveMagazineCapacity(object magazine)
        {
            if (magazine == null)
                return 0;

            var capacity = ReadIntMember(magazine, "MaxCount", "Capacity", "MaxAmmoCount", "CartridgesMaxCount");
            if (capacity > 0)
                return capacity;

            var cartridges = ReadMember(magazine, "Cartridges");
            capacity = ReadIntMember(cartridges, "MaxCount", "Capacity", "_max_count", "MaxAmmoCount");
            if (capacity > 0)
                return capacity;

            var template = ReadMember(magazine, "Template");
            capacity = ReadIntMember(template, "MaxCount", "Capacity", "_max_count", "MaxAmmoCount");
            if (capacity > 0)
                return capacity;

            var templateCartridges = ReadMember(template, "Cartridges");
            if (templateCartridges is IEnumerable enumerable && !(templateCartridges is string))
            {
                foreach (var entry in enumerable)
                {
                    if (entry == null)
                        continue;
                    capacity = ReadIntMember(entry, "MaxCount", "Capacity", "_max_count", "MaxAmmoCount");
                    if (capacity > 0)
                        return capacity;

                    var props = ReadMember(entry, "_props") ?? ReadMember(entry, "Props");
                    capacity = ReadIntMember(props, "MaxCount", "Capacity", "_max_count", "MaxAmmoCount");
                    if (capacity > 0)
                        return capacity;
                }
            }

            return 0;
        }

        private static void RefreshWeaponIdentity(Weapon weapon)
        {
            Snapshot.WeaponName = CombatIntrospection.GetWeaponDisplayName(weapon);
            Snapshot.CurrentHeldItemName = Snapshot.WeaponName;
            Snapshot.CurrentHeldItemTemplateId = CombatIntrospection.GetWeaponTemplateId(weapon);
        }

        private static void RefreshCurrentHeldItemIdentity(object heldItem)
        {
            if (ReferenceEquals(_cachedCurrentWeaponHudItem, heldItem))
                return;

            _cachedCurrentWeaponHudItem = heldItem;
            if (heldItem == null)
            {
                Snapshot.CurrentHeldItemName = string.Empty;
                Snapshot.CurrentHeldItemTemplateId = string.Empty;
                return;
            }

            Snapshot.CurrentHeldItemName = CombatIntrospection.GetWeaponDisplayName(heldItem);
            Snapshot.CurrentHeldItemTemplateId = CombatIntrospection.GetWeaponTemplateId(heldItem);
        }

        private static void ClearWeaponAmmoSnapshot()
        {
            LowAmmoWarningManager.ResetObservation();
            Snapshot.WeaponValid = false;
            Snapshot.MagazineAmmo = 0;
            Snapshot.MagazineCapacity = 0;
            Snapshot.ChamberAmmo = 0;
            Snapshot.ReserveAmmo = 0;
            _magazineHudLooseAmmo = 0;
            _magazineHudHasEquippedMagazine = false;
            Snapshot.AmmoLabel = string.Empty;
            Snapshot.FireMode = string.Empty;
            _cachedAmmoSource = null;
            _lastKnownMagazineCapacity = 0;
            _cachedFireModeHash = int.MinValue;
        }

        private static void ClearWeaponSnapshot(bool clearHeldIdentity = true)
        {
            ClearWeaponAmmoSnapshot();
            Snapshot.WeaponName = string.Empty;
            if (clearHeldIdentity)
            {
                Snapshot.CurrentHeldItemName = string.Empty;
                Snapshot.CurrentHeldItemTemplateId = string.Empty;
                _cachedCurrentWeaponHudItem = null;
            }
        }

        private static float ResolveHeading(Player player)
        {
            try
            {

                var movementContext = _cachedMovementContext;
                if (movementContext == null)
                {
                    movementContext = ReadMember(player, "MovementContext");
                    _cachedMovementContext = movementContext;
                }
                var rotation = ReadMember(movementContext, "Rotation");
                if (TryHeadingFromRotation(rotation, out var movementHeading))
                    return movementHeading;

                rotation = ReadMember(player, "Rotation");
                if (TryHeadingFromRotation(rotation, out var playerHeading))
                    return playerHeading;

                var lookDirection = ReadMember(player, "LookDirection");
                if (lookDirection is Vector3 look && TryHeadingFromDirection(look, out var lookHeading))
                    return lookHeading;

                var forward = player.Transform.forward;
                if (TryHeadingFromDirection(forward, out var transformHeading))
                    return transformHeading;

            }
            catch
            {

            }

            return Snapshot.Heading;
        }

        private static bool TryHeadingFromRotation(object rotation, out float heading)
        {
            heading = 0f;
            try
            {
                if (rotation is Vector2 v2)
                {
                    if (float.IsNaN(v2.x) || float.IsInfinity(v2.x))
                        return false;
                    heading = WorldYawToCompassHeading(v2.x);
                    return true;
                }

                if (rotation is Vector3 v3)
                {
                    if (float.IsNaN(v3.y) || float.IsInfinity(v3.y))
                        return false;
                    heading = WorldYawToCompassHeading(v3.y);
                    return true;
                }

                if (rotation is Quaternion q)
                {
                    heading = WorldYawToCompassHeading(q.eulerAngles.y);
                    return true;
                }
            }
            catch { }

            return false;
        }

        private static bool TryHeadingFromDirection(Vector3 direction, out float heading)
        {
            heading = 0f;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                return false;

            heading = WorldYawToCompassHeading(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg);
            return true;
        }

        internal static float WorldYawToCompassHeading(float worldYaw)
        {
            return Mathf.Repeat(worldYaw + 180f, 360f);
        }

        private static void ApplyInventorySummary(InventorySummary summary)
        {
            Snapshot.WeightKg = summary.WeightKg;
            Snapshot.ReserveAmmo = Math.Max(0, summary.ReserveAmmo);
            _magazineHudLooseAmmo = Math.Max(0, summary.LooseAmmo);
            Snapshot.GrenadeCount = Math.Max(0, summary.GrenadeCount);
        }

        private static InventorySummary ScanInventorySummary(Player player, object currentMagazine, string caliber, bool countAmmo)
        {
            var summary = new InventorySummary
            {
                WeightKg = 0f,
                ReserveAmmo = 0,
                LooseAmmo = 0,
                GrenadeCount = 0
            };

            if (player == null || player.Profile == null || player.Profile.Inventory == null)
                return summary;

            var hasDirectWeight = TryResolveDirectWeightKg(player, out var directWeight);
            if (hasDirectWeight)
                summary.WeightKg = directWeight;

            var normalizedCaliber = countAmmo ? NormalizeCaliber(caliber) : string.Empty;
            var captureAmmoFallback = countAmmo && !string.IsNullOrEmpty(normalizedCaliber);
            var fallbackWeight = 0f;
            var inventoryScanComplete = false;
            InventorySummaryItems.Clear();

            // Preserve the existing weight/grenade path, independently of carried ammo.
            try
            {
                foreach (var item in player.Profile.Inventory.GetPlayerItems())
                {
                    if (item == null)
                        continue;
                    if (captureAmmoFallback)
                        InventorySummaryItems.Add(item);

                    var typeName = item.GetIl2CppType()?.Name ?? item.GetType().Name ?? string.Empty;
                    var isMagazine = typeName.IndexOf("Magazine", StringComparison.OrdinalIgnoreCase) >= 0;
                    var isLooseAmmo = typeName.IndexOf("Ammo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      typeName.IndexOf("Cartridge", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (IsThrowableGrenadeItem(item, typeName))
                    {
                        var grenadeStack = ReadIntMember(item, "StackObjectsCount", "StackCount", "Count");
                        summary.GrenadeCount += Math.Max(1, grenadeStack);
                    }

                    if (!hasDirectWeight)
                    {
                        var template = ReadMember(item, "Template");
                        var weight = ReadNumericMember(template, "Weight");
                        if (weight <= 0f)
                            weight = ReadNumericMember(item, "Weight");

                        if (weight > 0f && weight <= 100f)
                        {
                            if (isLooseAmmo && !isMagazine)
                            {
                                var stack = ReadIntMember(item, "StackObjectsCount", "StackCount");
                                if (stack > 1)
                                    weight *= stack;
                            }

                            fallbackWeight += weight;
                        }
                    }


                }
                inventoryScanComplete = true;
            }
            catch (Exception ex)
            {
                Plugin.Debug("Inventory summary scan failed: " + ex.GetType().Name + ": " + ex.Message);
            }


            if (captureAmmoFallback)
            {
                try
                {
                    // Reuse exactly the items already seen in the weight/grenade pass.
                    // On a failed first enumeration, retry EFT's original fallback path.
                    summary.ReserveAmmo = CountCarriedAmmo(player, currentMagazine, normalizedCaliber,
                        inventoryScanComplete ? InventorySummaryItems : null, out summary.LooseAmmo);
                }
                finally
                {
                    // Avoid retaining inventory and item references between refreshes/raids.
                    InventorySummaryItems.Clear();
                }
            }

            if (!hasDirectWeight)
                summary.WeightKg = fallbackWeight > 0f && fallbackWeight < 250f ? fallbackWeight : 0f;

            return summary;
        }

        // Count from equipment (pockets, rig, backpack and their contents) rather
        // than treating the active magazine's capacity as reserve ammunition.
        // GetPlayerItems is retained as a fallback for EFT/SPT builds that do not
        // expose Equipment.GetAllItems; this also supports older client versions.
        private static int CountCarriedAmmo(Player player, object installedMagazine, string normalizedCaliber,
            IEnumerable profileItemsFromSummary, out int looseAmmo)
        {
            looseAmmo = 0;
            var inventory = player?.Profile?.Inventory;
            if (inventory == null || string.IsNullOrEmpty(normalizedCaliber))
                return 0;

            var equipment = ReadMember(inventory, "Equipment");
            var equippedItems = ToManagedEnumerable(TryInvokeNoArgs(equipment, "GetAllItems"));
            var total = equippedItems != null
                ? CountAmmoInItems(equippedItems, installedMagazine, normalizedCaliber, out looseAmmo)
                : 0;
            if (equippedItems == null || total == 0)
            {
                // Do not add the two inventories together: they can overlap.
                // Keep the loose-round count from whichever snapshot provided the total.
                try
                {
                    IEnumerable fallbackItems = profileItemsFromSummary;
                    if (fallbackItems == null)
                    {
                        var playerItems = inventory.GetPlayerItems();
                        if (playerItems != null)
                        {
                            var list = new List<Item>();
                            var enumerator = playerItems.GetEnumerator();
                            while (enumerator != null && enumerator.MoveNext())
                            {
                                if (enumerator.Current != null)
                                    list.Add(enumerator.Current);
                            }
                            fallbackItems = list;
                        }
                    }
                    var fallbackTotal = CountAmmoInItems(fallbackItems, installedMagazine, normalizedCaliber,
                        out var fallbackLoose);
                    if (equippedItems == null || fallbackTotal > total)
                    {
                        total = fallbackTotal;
                        looseAmmo = fallbackLoose;
                    }
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Carried ammo fallback scan failed: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
            return total;
        }

        private static int CountAmmoInItems(IEnumerable items, object installedMagazine, string normalizedCaliber,
            out int looseAmmo)
        {
            looseAmmo = 0;
            if (items == null)
                return 0;
            var installedId = ReadStringMember(installedMagazine, "Id", "ID");
            var seenIds = AmmoScanSeenIds;
            var seenObjects = AmmoScanSeenObjects;
            seenIds.Clear();
            seenObjects.Clear();
            var total = 0;
            try
            {
                foreach (var item in items)
                {
                    if (item == null || !seenObjects.Add(item))
                        continue;
                    try
                    {
                        var id = ReadStringMember(item, "Id", "ID");
                        if (!string.IsNullOrEmpty(id) && !seenIds.Add(id))
                            continue;
                        if (ReferenceEquals(item, installedMagazine) ||
                            (!string.IsNullOrEmpty(installedId) && string.Equals(installedId, id, StringComparison.Ordinal)))
                            continue;

                        var typeName = item.GetType().Name;
                        var isMagazine = item is Magazine ||
                            typeName.IndexOf("Magazine", StringComparison.OrdinalIgnoreCase) >= 0;
                        var isAmmo = typeName.IndexOf("Ammo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            typeName.IndexOf("Cartridge", StringComparison.OrdinalIgnoreCase) >= 0;
                        var itemCaliber = isMagazine ? ResolveMagazineAmmoCaliber(item) : ResolveCaliber(item);
                        if (!string.Equals(NormalizeCaliber(itemCaliber), normalizedCaliber, StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (isMagazine)
                        {
                            var count = item is Magazine mag ? mag.Count :
                                ReadIntMember(item, "Count", "CartridgesCount", "AmmoCount");
                            if (count > 0)
                                total += count;
                        }
                        else if ((isAmmo || ReadIntMember(item, "StackObjectsCount", "StackCount") > 0) &&
                                 !IsAmmoLoadedInWeaponOrMagazine(item))
                        {
                            // Ammo found inside a magazine is already counted by
                            // Magazine.Count, and a chambered round is not reserve.
                            var stack = ReadIntMember(item, "StackObjectsCount", "StackCount", "Count");
                            if (stack > 0)
                            {
                                total += stack;
                                looseAmmo += stack;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // One unexpected/modded item must not zero the whole bag.
                        Plugin.Debug("Carried ammo item skipped: " + ex.GetType().Name + ": " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Debug("Carried ammo inventory enumeration failed: " + ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                // Do not keep Item references or IDs past this synchronous inventory pass.
                seenIds.Clear();
                seenObjects.Clear();
            }
            return total;
        }

        private static string ResolveMagazineAmmoCaliber(object magazine)
        {
            if (magazine == null)
                return string.Empty;
            // A magazine template normally holds compatibility filters, not the
            // current ammunition caliber. Read a contained round instead.
            var ammo = TryInvokeNoArgs(magazine, "GetFirstAmmo", "GetLastAmmo", "FirstRealAmmo");
            if (ammo == null)
            {
                var cartridges = ReadMember(magazine, "Cartridges");
                ammo = TryInvokeNoArgs(cartridges, "GetFirstItem", "GetFirstAmmo", "Peek");
                if (ammo == null)
                {
                    var all = ToManagedEnumerable(TryInvokeNoArgs(cartridges, "GetAllItems")) ??
                              ToManagedEnumerable(ReadMember(cartridges, "Items"));
                    if (all != null)
                        foreach (var round in all)
                        {
                            if (round == null)
                                continue;
                            ammo = round;
                            break;
                        }
                }
            }
            var caliber = ResolveCaliber(ammo);
            return !string.IsNullOrWhiteSpace(caliber) ? caliber : ResolveCaliber(magazine);
        }

        private static IEnumerable ToManagedEnumerable(object source)
        {
            if (source == null)
                return null;
            if (source is IEnumerable managed)
                return managed;

            try
            {
                if (source is Il2CppSystem.Collections.Generic.IEnumerable<Item> il2Items)
                {
                    var list = new List<Item>();
                    var e = il2Items.GetEnumerator();
                    while (e != null && e.MoveNext())
                    {
                        if (e.Current != null)
                            list.Add(e.Current);
                    }
                    return list;
                }

                if (source is Il2CppSystem.Collections.IEnumerable il2Enum)
                {
                    var list = new List<object>();
                    var e = il2Enum.GetEnumerator();
                    while (e != null && e.MoveNext())
                    {
                        if (e.Current != null)
                            list.Add(e.Current);
                    }
                    return list;
                }
            }
            catch
            {
            }

            return null;
        }

        private static string ResolveCarriedAmmoCaliber(object weapon, object installedMagazine)
        {
            var caliber = ResolveCaliber(weapon);
            if (string.IsNullOrWhiteSpace(caliber))
            {
                var ammo = ReadMember(weapon, "CurrentAmmoTemplate") ??
                           ReadMember(weapon, "CurrentAmmo");
                caliber = ResolveCaliber(ammo);
            }
            if (string.IsNullOrWhiteSpace(caliber))
                caliber = ResolveMagazineAmmoCaliber(installedMagazine);
            return caliber;
        }

        private static bool IsAmmoLoadedInWeaponOrMagazine(object item)
        {
            // EFT represents rounds in a magazine using cartridge/stack-slot containers.
            // Inventory enumeration can include both those rounds and their parent magazine.
            // Exclude the nested round (including chambered rounds in weapons),
            // but not loose ammo in pockets, rigs or backpacks.
            var parent = ReadMember(item, "Parent") ?? ReadMember(item, "ParentItem");
            for (var depth = 0; parent != null && depth < 5; depth++)
            {
                var typeName = parent.GetType().Name;
                if (typeName.IndexOf("Magazine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    string.Equals(typeName, "Weapon", StringComparison.OrdinalIgnoreCase))
                    return true;
                var next = ReadMember(parent, "ParentItem") ??
                           ReadMember(parent, "Container") ??
                           ReadMember(parent, "Parent");
                if (ReferenceEquals(parent, next))
                    break;
                parent = next;
            }
            return false;
        }

        private static bool TryResolveDirectWeightKg(Player player, out float weightKg)
        {
            weightKg = 0f;
            try
            {
                var controller = ReadMember(player, "InventoryController");
                var inventory = ReadMember(controller, "Inventory");
                var direct = ReadNumericMember(inventory, "TotalWeight", "CurrentWeight", "Weight");
                if (IsPlausibleWeight(direct))
                {
                    weightKg = NormalizeWeight(direct);
                    return true;
                }

                var physical = ReadMember(player, "Physical");
                direct = ReadNumericMember(physical, "CurrentWeight", "TotalWeight", "Weight");
                if (IsPlausibleWeight(direct))
                {
                    weightKg = NormalizeWeight(direct);
                    return true;
                }
            }
            catch
            {

            }

            return false;
        }

        private static bool IsPlausibleWeight(float value)
        {
            return value > 0.05f && value < 200000f;
        }

        private static float NormalizeWeight(float value)
        {
            if (value > 250f)
                value /= 1000f;
            return value >= 0f && value < 250f ? value : 0f;
        }

        private static void RefreshHeldGrenadeLabel(object handsItem)
        {
            if (ReferenceEquals(_cachedHandsItem, handsItem))
                return;

            _cachedHandsItem = handsItem;
            if (handsItem == null)
            {
                Snapshot.GrenadeLabel = string.Empty;
                Snapshot.GrenadeIconKind = GrenadeHudIconKind.Frag;
                return;
            }

            var typeName = handsItem.GetType().Name ?? string.Empty;
            if (IsThrowableGrenadeItem(handsItem, typeName))
            {
                Snapshot.GrenadeLabel = ResolveGrenadeHudLabel(handsItem);
                Snapshot.GrenadeIconKind = ResolveGrenadeHudIconKind(handsItem);
            }
            else
            {
                Snapshot.GrenadeLabel = string.Empty;
                Snapshot.GrenadeIconKind = GrenadeHudIconKind.Frag;
            }
        }

        private static GrenadeHudIconKind ResolveGrenadeHudIconKind(object item)
        {
            if (item == null)
                return GrenadeHudIconKind.Frag;

            try
            {
                var template = ReadMember(item, "Template");
                var parts = new[]
                {
                    ReadStringMember(item, "Name", "ShortName", "LocalizedName", "LocalizedShortName", "TemplateId", "TemplateID", "Tpl"),
                    ReadStringMember(template, "Name", "ShortName", "_name", "TemplateId", "TemplateID", "_id", "Id"),
                    ReadStringMember(template, "GrenadeType", "grenadeType", "Type", "type", "weapClass", "WeaponClass"),
                    ReadStringMember(ReadMember(template, "Prefab"), "Path", "path", "Name", "name")
                };

                var combined = string.Empty;
                for (var i = 0; i < parts.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(parts[i]))
                        combined += " " + parts[i];
                }

                var token = combined.ToLowerInvariant().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);
                if (token.Contains("smoke") || token.Contains("gas") ||
                    token.Contains("chemical") || token.Contains("irritant") ||
                    token.Contains("m18") || token.Contains("rdg2"))
                    return GrenadeHudIconKind.SmokeGas;
            }
            catch
            {

            }

            return GrenadeHudIconKind.Frag;
        }

        private static string ResolveGrenadeHudLabel(object item)
        {
            if (item == null)
                return string.Empty;

            try
            {
                var direct = ReadStringMember(item, "LocalizedShortName", "ShortName", "LocalizedName", "Name");
                var template = ReadMember(item, "Template");
                var raw = !string.IsNullOrWhiteSpace(direct)
                    ? direct
                    : ReadStringMember(template, "LocalizedShortName", "ShortName", "LocalizedName", "Name");

                if (!string.IsNullOrWhiteSpace(raw))
                {
                    var localized = CombatIntrospection.LocalizeHudText(raw);
                    if (!string.IsNullOrWhiteSpace(localized))
                        raw = localized;
                }

                return CompactGrenadeLabel(raw);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string CompactGrenadeLabel(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var upper = value.Trim().ToUpperInvariant();
            var buffer = new char[upper.Length];
            var count = 0;
            for (var i = 0; i < upper.Length; i++)
            {
                var c = upper[i];
                if (char.IsLetterOrDigit(c))
                    buffer[count++] = c;
            }

            if (count == 0)
                return string.Empty;

            var clean = new string(buffer, 0, count);
            if (clean.Contains("RGD5")) return "RGD5";
            if (clean.Contains("VOG25")) return "V25";
            if (clean.Contains("VOG17")) return "V17";
            if (clean.Contains("M67")) return "M67";
            if (clean.Contains("RGN")) return "RGN";
            if (clean.Contains("RGO")) return "RGO";
            if (clean == "F1" || clean.StartsWith("F1GRENADE", StringComparison.Ordinal)) return "F1";

            return clean.Length <= 4 ? clean : clean.Substring(0, 4);
        }

        private static bool IsThrowableGrenadeItem(object item, string typeName)
        {
            if (item == null)
                return false;

            try
            {
                if (typeName.IndexOf("Grenade", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("Throwable", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;

                var template = ReadMember(item, "Template");
                var parentId = ReadStringMember(template, "_parent", "ParentId", "Parent");
                return string.Equals(parentId, "543be6564bdc2df4348b4568", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsScavPlayer(Player player)
        {
            try
            {
                var side = player != null && player.Profile != null && player.Profile.Info != null
                    ? player.Profile.Info.Side.ToString()
                    : string.Empty;
                return side.IndexOf("Savage", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       side.IndexOf("Scav", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch
            {
                return false;
            }
        }

        private static string ResolveAmmoLabel(object weapon, object magazine, string caliber)
        {
            object ammo = null;
            try
            {
                ammo = ReadMember(weapon, "CurrentAmmoTemplate") ?? ReadMember(weapon, "CurrentAmmo");
                if (ammo == null)
                    ammo = TryInvokeNoArgs(magazine, "GetFirstAmmo", "GetLastAmmo", "Peek", "FirstRealAmmo");
                if (ammo != null)
                {
                    var template = ReadMember(ammo, "Template") ?? ammo;
                    var shortName = ReadStringMember(template, "ShortName", "Name");
                    if (!string.IsNullOrWhiteSpace(shortName))
                    {
                        var localized = CombatIntrospection.LocalizeHudText(shortName);
                        if (!string.IsNullOrWhiteSpace(localized))
                            return FormatAmmoDisplayText(localized);
                    }
                }
            }
            catch
            {

            }

            return FormatAmmoDisplayText(FormatCaliber(caliber));
        }

        private static string FormatAmmoDisplayText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var text = value.Replace('_', ' ').Trim();
            while (text.IndexOf("  ", StringComparison.Ordinal) >= 0)
                text = text.Replace("  ", " ");
            return text;
        }

        private static string ResolveCaliber(object item)
        {
            if (item == null)
                return string.Empty;

            // EFT uses ammoCaliber on weapon templates, Caliber on ammo templates,
            // and AmmoCaliber on some runtime wrappers. Read all three spellings.
            var direct = ReadStringMember(item, "AmmoCaliber", "ammoCaliber", "Caliber");
            if (!string.IsNullOrWhiteSpace(direct))
                return direct;

            var template = ReadMember(item, "Template");
            direct = ReadStringMember(template, "AmmoCaliber", "ammoCaliber", "Caliber");
            if (!string.IsNullOrWhiteSpace(direct))
                return direct;

            var props = ReadMember(template, "_props") ?? ReadMember(template, "Props");
            return ReadStringMember(props, "AmmoCaliber", "ammoCaliber", "Caliber");
        }

        private static string NormalizeCaliber(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            if (NormalizedCaliberCache.TryGetValue(value, out var cached))
                return cached;

            // Canonicalize EFT template IDs (Caliber545x39), client values
            // (5.45x39mm) and mixed-case strings to one stable identity.
            var lower = value.Trim().ToLowerInvariant();
            if (lower.StartsWith("caliber", StringComparison.Ordinal))
                lower = lower.Substring("caliber".Length);
            var normalized = lower.Replace("nato", string.Empty)
                                  .Replace("mm", string.Empty)
                                  .Replace("×", "x")
                                  .Replace(".", string.Empty)
                                  .Replace("-", string.Empty)
                                  .Replace("_", string.Empty)
                                  .Replace(" ", string.Empty);
            // Exotic/modded caliber strings must not grow a process-lifetime
            // dictionary without bound. Common calibers remain hot in practice.
            if (NormalizedCaliberCache.Count >= 128)
                NormalizedCaliberCache.Clear();
            NormalizedCaliberCache[value] = normalized;
            return normalized;
        }

        private static string FormatCaliber(string caliber)
        {
            if (string.IsNullOrWhiteSpace(caliber))
                return "AMMO";

            var text = caliber.Trim();
            var normalized = text.ToLowerInvariant();
            if (normalized.Contains("556x45")) return "5.56x45";
            if (normalized.Contains("545x39")) return "5.45x39";
            if (normalized.Contains("762x39")) return "7.62x39";
            if (normalized.Contains("762x51")) return "7.62x51";
            if (normalized.Contains("762x54")) return "7.62x54R";
            if (normalized.Contains("9x19")) return "9x19";
            if (normalized.Contains("9x21")) return "9x21";
            if (normalized.Contains("9x18")) return "9x18";
            if (normalized.Contains("46x30")) return "4.6x30";
            if (normalized.Contains("57x28")) return "5.7x28";
            if (normalized.Contains("127x55")) return "12.7x55";
            if (normalized.Contains("366")) return ".366";
            if (normalized.Contains("12g")) return "12ga";
            return text.Replace("Caliber", string.Empty).Replace("NATO", string.Empty).Trim();
        }

        private static string CleanFireMode(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;
            var text = value.Trim().ToUpperInvariant();
            if (text.Contains("FULLAUTO") || text.Contains("FULL AUTO") || text == "AUTO") return "AUTO";
            if (text.Contains("SINGLE") || text.Contains("SEMI")) return "SEMI";
            if (text.Contains("BURST")) return "BURST";
            return text.Length <= 10 ? text : text.Substring(0, 10);
        }

        private static void BeginCompassMarkerRefresh(float now)
        {
            var interval = Plugin.CompassRefreshInterval != null
                ? Mathf.Clamp(Plugin.CompassRefreshInterval.Value, 2f, 15f)
                : 6f;
            _nextMarkerRefresh = now + interval;
            PendingCompassMarkers.Clear();
            PendingMarkerKeys.Clear();
            _questMarkerBuildInitialized = false;
            _questMarkerBuildIndex = 0;
            _questMarkerBuildActiveCount = 0;
            _questMarkerBuildMapMatchedCount = 0;
            _questMarkerBuildStartMarkerCount = 0;
            _questMarkerPartialPublishActive = false;

            var wantsExtractCache = (Plugin.CompassShowExtracts == null || Plugin.CompassShowExtracts.Value) ||
                                    (Plugin.CompassShowTrain == null || Plugin.CompassShowTrain.Value);
            if (wantsExtractCache && _extractMarkerCacheBuilt)
                PreloadMarkerCache(CachedExtractMarkers);
            if ((Plugin.CompassShowTransits == null || Plugin.CompassShowTransits.Value) &&
                FikaCompatibility.AllowsTransits &&
                _transitMarkerCacheBuilt && !_transitMarkerCacheDirty)
                PreloadMarkerCache(CachedTransitMarkers);
            if ((Plugin.CompassShowQuests == null || Plugin.CompassShowQuests.Value) &&
                _questMarkerCacheBuilt && !_questMarkersDirty)
                PreloadMarkerCache(CachedQuestMarkers);

            _buildingCompassSnapshot = true;
            _markerRefreshStage = 1;
        }

        private static void AdvanceCompassMarkerRefresh()
        {
            var player = _raidPlayer;
            var world = _raidWorld;
            if (!_raidActive || player == null || world == null)
            {
                _buildingCompassSnapshot = false;
                _markerRefreshStage = 0;
                return;
            }

            var showExtracts = Plugin.CompassShowExtracts == null || Plugin.CompassShowExtracts.Value;
            var showTransits = (Plugin.CompassShowTransits == null || Plugin.CompassShowTransits.Value) &&
                               FikaCompatibility.AllowsTransits;
            var showQuests = Plugin.CompassShowQuests == null || Plugin.CompassShowQuests.Value;
            var showAirdrops = Plugin.CompassShowAirdrops == null || Plugin.CompassShowAirdrops.Value;
            var showBtr = (Plugin.CompassShowBtr == null || Plugin.CompassShowBtr.Value) &&
                          FikaCompatibility.AllowsBtr;
            var showTrain = Plugin.CompassShowTrain == null || Plugin.CompassShowTrain.Value;

            switch (_markerRefreshStage)
            {
                case 1:
                    if ((showExtracts || showTrain) && !_extractMarkerCacheBuilt)
                    {
                        AddExtractMarkers(world, player);
                        CachePendingExtractAndTrainMarkers(CachedExtractMarkers);
                        _extractMarkerCacheBuilt = true;
                    }
                    _markerRefreshStage = 2;
                    return;

                case 2:
                    if (showTransits && (!_transitMarkerCacheBuilt || _transitMarkerCacheDirty))
                    {
                        AddTransitMarkers(world);
                        CachePendingMarkersOfKind(CompassMarkerKind.Transit, CachedTransitMarkers);
                        _transitMarkerCacheBuilt = true;
                        _transitMarkerCacheDirty = false;
                    }
                    _markerRefreshStage = 3;
                    return;

                case 3:
                    if (showQuests && !_sceneScanComplete)
                        CollectSceneBehaviours();

                    _markerRefreshStage = 4;
                    return;

                case 4:

                    if (showQuests && (!_questMarkerCacheBuilt || _questMarkersDirty))
                    {
                        if (!AdvanceQuestMarkerBuild(world, player))
                            return;

                        CachePendingMarkersOfKind(CompassMarkerKind.Quest, CachedQuestMarkers);
                        _questMarkerCacheBuilt = true;
                        _questMarkersDirty = false;
                        TryAttachQuestEventHooks(player, world, _questEventHooksNeedResync);
                        if (!_questEventHooksAvailable)
                            CaptureQuestMarkerFingerprint(player, world);
                    }

                    _markerRefreshStage = 5;
                    return;

                case 5:

                    if (showAirdrops || showBtr)
                        AddDynamicWorldEventMarkers(world, player, showAirdrops, showBtr);

                    _markerRefreshStage = 6;
                    return;

                case 6:
                    CommitCompassMarkerSnapshot();
                    return;
            }
        }

        private static void PreloadMarkerCache(List<CompassMarkerRecord> cache)
        {
            for (var i = 0; i < cache.Count; i++)
            {
                var marker = cache[i];
                if (marker == null)
                    continue;
                var key = marker.CachedMarkerKey;
                if (string.IsNullOrEmpty(key))
                {
                    key = BuildMarkerKey(marker.Kind, marker.Position, marker.Name);
                    marker.CachedMarkerKey = key;
                }
                if (!PendingMarkerKeys.Add(key))
                    continue;
                PendingCompassMarkers.Add(marker);
            }
        }

        private static void CachePendingMarkersOfKind(CompassMarkerKind kind, List<CompassMarkerRecord> cache)
        {
            cache.Clear();
            for (var i = 0; i < PendingCompassMarkers.Count; i++)
            {
                var marker = PendingCompassMarkers[i];
                if (marker != null && marker.Kind == kind)
                    cache.Add(marker);
            }
        }

        private static void CachePendingExtractAndTrainMarkers(List<CompassMarkerRecord> cache)
        {
            cache.Clear();
            for (var i = 0; i < PendingCompassMarkers.Count; i++)
            {
                var marker = PendingCompassMarkers[i];
                if (marker != null && (marker.Kind == CompassMarkerKind.Extract || marker.Kind == CompassMarkerKind.Train))
                    cache.Add(marker);
            }
        }

        private static bool HasVisibleQuestMarkers()
        {
            for (var i = 0; i < CompassMarkers.Count; i++)
            {
                var marker = CompassMarkers[i];
                if (marker != null && marker.Kind == CompassMarkerKind.Quest)
                    return true;
            }
            return false;
        }

        private static void PublishPendingCompassMarkersPartial()
        {
            if (!_buildingCompassSnapshot)
                return;

            CompassMarkers.Clear();
            CompassMarkers.AddRange(PendingCompassMarkers);

            _dynamicMarkerStateCycleActive = false;
            _dynamicMarkerStateCursor = 0;
            _nextDynamicMarkerStateRefresh = 0f;
        }

        private static void CommitCompassMarkerSnapshot()
        {
            CompassMarkers.Clear();
            CompassMarkers.AddRange(PendingCompassMarkers);
            MarkerKeys.Clear();
            foreach (var key in PendingMarkerKeys)
                MarkerKeys.Add(key);

            PendingCompassMarkers.Clear();
            PendingMarkerKeys.Clear();
            _buildingCompassSnapshot = false;
            _markerRefreshStage = 0;

            _dynamicMarkerStateCycleActive = false;
            _dynamicMarkerStateCursor = 0;
            _nextDynamicMarkerStateRefresh = 0f;
        }

        private static void AddExtractMarkers(GameWorld world, Player player)
        {
            if (world == null || player == null || player.Profile == null)
                return;

            try
            {
                var controller = world.ExfiltrationController;
                if (controller != null)
                {
                    IEnumerable<ExfiltrationPoint> extracts;
                    if (Snapshot.IsScav)
                        extracts = controller.ScavExfiltrationPoints;
                    else
                        extracts = controller.ExfiltrationPoints;

                    if (extracts != null)
                    {
                        var markerCountBefore = _buildingCompassSnapshot
                            ? PendingCompassMarkers.Count
                            : CompassMarkers.Count;

                        foreach (var extract in extracts)
                        {
                            if (extract == null || !extract.isActiveAndEnabled || !extract.InfiltrationMatch(player))
                                continue;

                            var rawName = extract.Settings.Name;
                            var name = CombatIntrospection.LocalizeHudText(rawName);
                            if (string.IsNullOrWhiteSpace(name))
                                name = "EXTRACT";

                            var statusText = extract.Status.ToString();
                            var kind = IsArmoredTrainExtract(rawName, name)
                                ? CompassMarkerKind.Train
                                : CompassMarkerKind.Extract;
                            var state = kind == CompassMarkerKind.Train
                                ? ResolveTrainMarkerState(statusText)
                                : ResolveExtractMarkerState(statusText);

                            AddMarker(kind, name, extract.transform.position, true, state, extract);
                            SubscribeExtractStatus(extract);
                        }

                        var markerCountAfter = _buildingCompassSnapshot
                            ? PendingCompassMarkers.Count
                            : CompassMarkers.Count;
                        if (markerCountAfter > markerCountBefore)
                            return;
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Debug("Compass direct extract source failed; using compatibility fallback: " +
                             ex.GetType().Name + ": " + ex.Message);
            }

            AddExtractMarkersFallback(world, player);
        }

        private static void SubscribeExtractStatus(ExfiltrationPoint extract)
        {
            if (extract == null || !SubscribedExtractPoints.Add(extract))
                return;

            try
            {
                extract.OnStatusChanged += OnExtractStatusChanged;
            }
            catch
            {
                SubscribedExtractPoints.Remove(extract);
            }
        }

        private static void DetachExtractStatusHooks()
        {
            foreach (var extract in SubscribedExtractPoints)
            {
                if (extract == null)
                    continue;
                try { extract.OnStatusChanged -= OnExtractStatusChanged; }
                catch { }
            }
            SubscribedExtractPoints.Clear();
        }

        private static void OnExtractStatusChanged(ExfiltrationPoint extract, EExfiltrationStatus status)
        {
            if (extract == null)
                return;

            UpdateExtractStateInList(CachedExtractMarkers, extract, status);
            UpdateExtractStateInList(CompassMarkers, extract, status);
            if (_buildingCompassSnapshot)
                UpdateExtractStateInList(PendingCompassMarkers, extract, status);
        }

        private static void UpdateExtractStateInList(List<CompassMarkerRecord> markers,
            ExfiltrationPoint extract, EExfiltrationStatus status)
        {
            if (markers == null)
                return;

            var statusText = status.ToString();
            for (var i = 0; i < markers.Count; i++)
            {
                var marker = markers[i];
                if (marker == null || !ReferenceEquals(marker.RuntimeSource, extract))
                    continue;

                marker.State = marker.Kind == CompassMarkerKind.Train
                    ? ResolveTrainMarkerState(statusText)
                    : ResolveExtractMarkerState(statusText);
            }
        }

        private static void AddExtractMarkersFallback(GameWorld world, Player player)
        {
            try
            {
                var controller = RaidRuntimeData.ExfiltrationController ?? ReadMember(world, "ExfiltrationController");
                if (controller == null || player.Profile == null)
                    return;

                var scav = Snapshot.IsScav;

                var pointsObj = ReadMember(controller, scav ? "ScavExfiltrationPoints" : "ExfiltrationPoints");
                FillObjectList(pointsObj, ExfilPointsScratch);
                var points = ExfilPointsScratch;
                if (points.Count == 0)
                    return;

                if (!ResolveEligibleExfils(controller, player, points, scav))
                {
                    Plugin.Debug("Compass extract scan skipped: current-raid eligible point set could not be resolved.");
                    return;
                }

                for (var i = 0; i < points.Count; i++)
                {
                    var point = points[i];
                    if (point == null || !IsEligibleExfilPoint(point))
                        continue;

                    var status = ReadMember(point, "Status");
                    var statusText = status != null ? status.ToString() : string.Empty;

                    if (!TryGetPosition(point, out var position))
                        continue;

                    var settings = ReadMember(point, "Settings");
                    var rawName = ReadStringMember(settings, "Name", "Id");
                    if (string.IsNullOrWhiteSpace(rawName))
                        rawName = ReadStringMember(point, "PointName", "Name", "Id");
                    var name = CombatIntrospection.LocalizeHudText(rawName);
                    if (string.IsNullOrWhiteSpace(name))
                        name = "EXTRACT";

                    var kind = IsArmoredTrainExtract(rawName, name) ? CompassMarkerKind.Train : CompassMarkerKind.Extract;
                    var state = kind == CompassMarkerKind.Train
                        ? ResolveTrainMarkerState(statusText)
                        : ResolveExtractMarkerState(statusText);
                    AddMarker(kind, name, position, true, state, point);
                    if (point is ExfiltrationPoint typedPoint)
                        SubscribeExtractStatus(typedPoint);
                }
            }
            catch (Exception ex)
            {
                Plugin.Debug("Compass extract scan failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static bool ResolveEligibleExfils(object controller, Player player, List<object> allPoints, bool scav)
        {
            if (_eligibleExfilsResolved)
                return EligibleExfils.Count > 0 || EligibleExfilNames.Count > 0;

            EligibleExfils.Clear();
            EligibleExfilNames.Clear();

            if (controller == null || player == null || player.Profile == null)
                return false;

            if (!scav)
            {
                if (TryCacheEligibleExfilCandidate(TryInvoke(controller, "EligiblePoints", player.Profile)))
                    return true;
                if (TryCacheEligibleExfilCandidate(TryInvoke(controller, "GetEligiblePoints", player.Profile)))
                    return true;
            }
            else
            {

                if (TryCacheEligibleExfilCandidate(ReadMember(controller, "ScavEligiblePoints")))
                    return true;
                if (TryCacheEligibleExfilCandidate(ReadMember(controller, "CurrentScavExfiltrationPoints")))
                    return true;

                if (TryRegisterScavExfilMask(controller, player, allPoints))
                {
                    _eligibleExfilsResolved = true;
                    return true;
                }
            }

            if (TryCacheEligibleExfilCandidate(ReadMember(controller, "EligibleExfiltrationPoints")))
                return true;
            if (TryCacheEligibleExfilCandidate(ReadMember(controller, "CurrentEligiblePoints")))
                return true;
            if (TryCacheEligibleExfilCandidate(ReadMember(controller, "CurrentExfiltrationPoints")))
                return true;

            if (!scav)
            {
                if (TryCacheEligibleExfilCandidate(TryInvoke(controller, "EligiblePoints", player)))
                    return true;
                if (TryCacheEligibleExfilCandidate(TryInvoke(controller, "GetEligiblePoints", player)))
                    return true;

                var profileId = ReadStringMember(player.Profile, "Id", "ProfileId");
                if (!string.IsNullOrWhiteSpace(profileId))
                {
                    if (TryCacheEligibleExfilCandidate(TryInvoke(controller, "EligiblePoints", profileId)))
                        return true;
                    if (TryCacheEligibleExfilCandidate(TryInvoke(controller, "GetEligiblePoints", profileId)))
                        return true;
                }

                if (TryCacheEligibleExfilCandidate(TryInvokeNoArgs(controller, "EligiblePoints", "GetEligiblePoints")))
                    return true;
            }

            return false;
        }

        private static bool TryRegisterScavExfilMask(object controller, Player player, List<object> allPoints)
        {
            if (controller == null || player == null || player.Profile == null || allPoints == null || allPoints.Count == 0)
                return false;

            if (!_scavExfilMaskResolved)
            {
                var profileId = ReadStringMember(player.Profile, "Id", "ProfileId");
                if (string.IsNullOrWhiteSpace(profileId))
                    return false;

                var value = TryInvoke(controller, "GetScavExfiltrationMask", profileId);
                if (value == null)
                    return false;

                try
                {
                    _scavExfilMask = Convert.ToInt32(value);
                    _scavExfilMaskResolved = true;
                }
                catch
                {
                    return false;
                }
            }

            var limit = Math.Min(31, allPoints.Count);
            for (var i = 0; i < limit; i++)
            {
                if ((_scavExfilMask & (1 << i)) == 0)
                    continue;
                var point = allPoints[i];
                if (point == null)
                    continue;
                EligibleExfils.Add(point);
                AddEligibleExfilNames(point);
            }

            return true;
        }

        private static bool TryCacheEligibleExfilCandidate(object candidate)
        {
            var beforeObjects = EligibleExfils.Count;
            var beforeNames = EligibleExfilNames.Count;

            if (!TryRegisterEligibleExfilCandidate(candidate))
                return false;

            if (EligibleExfils.Count == beforeObjects && EligibleExfilNames.Count == beforeNames)
                return false;

            _eligibleExfilsResolved = true;
            return true;
        }

        private static bool TryRegisterEligibleExfilCandidate(object candidate)
        {
            if (candidate == null || candidate is string || !(candidate is IEnumerable))
                return false;

            AddEligibleExfilObjects(candidate);
            return true;
        }

        private static void AddEligibleExfilObjects(object value)
        {
            if (value == null || value is string)
                return;

            if (value is IDictionary dictionary)
            {
                foreach (DictionaryEntry pair in dictionary)
                {
                    var item = pair.Value;
                    if (item == null)
                        continue;

                    EligibleExfils.Add(item);
                    AddEligibleExfilNames(item);
                }
                return;
            }

            if (!(value is IEnumerable enumerable))
                return;

            foreach (var raw in enumerable)
            {
                if (raw == null)
                    continue;

                var item = raw;
                try
                {
                    var itemType = raw.GetType();
                    if (IsKeyValuePairType(itemType))
                    {
                        item = ReadMember(raw, "Value");
                    }
                }
                catch { }

                if (item == null)
                    continue;

                EligibleExfils.Add(item);
                AddEligibleExfilNames(item);
            }
        }

        private static void AddEligibleExfilNames(object point)
        {
            if (point == null)
                return;

            var settings = ReadMember(point, "Settings");
            AddEligibleExfilName(ReadStringMember(settings, "Name", "Id"));
            AddEligibleExfilName(ReadStringMember(point, "PointName", "Name", "Id"));
        }

        private static void AddEligibleExfilName(string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                EligibleExfilNames.Add(value.Trim());
        }

        private static bool IsEligibleExfilPoint(object point)
        {
            if (point == null)
                return false;
            if (EligibleExfils.Contains(point))
                return true;

            var settings = ReadMember(point, "Settings");
            var name = ReadStringMember(settings, "Name", "Id");
            if (!string.IsNullOrWhiteSpace(name) && EligibleExfilNames.Contains(name.Trim()))
                return true;

            name = ReadStringMember(point, "PointName", "Name", "Id");
            return !string.IsNullOrWhiteSpace(name) && EligibleExfilNames.Contains(name.Trim());
        }

        private static bool CollectSceneBehaviours()
        {
            try
            {
                if (!_raidActive ||
                    Time.realtimeSinceStartup < _raidActivatedAt + RaidBackgroundWarmupDelaySeconds)
                    return false;

                var frame = Time.frameCount;
                if (_sceneScanLastFrame == frame)
                    return _sceneScanComplete;
                _sceneScanLastFrame = frame;

                var activeScene = _raidPlayer != null && _raidPlayer.gameObject != null
                    ? _raidPlayer.gameObject.scene
                    : SceneManager.GetActiveScene();
                if (!activeScene.IsValid() || !activeScene.isLoaded)
                    return false;

                var loadedSceneCount = SceneManager.sceneCount;
                var raidSceneSignature = 17;
                unchecked
                {
                    for (var sceneIndex = 0; sceneIndex < loadedSceneCount; sceneIndex++)
                    {
                        var scene = SceneManager.GetSceneAt(sceneIndex);
                        if (!scene.IsValid() || !scene.isLoaded || IsNonRaidScene(scene.name))
                            continue;
                        raidSceneSignature = (raidSceneSignature * 31) + GetSceneHandle(scene);
                    }
                }

                var activeSceneHandle = GetSceneHandle(activeScene);
                if (_cachedSceneHandle != activeSceneHandle || _cachedRaidSceneSignature != raidSceneSignature)
                {
                    _cachedSceneHandle = activeSceneHandle;
                    _cachedRaidSceneSignature = raidSceneSignature;
                    SceneBehaviours.Clear();
                    ExperienceTriggers.Clear();
                    PlaceItemTriggers.Clear();
                    QuestTriggersById.Clear();
                    QuestWorldTargetsById.Clear();
                    QuestWorldResolveScratchIds.Clear();
                    QuestSceneNameFallback.Clear();
                    QuestFallbackIndexedTransforms.Clear();
                    TransitScenePoints.Clear();
                    TransitSceneObjectIds.Clear();
                    StaticTransitSceneNameCache.Clear();
                    SceneScanRoots.Clear();
                    SceneRootScratch.Clear();
                    SceneScanStack.Clear();
                    SceneScanComponents.Clear();

                    for (var sceneIndex = 0; sceneIndex < loadedSceneCount; sceneIndex++)
                    {
                        var scene = SceneManager.GetSceneAt(sceneIndex);
                        if (!scene.IsValid() || !scene.isLoaded || IsNonRaidScene(scene.name))
                            continue;

                        var roots = scene.GetRootGameObjects();
                        if (roots != null)
                        {
                            for (var rootIndex = 0; rootIndex < roots.Length; rootIndex++)
                            {
                                var root = roots[rootIndex];
                                if (root != null)
                                    SceneScanRoots.Add(root);
                            }
                        }
                    }

                    for (var i = SceneScanRoots.Count - 1; i >= 0; i--)
                    {
                        var root = SceneScanRoots[i];
                        if (root != null)
                            SceneScanStack.Add(root.transform);
                    }

                    SceneRootScratch.Clear();
                    _sceneScanComplete = SceneScanStack.Count == 0;
                }

                if (_sceneScanComplete)
                    return true;

                var scanBudget = Time.realtimeSinceStartup < _raidHeavyWorkEarliestAt
                    ? SceneObjectsPerWarmupSlice
                    : SceneObjectsPerScanSlice;
                var processed = 0;
                while (SceneScanStack.Count > 0 && processed < scanBudget)
                {
                    var last = SceneScanStack.Count - 1;
                    var transform = SceneScanStack[last];
                    SceneScanStack.RemoveAt(last);
                    processed++;

                    if (transform == null || transform.gameObject == null)
                        continue;

                    if (transform is RectTransform)
                        continue;

                    for (var child = transform.childCount - 1; child >= 0; child--)
                    {
                        var childTransform = transform.GetChild(child);
                        if (childTransform != null)
                            SceneScanStack.Add(childTransform);
                    }

                    SceneScanComponents.Clear();
                    var foundComponents = transform.gameObject.GetComponents<MonoBehaviour>();
                    if (foundComponents != null)
                    {
                        for (var idx = 0; idx < foundComponents.Length; idx++)
                        {
                            if (foundComponents[idx] != null)
                                SceneScanComponents.Add(foundComponents[idx]);
                        }
                    }

                    MonoBehaviour fallbackBehaviour = null;
                    for (var i = 0; i < SceneScanComponents.Count; i++)
                    {
                        var behaviour = SceneScanComponents[i];
                        if (behaviour == null || behaviour.gameObject == null)
                            continue;

                        if (fallbackBehaviour == null && !IsUiComponent(behaviour))
                            fallbackBehaviour = behaviour;

                        var typeName = behaviour.GetType().Name ?? string.Empty;
                        var questOrTaskType =
                            typeName.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            typeName.IndexOf("Task", StringComparison.OrdinalIgnoreCase) >= 0;

                        if (questOrTaskType)
                            SceneBehaviours.Add(behaviour);

                        if (typeName.IndexOf("ExperienceTrigger", StringComparison.OrdinalIgnoreCase) >= 0)
                            RegisterQuestWorldIds(behaviour, ExperienceTriggers);
                        else if (typeName.IndexOf("PlaceItemTrigger", StringComparison.OrdinalIgnoreCase) >= 0)
                            RegisterQuestWorldIds(behaviour, PlaceItemTriggers);

                        if (IsQuestWorldComponent(behaviour, typeName))
                            RegisterQuestWorldIds(behaviour, QuestTriggersById);

                    }

                    if (fallbackBehaviour != null)
                        RegisterQuestSceneFallbackNames(fallbackBehaviour);
                }

                if (SceneScanStack.Count == 0)
                {
                    _sceneScanComplete = true;
                    _questMarkersDirty = true;
                    SceneScanRoots.Clear();
                    SceneRootScratch.Clear();
                    SceneScanComponents.Clear();

                    _nextMarkerRefresh = 0f;
                    if (Plugin.IsDebugLoggingEnabled)
                        Plugin.Debug("Compass incremental raid-scene index complete. Quest controllers=" +
                                     SceneBehaviours.Count + ", quest ids=" + QuestTriggersById.Count);
                    return true;
                }

                return false;
            }
            catch
            {
                _cachedSceneHandle = int.MinValue;
                _cachedRaidSceneSignature = 0;
                _sceneScanLastFrame = -1;
                _sceneScanComplete = false;
                SceneScanRoots.Clear();
                SceneRootScratch.Clear();
                SceneScanStack.Clear();
                SceneScanComponents.Clear();
                SceneBehaviours.Clear();
                ExperienceTriggers.Clear();
                PlaceItemTriggers.Clear();
                QuestTriggersById.Clear();
                QuestWorldTargetsById.Clear();
                QuestWorldResolveScratchIds.Clear();
                QuestSceneNameFallback.Clear();
                QuestFallbackIndexedTransforms.Clear();
                TransitScenePoints.Clear();
                TransitSceneObjectIds.Clear();
                StaticTransitSceneNameCache.Clear();
                return false;
            }
        }

        private static void TryBuildNativeQuestTriggerIndex(float now, bool force)
        {
            if (_nativeQuestTriggerIndexAttempts >= MaxNativeQuestTriggerIndexAttempts ||
                (!force && now < _nextNativeQuestTriggerIndexRetry))
                return;

            _nativeQuestTriggerIndexAttempts++;
            _nextNativeQuestTriggerIndexRetry = now + NativeQuestTriggerIndexRetryInterval;

            TriggerWithId[] triggers;
            try
            {

                triggers = UnityEngine.Object.FindObjectsByType<TriggerWithId>(FindObjectsSortMode.None);
            }
            catch
            {
                return;
            }

            if (triggers == null || triggers.Length == 0)
                return;

            var usable = 0;
            var newlyObserved = 0;
            for (var i = 0; i < triggers.Length; i++)
            {
                var trigger = triggers[i];
                if (trigger == null || trigger.gameObject == null || string.IsNullOrWhiteSpace(trigger.Id))
                    continue;

                usable++;
                try
                {
                    if (NativeQuestTriggerInstanceIds.Add(trigger.GetInstanceID()))
                        newlyObserved++;
                }
                catch { }

                RegisterQuestWorldId(QuestTriggersById, trigger.Id, trigger);
            }

            if (usable <= 0)
            {
                _nativeQuestTriggerStablePasses = 0;
                return;
            }

            if (newlyObserved > 0)
            {
                _nativeQuestTriggerStablePasses = 0;
            }
            else if (now >= _raidActivatedAt + NativeQuestTriggerEarlyStopAfterSeconds)
            {
                _nativeQuestTriggerStablePasses++;
                if (_nativeQuestTriggerStablePasses >= NativeQuestTriggerStablePassesToStop)
                {

                    _nativeQuestTriggerIndexAttempts = MaxNativeQuestTriggerIndexAttempts;
                }
            }

            if (newlyObserved > 0)
            {
                _questMarkerCacheBuilt = false;
                _questMarkersDirty = true;
                _nextMarkerRefresh = 0f;
            }

            if (Plugin.IsDebugLoggingEnabled && newlyObserved > 0)
                Plugin.Debug("Compass native quest trigger convergence: usable=" + usable +
                             ", new=" + newlyObserved +
                             ", pass=" + _nativeQuestTriggerIndexAttempts +
                             ", ids=" + QuestWorldTargetsById.Count);
        }

        private static void RegisterQuestSceneFallbackNames(MonoBehaviour behaviour)
        {
            if (behaviour == null || behaviour.gameObject == null || IsUiComponent(behaviour))
                return;

            var transform = behaviour.transform;
            for (var depth = 0; transform != null && depth < 8; depth++, transform = transform.parent)
            {
                var transformId = transform.GetInstanceID();
                if (!QuestFallbackIndexedTransforms.Add(transformId))
                    break;

                var objectName = transform.gameObject != null ? transform.gameObject.name : string.Empty;
                if (!IsUsefulQuestWorldId(objectName))
                    continue;

                var normalized = NormalizeQuestWorldId(objectName);
                if (normalized.Length >= 3 && !QuestSceneNameFallback.ContainsKey(normalized))
                    QuestSceneNameFallback[normalized] = behaviour;

                var simplified = SimplifyQuestWorldId(normalized);
                if (simplified.Length >= 3 && !QuestSceneNameFallback.ContainsKey(simplified))
                    QuestSceneNameFallback[simplified] = behaviour;
            }
        }

        private static bool IsQuestWorldComponent(MonoBehaviour behaviour, string typeName)
        {
            if (behaviour == null || behaviour.gameObject == null || IsUiComponent(behaviour))
                return false;

            return typeName.IndexOf("Trigger", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Zone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Place", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Location", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Beacon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Flare", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Signal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Jammer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Objective", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void RegisterQuestWorldIds(MonoBehaviour behaviour, Dictionary<string, MonoBehaviour> destination)
        {
            if (behaviour == null || destination == null)
                return;

            for (var i = 0; i < QuestWorldIdMemberNames.Length; i++)
            {
                var value = ReadMember(behaviour, QuestWorldIdMemberNames[i]);
                if (value == null)
                    continue;

                QuestTargetScratch.Clear();
                FillStringSet(value, QuestTargetScratch);
                foreach (var id in QuestTargetScratch)
                    RegisterQuestWorldId(destination, id, behaviour);
            }

            var transform = behaviour.transform;
            for (var depth = 0; transform != null && depth < 8; depth++, transform = transform.parent)
            {
                var objectName = transform.gameObject != null ? transform.gameObject.name : string.Empty;
                RegisterQuestWorldId(destination, objectName, behaviour);
            }
        }

        private static void RegisterQuestWorldId(Dictionary<string, MonoBehaviour> destination, string value, MonoBehaviour behaviour)
        {
            if (destination == null || behaviour == null || !IsUsefulQuestWorldId(value))
                return;

            var exact = value.Trim();
            destination[exact] = behaviour;
            RegisterQuestWorldTargetMulti(exact, behaviour);

            var normalized = NormalizeQuestWorldId(exact);
            if (normalized.Length >= 3)
            {
                destination[normalized] = behaviour;
                RegisterQuestWorldTargetMulti(normalized, behaviour);
            }

            var simplified = SimplifyQuestWorldId(normalized);
            if (simplified.Length >= 3 && !string.Equals(simplified, normalized, StringComparison.Ordinal))
            {
                destination[simplified] = behaviour;
                RegisterQuestWorldTargetMulti(simplified, behaviour);
            }
        }

        private static void RegisterQuestWorldTargetMulti(string key, MonoBehaviour behaviour)
        {
            if (string.IsNullOrWhiteSpace(key) || behaviour == null)
                return;

            if (!QuestWorldTargetsById.TryGetValue(key, out var list))
            {
                list = new List<MonoBehaviour>(2);
                QuestWorldTargetsById[key] = list;
            }

            for (var i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], behaviour))
                    return;
            }

            list.Add(behaviour);
        }

        private static string NormalizeQuestWorldId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var chars = new char[value.Length];
            var count = 0;
            for (var i = 0; i < value.Length; i++)
            {
                var c = char.ToLowerInvariant(value[i]);
                if (char.IsLetterOrDigit(c))
                    chars[count++] = c;
            }
            return count > 0 ? new string(chars, 0, count) : string.Empty;
        }

        private static string SimplifyQuestWorldId(string normalized)
        {
            if (string.IsNullOrWhiteSpace(normalized))
                return string.Empty;

            var value = normalized;
            for (var pass = 0; pass < 3; pass++)
            {
                var changed = false;
                for (var i = 0; i < QuestWorldDecoratorTokens.Length; i++)
                {
                    var token = QuestWorldDecoratorTokens[i];
                    if (value.Length > token.Length + 2 && value.EndsWith(token, StringComparison.Ordinal))
                    {
                        value = value.Substring(0, value.Length - token.Length);
                        changed = true;
                        break;
                    }
                    if (value.Length > token.Length + 2 && value.StartsWith(token, StringComparison.Ordinal))
                    {
                        value = value.Substring(token.Length);
                        changed = true;
                        break;
                    }
                }
                if (!changed)
                    break;
            }
            return value;
        }

        private static bool TryResolveQuestWorldTarget(string target, out MonoBehaviour behaviour)
        {
            behaviour = null;
            if (string.IsNullOrWhiteSpace(target))
                return false;

            if (ExperienceTriggers.TryGetValue(target, out behaviour) ||
                PlaceItemTriggers.TryGetValue(target, out behaviour) ||
                QuestTriggersById.TryGetValue(target, out behaviour))
                return behaviour != null;

            var normalized = NormalizeQuestWorldId(target);
            if (!string.IsNullOrWhiteSpace(normalized) && QuestTriggersById.TryGetValue(normalized, out behaviour))
                return behaviour != null;

            var simplified = SimplifyQuestWorldId(normalized);
            if (!string.IsNullOrWhiteSpace(simplified) &&
                QuestTriggersById.TryGetValue(simplified, out behaviour) && behaviour != null)
                return true;

            if (_sceneScanComplete)
            {
                EnsureQuestSceneNameFallbackIndex();
                if (!string.IsNullOrWhiteSpace(normalized) &&
                    QuestSceneNameFallback.TryGetValue(normalized, out behaviour) && behaviour != null)
                    return true;
                if (!string.IsNullOrWhiteSpace(simplified) &&
                    QuestSceneNameFallback.TryGetValue(simplified, out behaviour) && behaviour != null)
                    return true;
            }

            behaviour = null;
            return false;
        }

        private static void EnsureQuestSceneNameFallbackIndex()
        {

        }

        private static bool IsUsefulQuestWorldId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            var text = value.Trim();
            return text.Length >= 3 && text.Length <= 160 &&
                   text.IndexOf("UnityEngine", StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static bool IsUiComponent(Component component)
        {
            if (component == null)
                return false;
            try
            {
                if (component.transform is RectTransform)
                    return true;

                var ns = component.GetType().Namespace ?? string.Empty;
                if (ns.IndexOf(".UI", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    ns.StartsWith("UnityEngine.UI", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch { }
            return false;
        }

        private static bool ContainsTransitUiToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            for (var i = 0; i < TransitUiRejectTokens.Length; i++)
            {
                if (value.IndexOf(TransitUiRejectTokens[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        internal static void NotifyQuestTriggerRegistered(TriggerWithId trigger)
        {
            if (trigger == null || trigger.gameObject == null || string.IsNullOrWhiteSpace(trigger.Id))
                return;

            if (!_raidActive)
                return;

            RegisterQuestWorldId(QuestTriggersById, trigger.Id, trigger);
            try { NativeQuestTriggerInstanceIds.Add(trigger.GetInstanceID()); } catch { }

            _questMarkerCacheBuilt = false;
            _questMarkersDirty = true;
            _nextMarkerRefresh = 0f;

            if (Plugin.IsDebugLoggingEnabled)
                Plugin.Debug("Dynamic quest trigger registered: " + trigger.Id +
                             " [" + trigger.GetType().Name + "]");
        }

        internal static void SetTransitTimerUiHookAvailable(bool available)
        {
            _transitTimerUiHookAvailable = available;
            if (!available)
                StrictTransitPointsById.Clear();
        }

        internal static void NotifyTransitTimerPoints(Il2CppSystem.Collections.Generic.IEnumerable<TransitPoint> transitPoints, bool eventPlayer)
        {
            if (transitPoints == null)
                return;

            var changed = false;
            var received = 0;
            var enumerator = transitPoints.GetEnumerator();
            while (enumerator != null && enumerator.MoveNext())
            {
                var point = enumerator.Current;
                if (point == null)
                    continue;

                try
                {

                    var id = point.parameters.id;
                    if (point.parameters.events && !eventPlayer)
                    {
                        if (StrictTransitPointsById.Remove(id))
                            changed = true;
                        continue;
                    }

                    StrictTransitPointsById[id] = point;
                    received++;
                    changed = true;
                }
                catch
                {

                }
            }

            if (!changed)
                return;

            _transitMarkerCacheDirty = true;
            _transitMarkerCacheBuilt = false;
            _nextMarkerRefresh = 0f;

            if (Plugin.IsDebugLoggingEnabled)
                Plugin.Debug("Transit SetTransits captured: " + received +
                             " point(s), cache=" + StrictTransitPointsById.Count);
        }

        private static string ResolveStrictTransitPointLabel(TransitPoint point)
        {
            if (point == null)
                return "TRANSIT";

            string description = string.Empty;
            string target = string.Empty;
            try
            {
                description = point.parameters.description ?? string.Empty;
                target = point.parameters.target ?? string.Empty;
            }
            catch { }

            if (!string.IsNullOrWhiteSpace(description))
            {
                var localized = CombatIntrospection.LocalizeHudText(description);
                var cleaned = CleanMarkerName(localized, CompassMarkerKind.Transit);
                if (!string.IsNullOrWhiteSpace(cleaned) &&
                    !IsGenericTransitLabel(cleaned) &&
                    !LooksLikeInternalTransitName(cleaned))
                    return cleaned;
            }

            var destination = FriendlyLocationName(target);
            if (!string.IsNullOrWhiteSpace(destination))
                return "Transit to " + destination;

            if (!string.IsNullOrWhiteSpace(target))
            {
                var localizedTarget = CombatIntrospection.LocalizeHudText(target);
                var cleanedTarget = CleanMarkerName(localizedTarget, CompassMarkerKind.Transit);
                if (!string.IsNullOrWhiteSpace(cleanedTarget) && !IsGenericTransitLabel(cleanedTarget))
                    return cleanedTarget;
            }

            return "TRANSIT";
        }

        private static void AddTransitMarkers(GameWorld world)
        {
            if (!_transitTimerUiHookAvailable || StrictTransitPointsById.Count == 0)
            {
                if (Plugin.IsDebugLoggingEnabled && _transitTimerUiHookAvailable)
                    Plugin.Debug("Compass transit: waiting for EFT ExtractionTimersPanel.SetTransits");
                return;
            }

            var before = _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;

            foreach (var pair in StrictTransitPointsById)
            {
                var point = pair.Value;
                if (point == null)
                    continue;

                try
                {
                    var position = point.transform.position;
                    var label = ResolveStrictTransitPointLabel(point);
                    AddMarker(CompassMarkerKind.Transit, label, position, true,
                        CompassMarkerState.Unknown, point);
                }
                catch
                {

                }
            }

            if (Plugin.IsDebugLoggingEnabled)
            {
                var after = _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;
                Plugin.Debug("Compass strict transit markers added: " + Math.Max(0, after - before) +
                             " from " + StrictTransitPointsById.Count + " cached TransitPoint(s)");
            }
        }

        private static bool ContainsTransitWord(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   (value.IndexOf("transit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    value.IndexOf("transition", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string InferTransitDestinationFromSimpleMembers(object instance)
        {
            if (instance == null)
                return string.Empty;

            try
            {
                var type = instance.GetType();
                var properties = type.GetProperties(AnyInstance);
                var inspected = 0;
                for (var i = 0; i < properties.Length && inspected < 48; i++)
                {
                    var property = properties[i];
                    if (property == null || property.GetIndexParameters().Length != 0)
                        continue;

                    var propertyType = property.PropertyType;
                    if (propertyType != typeof(string) && !propertyType.IsEnum)
                        continue;

                    inspected++;
                    object value;
                    try { value = property.GetValue(instance, null); }
                    catch { continue; }

                    var destination = InferTransitDestinationFromText(value != null ? value.ToString() : string.Empty);
                    if (!string.IsNullOrWhiteSpace(destination))
                        return destination;
                }

                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length && inspected < 96; i++)
                {
                    var field = fields[i];
                    if (field == null)
                        continue;

                    var fieldType = field.FieldType;
                    if (fieldType != typeof(string) && !fieldType.IsEnum)
                        continue;

                    inspected++;
                    object value;
                    try { value = field.GetValue(instance); }
                    catch { continue; }

                    var destination = InferTransitDestinationFromText(value != null ? value.ToString() : string.Empty);
                    if (!string.IsNullOrWhiteSpace(destination))
                        return destination;
                }
            }
            catch { }

            return string.Empty;
        }

        private static string InferTransitDestinationFromText(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            var compact = raw.Trim().ToLowerInvariant()
                .Replace(" ", string.Empty)
                .Replace("-", string.Empty)
                .Replace("_", string.Empty)
                .Replace(".", string.Empty)
                .Replace("/", string.Empty);

            if (!string.Equals(_currentRaidMapKey, "factory", StringComparison.OrdinalIgnoreCase) &&
                (compact.Contains("factory4") || compact.Contains("factory")))
                return "Factory";

            if (!string.Equals(_currentRaidMapKey, "customs", StringComparison.OrdinalIgnoreCase) &&
                (compact.Contains("bigmap") || compact.Contains("customs")))
                return "Customs";

            if (!string.Equals(_currentRaidMapKey, "woods", StringComparison.OrdinalIgnoreCase) &&
                compact.Contains("woods"))
                return "Woods";

            if (!string.Equals(_currentRaidMapKey, "lighthouse", StringComparison.OrdinalIgnoreCase) &&
                compact.Contains("lighthouse"))
                return "Lighthouse";

            if (!string.Equals(_currentRaidMapKey, "shoreline", StringComparison.OrdinalIgnoreCase) &&
                compact.Contains("shoreline"))
                return "Shoreline";

            if (!string.Equals(_currentRaidMapKey, "reserve", StringComparison.OrdinalIgnoreCase) &&
                (compact.Contains("rezervbase") || compact.Contains("reserve")))
                return "Reserve";

            if (!string.Equals(_currentRaidMapKey, "interchange", StringComparison.OrdinalIgnoreCase) &&
                compact.Contains("interchange"))
                return "Interchange";

            if (!string.Equals(_currentRaidMapKey, "laboratory", StringComparison.OrdinalIgnoreCase) &&
                (compact.Contains("laboratory") || compact.Contains("thelab") || compact == "labs" ||
                 compact.Contains("tolabs")))
                return "Labs";

            if (!string.Equals(_currentRaidMapKey, "streets", StringComparison.OrdinalIgnoreCase) &&
                (compact.Contains("tarkovstreets") || compact.Contains("streetsoftarkov") ||
                 compact.Contains("streets")))
                return "Streets";

            if (!string.Equals(_currentRaidMapKey, "groundzero", StringComparison.OrdinalIgnoreCase) &&
                (compact.Contains("sandboxhigh") || compact.Contains("sandbox") ||
                 compact.Contains("groundzero")))
                return "Ground Zero";

            if (!string.Equals(_currentRaidMapKey, "labyrinth", StringComparison.OrdinalIgnoreCase) &&
                compact.Contains("labyrinth"))
                return "Labyrinth";

            if (!string.Equals(_currentRaidMapKey, "terminal", StringComparison.OrdinalIgnoreCase) &&
                compact.Contains("terminal"))
                return "Terminal";

            if (!string.Equals(_currentRaidMapKey, "icebreaker", StringComparison.OrdinalIgnoreCase) &&
                compact.Contains("icebreaker"))
                return "Icebreaker";

            return string.Empty;
        }

        private static void TryAddTransit(object source, Player player, string sourceName, bool trustedRuntimePoint)
        {
            TryAddTransit(source, player, sourceName, trustedRuntimePoint, false);
        }

        private static void TryAddTransit(object source, Player player, string sourceName,
            bool trustedRuntimePoint, bool selectedByEftTimerUi)
        {
            if (!TryResolveRuntimeTransit(source, trustedRuntimePoint, out var point, out var settings, out var destinationRaw, out var position))
                return;

            if (!selectedByEftTimerUi && !IsTransitRuntimeAvailable(source, point, player))
                return;

            var name = ResolveRuntimeTransitName(source, point, settings, destinationRaw, position, trustedRuntimePoint);
            if (string.IsNullOrWhiteSpace(name))
                return;

            if (Plugin.IsDebugLoggingEnabled)
                Plugin.Debug("Compass transit marker [" + sourceName + "]: " + name +
                             (string.IsNullOrWhiteSpace(destinationRaw) ? string.Empty : " -> " + destinationRaw));

            AddMarker(CompassMarkerKind.Transit, name, position, true);
        }

        private static bool TryResolveRuntimeTransit(object source, bool trustedRuntimePoint, out object point, out object settings,
            out string destination, out Vector3 position)
        {
            point = null;
            settings = null;
            destination = string.Empty;
            position = Vector3.zero;
            if (source == null)
                return false;

            var candidates = new object[]
            {
                source,
                ReadMember(source, "TransitPoint"),
                ReadMember(source, "Point"),
                ReadMember(source, "LocationTransition"),
                ReadMember(source, "ExfiltrationPoint"),
                ReadMember(source, "Data")
            };

            for (var i = 0; i < candidates.Length; i++)
            {
                var candidate = candidates[i];
                if (candidate == null)
                    continue;
                if (candidate is Component component && IsUiComponent(component))
                    continue;

                var candidateSettings =
                    ReadMember(candidate, "parameters") ?? ReadMember(candidate, "Parameters") ??
                    ReadMember(source, "parameters") ?? ReadMember(source, "Parameters") ??
                    ReadMember(candidate, "Settings") ?? ReadMember(source, "Settings");
                var destinationText = ResolveTransitDestinationText(source, candidate, candidateSettings);

                if (!trustedRuntimePoint && string.IsNullOrWhiteSpace(destinationText))
                    continue;

                Vector3 resolvedPosition;
                if (!TryGetPosition(candidate, out resolvedPosition) &&
                    !TryGetPosition(source, out resolvedPosition))
                    continue;

                point = candidate;
                settings = candidateSettings;
                destination = string.IsNullOrWhiteSpace(destinationText) ? string.Empty : destinationText.Trim();
                position = resolvedPosition;
                return true;
            }

            return false;
        }

        private static object ReadStrictTransitDestination(object source)
        {
            if (source == null)
                return null;

            return ReadMember(source, "destinationLocation") ??
                   ReadMember(source, "DestinationLocation") ??
                   ReadMember(source, "destinationLocationId") ??
                   ReadMember(source, "DestinationLocationId") ??
                   ReadMember(source, "DestinationLocationID") ??
                   ReadMember(source, "targetLocation") ??
                   ReadMember(source, "TargetLocation") ??
                   ReadMember(source, "targetLocationId") ??
                   ReadMember(source, "TargetLocationId") ??
                   ReadMember(source, "TargetLocationID") ??
                   ReadMember(source, "destinationMap") ??
                   ReadMember(source, "DestinationMap") ??
                   ReadMember(source, "destinationMapId") ??
                   ReadMember(source, "DestinationMapId") ??
                   ReadMember(source, "DestinationMapID") ??
                   ReadMember(source, "targetMap") ??
                   ReadMember(source, "TargetMap") ??
                   ReadMember(source, "targetMapId") ??
                   ReadMember(source, "TargetMapId") ??
                   ReadMember(source, "TargetMapID");
        }

        private static string ResolveTransitDestinationText(object source, object point, object settings)
        {

            var parameterTarget = ReadTransitParametersDestination(settings);
            if (IsUsableTransitDestination(parameterTarget))
                return parameterTarget.Trim();

            var value =
                ReadStrictTransitDestination(settings) ??
                ReadStrictTransitDestination(point) ??
                ReadStrictTransitDestination(source);

            var text = TransitValueToString(value);
            if (IsUsableTransitDestination(text))
                return text.Trim();

            text = FindDestinationLikeMemberValue(settings);
            if (IsUsableTransitDestination(text))
                return text.Trim();

            text = FindDestinationLikeMemberValue(point);
            if (IsUsableTransitDestination(text))
                return text.Trim();

            text = FindDestinationLikeMemberValue(source);
            return IsUsableTransitDestination(text) ? text.Trim() : string.Empty;
        }

        private static string ReadTransitParametersDestination(object settings)
        {
            if (settings == null)
                return string.Empty;

            try
            {
                var typeName = settings.GetType().Name ?? string.Empty;
                var looksLikeParameters =
                    typeName.IndexOf("TransitParameters", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (ReadMember(settings, "description") != null &&
                     ReadMember(settings, "target") != null);
                if (!looksLikeParameters)
                    return string.Empty;

                return TransitValueToString(
                    ReadMember(settings, "target") ?? ReadMember(settings, "Target"));
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string FindDestinationLikeMemberValue(object instance)
        {
            if (instance == null)
                return string.Empty;

            try
            {
                var type = instance.GetType();
                var properties = type.GetProperties(AnyInstance);
                for (var i = 0; i < properties.Length; i++)
                {
                    var property = properties[i];
                    if (property == null || property.GetIndexParameters().Length != 0 ||
                        !IsDestinationLikeMemberName(property.Name))
                        continue;

                    object value;
                    try { value = property.GetValue(instance, null); }
                    catch { continue; }

                    var text = TransitValueToString(value);
                    if (IsUsableTransitDestination(text))
                        return text;
                }

                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    if (field == null || !IsDestinationLikeMemberName(field.Name))
                        continue;

                    object value;
                    try { value = field.GetValue(instance); }
                    catch { continue; }

                    var text = TransitValueToString(value);
                    if (IsUsableTransitDestination(text))
                        return text;
                }
            }
            catch { }

            return string.Empty;
        }

        private static bool IsDestinationLikeMemberName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            var normalized = name.Replace("_", string.Empty);
            return normalized.IndexOf("destinationlocation", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   normalized.IndexOf("destinationmap", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   normalized.IndexOf("targetlocation", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   normalized.IndexOf("targetmap", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   normalized.IndexOf("transitdestination", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   normalized.IndexOf("transitiondestination", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsUsableTransitDestination(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || IsInvalidTransitDestinationText(value))
                return false;

            var destinationMap = CanonicalMapKey(value);
            if (string.IsNullOrWhiteSpace(destinationMap))
                return false;

            return string.IsNullOrWhiteSpace(_currentRaidMapKey) ||
                   !string.Equals(destinationMap, _currentRaidMapKey, StringComparison.OrdinalIgnoreCase);
        }

        private static string TransitValueToString(object value)
        {
            if (value == null)
                return string.Empty;
            if (value is string direct)
                return direct.Trim();

            var nested = ReadStringMember(value,
                "destinationLocation", "DestinationLocation",
                "TargetLocation", "targetLocation",
                "SceneName", "sceneName", "Name", "ShortName", "Id", "ID");
            if (!string.IsNullOrWhiteSpace(nested))
                return nested.Trim();

            try
            {
                var rendered = CombatIntrospection.SafeToString(value);
                var type = value.GetType();
                if (!string.IsNullOrWhiteSpace(rendered) &&
                    !string.Equals(rendered, type.Name, StringComparison.Ordinal) &&
                    !string.Equals(rendered, type.FullName, StringComparison.Ordinal))
                    return rendered.Trim();
            }
            catch { }
            return string.Empty;
        }

        private static bool IsInvalidTransitDestinationText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return true;

            var text = value.Trim();
            if (ContainsTransitUiToken(text) ||
                text.IndexOf("GameWorld", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("GClass", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("Controller", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("Manager", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("System.", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("UnityEngine", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            return false;
        }

        private static bool IsTransitRuntimeAvailable(object source, object point, Player player)
        {
            var settings = ReadMember(point, "parameters") ?? ReadMember(point, "Parameters") ??
                           ReadMember(source, "parameters") ?? ReadMember(source, "Parameters") ??
                           ReadMember(point, "Settings") ?? ReadMember(source, "Settings");

            var active = TryReadBoolMember(point, "IsActive", "Available", "Enabled", "IsAvailable") ??
                         TryReadBoolMember(source, "IsActive", "Available", "Enabled", "IsAvailable") ??
                         TryReadBoolMember(settings, "IsActive", "Available", "Enabled", "IsAvailable");
            if (active.HasValue && !active.Value)
                return false;

            var status = ReadMember(point, "Status") ?? ReadMember(source, "Status") ?? ReadMember(settings, "Status");
            var statusText = status != null ? status.ToString() : string.Empty;
            if (statusText.IndexOf("Closed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Disabled", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Unavailable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("NotPresent", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Locked", StringComparison.OrdinalIgnoreCase) >= 0)
                return false;

            if (player != null)
            {
                var check =
                    TryInvoke(point, "CanUse", player) ??
                    TryInvoke(point, "CanTransit", player) ??
                    TryInvoke(point, "IsAvailable", player) ??
                    TryInvoke(source, "CanUse", player) ??
                    TryInvoke(source, "CanTransit", player) ??
                    TryInvoke(point, "CanUse", player.Profile) ??
                    TryInvoke(point, "CanTransit", player.Profile);
                if (check is bool allowed && !allowed)
                    return false;
            }

            return true;
        }

        private static string ResolveRuntimeTransitName(object source, object point, object settings,
            string destinationRaw, Vector3 position, bool trustedRuntimePoint)
        {
            var cacheKey = BuildTransitNameCacheKey(source, point, settings, position);
            if (!string.IsNullOrEmpty(cacheKey) &&
                TransitResolvedNameCache.TryGetValue(cacheKey, out var cachedName) &&
                !string.IsNullOrWhiteSpace(cachedName))
                return cachedName;

            var nearbyCachedName = TryGetResolvedTransitNameNearPosition(position, 36f);
            if (!string.IsNullOrWhiteSpace(nearbyCachedName))
                return nearbyCachedName;

            var rawDescription =
                ReadStringMember(settings, "description", "Description", "displayName", "DisplayName", "LocalizedName") ??
                ReadStringMember(point, "description", "Description", "displayName", "DisplayName", "LocalizedName") ??
                ReadStringMember(source, "description", "Description", "displayName", "DisplayName", "LocalizedName");

            var description = CleanRuntimeTransitDisplayText(rawDescription);

            var destination = ResolveStrictTransitDestinationDisplayName(destinationRaw);

            if ((string.IsNullOrWhiteSpace(destination) || IsGenericTransitLabel(description)) &&
                TryResolveTransitMetadataFromRaid(source, point, settings, position,
                    out var resolvedDescription, out var resolvedDestination))
            {
                if (string.IsNullOrWhiteSpace(description) || IsGenericTransitLabel(description))
                    description = CleanRuntimeTransitDisplayText(resolvedDescription);

                if (string.IsNullOrWhiteSpace(destination))
                    destination = ResolveStrictTransitDestinationDisplayName(resolvedDestination);
            }

            if (string.IsNullOrWhiteSpace(destination))
                destination = InferTransitDestinationFromIdentifiers(settings, point, source);

            if (string.IsNullOrWhiteSpace(destination))
                destination = InferTransitDestinationFromRuntimeGraph(settings, point, source);

            if (string.IsNullOrWhiteSpace(destination))
                destination = InferTransitDestinationFromNearbyExtract(position);

            string result = null;

            if (!string.IsNullOrWhiteSpace(description) && !IsGenericTransitLabel(description))
                result = EnsureTransitPrefix(description);

            if (string.IsNullOrWhiteSpace(result) && !string.IsNullOrWhiteSpace(destination))
                result = "Transit to " + destination;

            if (string.IsNullOrWhiteSpace(result))
            {
                var explicitName =
                    ReadStringMember(settings, "PointName", "TransitName", "Name", "Identifier", "Id", "ID") ??
                    ReadStringMember(point, "PointName", "TransitName", "Name", "Identifier", "Id", "ID") ??
                    ReadStringMember(source, "PointName", "TransitName", "Name", "Identifier", "Id", "ID");
                var cleanedName = CleanRuntimeTransitDisplayText(explicitName);
                if (!string.IsNullOrWhiteSpace(cleanedName) && !IsGenericTransitLabel(cleanedName))
                    result = EnsureTransitPrefix(cleanedName);
            }

            if (string.IsNullOrWhiteSpace(result))
                result = trustedRuntimePoint ? "TRANSIT" : string.Empty;

            if (Plugin.IsDebugLoggingEnabled && string.Equals(result, "TRANSIT", StringComparison.OrdinalIgnoreCase))
            {
                Plugin.Debug("Compass transit unresolved: map=" + _currentRaidMapKey +
                             ", id=" + (ReadStringMember(settings, "Identifier", "Id", "Name", "connectedIdentifier") ?? "<none>") +
                             ", pos=" + position);
            }

            if (!string.IsNullOrWhiteSpace(result) &&
                !string.Equals(result, "TRANSIT", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(cacheKey))
                    TransitResolvedNameCache[cacheKey] = result;
                RememberResolvedTransitName(position, result);
            }

            return result;
        }

        private static string TryGetResolvedTransitNameNearPosition(Vector3 position, float radiusMeters)
        {
            var maxSqr = Mathf.Max(1f, radiusMeters * radiusMeters);
            var bestSqr = maxSqr;
            var bestName = string.Empty;
            for (var i = 0; i < ResolvedTransitNamesByPosition.Count; i++)
            {
                var item = ResolvedTransitNamesByPosition[i];
                if (string.IsNullOrWhiteSpace(item.Name))
                    continue;
                var sqr = (item.Position - position).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    bestName = item.Name;
                }
            }
            return bestName;
        }

        private static void RememberResolvedTransitName(Vector3 position, string name)
        {
            if (string.IsNullOrWhiteSpace(name) || IsGenericTransitLabel(name))
                return;

            const float mergeRadiusSqr = 20f * 20f;
            for (var i = 0; i < ResolvedTransitNamesByPosition.Count; i++)
            {
                var item = ResolvedTransitNamesByPosition[i];
                if ((item.Position - position).sqrMagnitude > mergeRadiusSqr)
                    continue;
                item.Position = position;
                item.Name = name;
                ResolvedTransitNamesByPosition[i] = item;
                return;
            }

            if (ResolvedTransitNamesByPosition.Count >= 24)
                ResolvedTransitNamesByPosition.RemoveAt(0);
            ResolvedTransitNamesByPosition.Add(new ResolvedTransitNameAtPosition { Position = position, Name = name });
        }

        private static string InferTransitDestinationFromIdentifiers(params object[] roots)
        {
            if (roots == null)
                return string.Empty;

            for (var i = 0; i < roots.Length; i++)
            {
                var value = roots[i];
                if (value == null)
                    continue;

                var candidates = new[]
                {
                    ReadStringMember(value, "connectedIdentifier", "ConnectedIdentifier"),
                    ReadStringMember(value, "Identifier", "identifier"),
                    ReadStringMember(value, "PointName", "TransitName", "Name"),
                    ReadStringMember(value, "Id", "ID")
                };

                for (var c = 0; c < candidates.Length; c++)
                {
                    var candidate = candidates[c];
                    if (string.IsNullOrWhiteSpace(candidate))
                        continue;

                    var route = MapTransitDestinationFromNearbyExfil(_currentRaidMapKey, candidate);
                    if (!string.IsNullOrWhiteSpace(route))
                        return route;

                    route = InferTransitDestinationFromText(candidate);
                    if (!string.IsNullOrWhiteSpace(route))
                        return route;
                }
            }

            return string.Empty;
        }

        private static string InferTransitDestinationFromRuntimeGraph(params object[] roots)
        {
            if (roots == null || roots.Length == 0)
                return string.Empty;

            var visited = new HashSet<object>();
            var inspected = 0;

            for (var i = 0; i < roots.Length; i++)
            {
                var result = SearchTransitDestinationGraph(roots[i], 0, visited, ref inspected);
                if (!string.IsNullOrWhiteSpace(result))
                    return result;
                if (inspected >= 192)
                    break;
            }

            return string.Empty;
        }

        private static string SearchTransitDestinationGraph(object value, int depth,
            HashSet<object> visited, ref int inspected)
        {
            if (value == null || depth > 3 || inspected >= 192)
                return string.Empty;

            if (value is string text)
                return InferTransitDestinationFromText(text);

            var type = value.GetType();
            if (type.IsEnum)
                return InferTransitDestinationFromText(value.ToString());
            if (type.IsPrimitive || type == typeof(decimal))
                return string.Empty;

            if (!type.IsValueType)
            {
                if (!visited.Add(value))
                    return string.Empty;
            }

            inspected++;

            var direct = InferTransitDestinationFromSimpleMembers(value);
            if (!string.IsNullOrWhiteSpace(direct))
                return direct;

            if (depth >= 3)
                return string.Empty;

            if (value is IDictionary dictionary)
            {
                foreach (DictionaryEntry pair in dictionary)
                {
                    if (inspected >= 192)
                        break;
                    var result = SearchTransitDestinationGraph(pair.Value, depth + 1, visited, ref inspected);
                    if (!string.IsNullOrWhiteSpace(result))
                        return result;
                }
                return string.Empty;
            }

            if (value is IEnumerable enumerable && !(value is Component) && !(value is GameObject))
            {
                var count = 0;
                foreach (var item in enumerable)
                {
                    if (inspected >= 192 || count++ >= 48)
                        break;
                    var result = SearchTransitDestinationGraph(item, depth + 1, visited, ref inspected);
                    if (!string.IsNullOrWhiteSpace(result))
                        return result;
                }
                return string.Empty;
            }

            if (value is UnityEngine.Object)
                return string.Empty;

            try
            {
                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length && inspected < 192; i++)
                {
                    var field = fields[i];
                    if (field == null)
                        continue;

                    var fieldType = field.FieldType;
                    if (fieldType.IsPrimitive || fieldType == typeof(decimal))
                        continue;

                    object nested;
                    try { nested = field.GetValue(value); }
                    catch { continue; }

                    var result = SearchTransitDestinationGraph(nested, depth + 1, visited, ref inspected);
                    if (!string.IsNullOrWhiteSpace(result))
                        return result;
                }
            }
            catch { }

            return string.Empty;
        }

        private static string InferTransitDestinationFromNearbyExtract(Vector3 transitPosition)
        {
            var world = _raidWorld;
            if (world == null)
                return string.Empty;

            var controller = ReadMember(world, "ExfiltrationController");
            if (controller == null)
                return string.Empty;

            var pointsObj =
                ReadMember(controller, "ExfiltrationPoints") ??
                ReadMember(controller, "ScavExfiltrationPoints");
            FillObjectList(pointsObj, TransitNearbyExfilScratch);
            if (TransitNearbyExfilScratch.Count == 0)
                return string.Empty;

            var bestDistanceSqr = float.MaxValue;
            var secondDistanceSqr = float.MaxValue;
            var bestDestination = string.Empty;

            for (var i = 0; i < TransitNearbyExfilScratch.Count; i++)
            {
                var exfil = TransitNearbyExfilScratch[i];
                if (exfil == null || !TryGetPosition(exfil, out var exfilPosition))
                    continue;

                var settings = ReadMember(exfil, "Settings");
                var exfilName =
                    ReadStringMember(settings, "Name", "Id", "ID") ??
                    ReadStringMember(exfil, "PointName", "Name", "Id", "ID");

                var destination = MapTransitDestinationFromNearbyExfil(_currentRaidMapKey, exfilName);
                if (string.IsNullOrWhiteSpace(destination))
                    continue;

                var sqr = (exfilPosition - transitPosition).sqrMagnitude;
                if (sqr < bestDistanceSqr)
                {
                    if (!string.Equals(bestDestination, destination, StringComparison.OrdinalIgnoreCase))
                        secondDistanceSqr = bestDistanceSqr;
                    bestDistanceSqr = sqr;
                    bestDestination = destination;
                }
                else if (!string.Equals(bestDestination, destination, StringComparison.OrdinalIgnoreCase) && sqr < secondDistanceSqr)
                {
                    secondDistanceSqr = sqr;
                }
            }

            if (string.IsNullOrWhiteSpace(bestDestination))
                return string.Empty;

            if (bestDistanceSqr <= 140f * 140f)
                return bestDestination;

            if (bestDistanceSqr > 340f * 340f)
                return string.Empty;

            var bestDistance = Mathf.Sqrt(bestDistanceSqr);
            if (float.IsPositiveInfinity(secondDistanceSqr) || secondDistanceSqr == float.MaxValue)
                return bestDestination;

            var secondDistance = Mathf.Sqrt(secondDistanceSqr);
            if (secondDistance - bestDistance >= 90f || bestDistance <= secondDistance * 0.68f)
                return bestDestination;

            return string.Empty;
        }

        private static string MapTransitDestinationFromNearbyExfil(string currentMap, string exfilName)
        {
            if (string.IsNullOrWhiteSpace(currentMap) || string.IsNullOrWhiteSpace(exfilName))
                return string.Empty;

            var name = NormalizeLooseTransitName(exfilName);

            switch (currentMap)
            {
                case "factory":
                    if (name.Contains("courtyardgate")) return "Customs";
                    break;

                case "woods":
                    if (name.Contains("ruafroadblock") || name.Contains("ruafgate")) return "Customs";
                    if (name.Contains("factorygate")) return "Factory";

                    break;

                case "customs":
                    if (name.Contains("militarybasecp") || name.Contains("militarybasecheckpoint") ||
                        name.Contains("militarycp")) return "Reserve";
                    if (name.Contains("trailerpark")) return "Interchange";
                    if (name.Contains("oldgasstation") || name.Contains("oldgas")) return "Factory";
                    if (name.Contains("sniperroadblock") || name.Contains("snipercheckpoint")) return "Shoreline";
                    break;

                case "shoreline":
                    if (name.Contains("pathtolighthouse") || name.Contains("lighthousepassage")) return "Lighthouse";
                    break;

                case "lighthouse":
                    if (name.Contains("roadtomilitarybase")) return "Reserve";
                    if (name.Contains("northerncheckpoint")) return "Woods";
                    if (name.Contains("pathtoshoreline")) return "Shoreline";
                    break;

                case "streets":
                    if (name.Contains("crashsite")) return "Interchange";
                    break;

                case "groundzero":
                    if (name.Contains("miraave") || name.Contains("miraavenue")) return "Streets";
                    break;
            }

            return string.Empty;
        }

        private static string NormalizeLooseTransitName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var chars = new char[value.Length];
            var count = 0;
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                if (char.IsLetterOrDigit(c))
                    chars[count++] = char.ToLowerInvariant(c);
            }
            return new string(chars, 0, count);
        }

        private static bool IsGenericTransitLabel(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return true;

            var text = value.Trim();
            return string.Equals(text, "TRANSIT", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "TRANSITION", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "Transit Point", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "トランジット", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "遷移", StringComparison.OrdinalIgnoreCase) ||
                   LooksLikeInternalTransitName(text);
        }

        private static string EnsureTransitPrefix(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var text = value.Trim();
            if (text.StartsWith("Transit to ", StringComparison.OrdinalIgnoreCase) ||
                text.StartsWith("Transition to ", StringComparison.OrdinalIgnoreCase))
                return "Transit to " + text.Substring(text.IndexOf(" to ", StringComparison.OrdinalIgnoreCase) + 4).Trim();

            if (text.StartsWith("To ", StringComparison.OrdinalIgnoreCase))
                return "Transit to " + text.Substring(3).Trim();

            if (ContainsTransitWord(text))
                return text;

            var friendlyMap = FriendlyLocationName(text);
            if (!string.IsNullOrWhiteSpace(friendlyMap))
                return "Transit to " + friendlyMap;

            return text;
        }

        private static string BuildTransitNameCacheKey(object source, object point, object settings, Vector3 position)
        {
            var id =
                ReadStringMember(settings, "connectedIdentifier", "ConnectedIdentifier", "Identifier", "identifier", "Id", "ID", "Name", "PointName", "TransitName") ??
                ReadStringMember(point, "connectedIdentifier", "ConnectedIdentifier", "Identifier", "identifier", "Id", "ID", "Name", "PointName", "TransitName") ??
                ReadStringMember(source, "connectedIdentifier", "ConnectedIdentifier", "Identifier", "identifier", "Id", "ID", "Name", "PointName", "TransitName");

            if (!string.IsNullOrWhiteSpace(id))
                return "id:" + id.Trim();

            return "pos:" + Mathf.RoundToInt(position.x * 2f) + ":" +
                   Mathf.RoundToInt(position.y * 2f) + ":" +
                   Mathf.RoundToInt(position.z * 2f);
        }

        private struct TransitMetadataMatch
        {
            internal int Score;
            internal string Description;
            internal string Destination;
        }

        private static bool TryResolveTransitMetadataFromRaid(object source, object point, object settings,
            Vector3 position, out string description, out string destination)
        {
            description = string.Empty;
            destination = string.Empty;

            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddTransitLookupIds(settings, ids);
            AddTransitLookupIds(point, ids);
            AddTransitLookupIds(source, ids);

            var best = new TransitMetadataMatch { Score = int.MinValue };
            var visited = new HashSet<object>();
            var inspected = 0;

            var world = _raidWorld;
            if (world != null)
            {
                var exfilController = ReadMember(world, "ExfiltrationController");
                var transitController =
                    ReadMember(world, "TransitController") ??
                    ReadMember(world, "TransitsController") ??
                    ReadMember(world, "TransitPointsController") ??
                    ReadMember(world, "TransitSystem");

                SearchTransitMetadataControllerRoot(exfilController, ids, position, visited, ref inspected, ref best);
                SearchTransitMetadataControllerRoot(transitController, ids, position, visited, ref inspected, ref best);

                SearchTransitMetadataRoot(ReadMember(world, "LocationData"), ids, position, 0, visited, ref inspected, ref best);
                SearchTransitMetadataRoot(ReadMember(world, "CurrentLocation"), ids, position, 0, visited, ref inspected, ref best);
                SearchTransitMetadataRoot(ReadMember(world, "RaidSettings"), ids, position, 0, visited, ref inspected, ref best);
            }

            if (best.Score < 60)
                return false;

            description = best.Description ?? string.Empty;
            destination = best.Destination ?? string.Empty;
            return !string.IsNullOrWhiteSpace(description) || !string.IsNullOrWhiteSpace(destination);
        }

        private static void AddTransitLookupIds(object value, HashSet<string> ids)
        {
            if (value == null || ids == null)
                return;

            var candidates = new[]
            {
                ReadStringMember(value, "Identifier", "identifier"),
                ReadStringMember(value, "Id", "ID"),
                ReadStringMember(value, "PointName", "TransitName", "Name"),
                ReadStringMember(value, "templateTransitId", "TemplateTransitId"),
                ReadStringMember(value, "connectedIdentifier", "ConnectedIdentifier")
            };

            for (var i = 0; i < candidates.Length; i++)
            {
                var candidate = candidates[i];
                if (!string.IsNullOrWhiteSpace(candidate) && candidate.Length <= 160)
                    ids.Add(candidate.Trim());
            }
        }

        private static bool TryGetTransitMetadataPosition(object value, out Vector3 position)
        {
            if (TryGetPosition(value, out position))
                return true;

            position = Vector3.zero;
            if (value == null)
                return false;

            try
            {
                var x = ReadNumericMember(value, "x", "X");
                var y = ReadNumericMember(value, "y", "Y");
                var z = ReadNumericMember(value, "z", "Z");

                if (Mathf.Abs(x) > 0.001f || Mathf.Abs(y) > 0.001f || Mathf.Abs(z) > 0.001f)
                {
                    position = new Vector3(x, y, z);
                    return true;
                }

                var settings = ReadMember(value, "Settings") ?? ReadMember(value, "Data");
                if (settings != null && !ReferenceEquals(settings, value))
                {
                    x = ReadNumericMember(settings, "x", "X");
                    y = ReadNumericMember(settings, "y", "Y");
                    z = ReadNumericMember(settings, "z", "Z");
                    if (Mathf.Abs(x) > 0.001f || Mathf.Abs(y) > 0.001f || Mathf.Abs(z) > 0.001f)
                    {
                        position = new Vector3(x, y, z);
                        return true;
                    }
                }
            }
            catch { }

            return false;
        }

        private static void SearchTransitMetadataControllerRoot(object controller, HashSet<string> ids,
            Vector3 runtimePosition, HashSet<object> visited, ref int inspected, ref TransitMetadataMatch best)
        {
            if (controller == null || inspected >= 512)
                return;

            EvaluateTransitMetadataCandidate(controller, ids, runtimePosition, ref best);

            try
            {
                var type = controller.GetType();
                var properties = type.GetProperties(AnyInstance);
                for (var i = 0; i < properties.Length && inspected < 512; i++)
                {
                    var property = properties[i];
                    if (property == null || property.GetIndexParameters().Length != 0)
                        continue;

                    object value;
                    try { value = property.GetValue(controller, null); }
                    catch { continue; }

                    if (value == null || value is string)
                        continue;

                    SearchTransitMetadataRoot(value, ids, runtimePosition, 1, visited, ref inspected, ref best);
                }

                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length && inspected < 512; i++)
                {
                    var field = fields[i];
                    if (field == null)
                        continue;

                    object value;
                    try { value = field.GetValue(controller); }
                    catch { continue; }

                    if (value == null || value is string)
                        continue;

                    SearchTransitMetadataRoot(value, ids, runtimePosition, 1, visited, ref inspected, ref best);
                }
            }
            catch { }
        }

        private static void SearchTransitMetadataRoot(object value, HashSet<string> ids, Vector3 runtimePosition,
            int depth, HashSet<object> visited, ref int inspected, ref TransitMetadataMatch best)
        {
            if (value == null || depth > 3 || inspected >= 512)
                return;
            if (value is string)
                return;

            var type = value.GetType();
            if (!type.IsValueType)
            {
                if (!visited.Add(value))
                    return;
            }

            inspected++;

            if (value is IDictionary dictionary)
            {
                foreach (DictionaryEntry pair in dictionary)
                {
                    if (inspected >= 512)
                        break;
                    SearchTransitMetadataRoot(pair.Value, ids, runtimePosition, depth + 1, visited, ref inspected, ref best);
                }
                return;
            }

            if (value is IEnumerable enumerable && !(value is Component))
            {
                foreach (var item in enumerable)
                {
                    if (inspected >= 512)
                        break;
                    SearchTransitMetadataRoot(item, ids, runtimePosition, depth + 1, visited, ref inspected, ref best);
                }
                return;
            }

            EvaluateTransitMetadataCandidate(value, ids, runtimePosition, ref best);

            if (depth >= 3)
                return;

            try
            {
                var properties = type.GetProperties(AnyInstance);
                for (var i = 0; i < properties.Length && inspected < 512; i++)
                {
                    var property = properties[i];
                    if (property == null || property.GetIndexParameters().Length != 0 ||
                        !ShouldInspectTransitMetadataMember(property.Name))
                        continue;

                    object nested;
                    try { nested = property.GetValue(value, null); }
                    catch { continue; }

                    SearchTransitMetadataRoot(nested, ids, runtimePosition, depth + 1, visited, ref inspected, ref best);
                }

                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length && inspected < 512; i++)
                {
                    var field = fields[i];
                    if (field == null || !ShouldInspectTransitMetadataMember(field.Name))
                        continue;

                    object nested;
                    try { nested = field.GetValue(value); }
                    catch { continue; }

                    SearchTransitMetadataRoot(nested, ids, runtimePosition, depth + 1, visited, ref inspected, ref best);
                }
            }
            catch { }
        }

        private static bool ShouldInspectTransitMetadataMember(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return name.IndexOf("transit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("transition", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("exfil", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("exit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("point", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("setting", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("config", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("location", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("data", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void EvaluateTransitMetadataCandidate(object candidate, HashSet<string> ids,
            Vector3 runtimePosition, ref TransitMetadataMatch best)
        {
            if (candidate == null)
                return;

            var settings = ReadMember(candidate, "parameters") ?? ReadMember(candidate, "Parameters") ??
                           ReadMember(candidate, "Settings");
            var destinationRaw = ResolveTransitDestinationText(candidate, candidate, settings);
            if (!IsUsableTransitDestination(destinationRaw))
                destinationRaw = FindDestinationLikeMemberValue(settings);
            if (!IsUsableTransitDestination(destinationRaw))
                destinationRaw = FindDestinationLikeMemberValue(candidate);
            if (!IsUsableTransitDestination(destinationRaw))
                destinationRaw = string.Empty;

            var description =
                ReadStringMember(settings, "description", "Description", "displayName", "DisplayName", "LocalizedName") ??
                ReadStringMember(candidate, "description", "Description", "displayName", "DisplayName", "LocalizedName");

            if (string.IsNullOrWhiteSpace(destinationRaw) && string.IsNullOrWhiteSpace(description))
                return;

            var score = 10;
            if (!string.IsNullOrWhiteSpace(destinationRaw))
                score += 30;
            if (ContainsTransitWord(description))
                score += 15;

            var candidateIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddTransitLookupIds(settings, candidateIds);
            AddTransitLookupIds(candidate, candidateIds);
            foreach (var candidateId in candidateIds)
            {
                if (ids.Contains(candidateId))
                {
                    score += 100;
                    break;
                }
            }

            if (TryGetTransitMetadataPosition(candidate, out var candidatePosition))
            {
                var sqr = (candidatePosition - runtimePosition).sqrMagnitude;
                if (sqr <= 9f)
                    score += 70;
                else if (sqr <= 100f)
                    score += 35;
            }

            if (score <= best.Score)
                return;

            best.Score = score;
            best.Description = description ?? string.Empty;
            best.Destination = destinationRaw;
        }

        private static string CleanRuntimeTransitDisplayText(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            var localized = CombatIntrospection.LocalizeHudText(raw);
            var cleaned = CleanMarkerName(localized, CompassMarkerKind.Transit);
            if (string.IsNullOrWhiteSpace(cleaned) || IsGenericTransitLabel(cleaned) ||
                LooksLikeInternalTransitName(cleaned) || IsInvalidTransitDestinationText(cleaned))
                return string.Empty;

            var mapKey = CanonicalMapKey(cleaned);
            if (!string.IsNullOrWhiteSpace(mapKey) &&
                !string.IsNullOrWhiteSpace(_currentRaidMapKey) &&
                string.Equals(mapKey, _currentRaidMapKey, StringComparison.OrdinalIgnoreCase))
                return string.Empty;

            return cleaned;
        }

        private static string ResolveStrictTransitDestinationDisplayName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            var friendly = FriendlyLocationName(raw);
            if (!string.IsNullOrWhiteSpace(friendly))
                return friendly;

            var localized = CombatIntrospection.LocalizeHudText(raw);
            var cleaned = CleanMarkerName(localized, CompassMarkerKind.Transit);
            if (string.IsNullOrWhiteSpace(cleaned) || IsGenericTransitLabel(cleaned) ||
                LooksLikeInternalTransitName(cleaned) || IsInvalidTransitDestinationText(cleaned))
                return string.Empty;

            return cleaned;
        }

        private static bool LooksLikeInternalTransitName(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || string.Equals(text, "TRANSIT", StringComparison.OrdinalIgnoreCase))
                return true;

            var value = text.Trim();
            if (value.EndsWith("(Clone)", StringComparison.OrdinalIgnoreCase) || ContainsTransitUiToken(value))
                return true;
            if (value.IndexOf("TransitPoint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("Transit Point", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("TransitTrigger", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("Transit Trigger", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("TransitZone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("LocationTransition", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("TransitGroup", StringComparison.OrdinalIgnoreCase) >= 0 ||
                value.IndexOf("GameWorld", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            if (value.Length == 24)
            {
                for (var i = 0; i < value.Length; i++)
                {
                    if (!Uri.IsHexDigit(value[i]))
                        return false;
                }
                return true;
            }

            return false;
        }

        private static void OnQuestRuntimeChanged(bool resyncSubscriptions)
        {
            if (!_raidActive)
                return;

            _questMarkersDirty = true;
            _questMarkerCacheBuilt = false;
            if (resyncSubscriptions)
            {
                _questEventHooksNeedResync = true;
                _nextQuestEventHookRetry = 0f;
            }
            _nextMarkerRefresh = 0f;
        }

        private static bool TryAttachQuestEventHooks(Player player, GameWorld world, bool forceResync)
        {
            if (player == null)
                return false;

            object controller = null;
            try { controller = player.QuestController; }
            catch { controller = null; }

            controller = controller ??
                ReadMember(player, "QuestController") ??
                ReadMember(player, "QuestsController") ??
                ReadMember(player, "ClientQuestController") ??
                ReadMember(player, "QuestManager");

            if (controller == null && world != null)
            {
                controller =
                    ReadMember(world, "QuestController") ??
                    ReadMember(world, "QuestsController") ??
                    ReadMember(world, "ClientQuestController");
            }

            if (controller == null)
                return false;

            if (!forceResync && ReferenceEquals(controller, _questEventController) &&
                _questEventHooksAvailable && !_questEventHooksNeedResync)
                return true;

            DetachQuestEventHooks();
            _questEventController = controller;
            var conditionHookCount = 0;
            var statusHookCount = 0;

            var broadConditionalHook = TrySubscribeRuntimeEvent(controller, "OnConditionalStatusChanged", false);
            if (broadConditionalHook)
            {
                conditionHookCount++;
                statusHookCount++;
            }
            var resyncHookAvailable = TrySubscribeRuntimeEvent(controller, "OnNewQuestsAdded", true);
            var controllerStatusHook = TrySubscribeRuntimeEvent(controller, "OnQuestStatusChanged", false);
            if (controllerStatusHook) statusHookCount++;

            var questBook =
                ReadMember(controller, "Quests") ??
                ReadMember(controller, "QuestBook") ??
                ReadMember(controller, "QuestList");

            if (questBook != null)
            {
                resyncHookAvailable |= TrySubscribeRuntimeEvent(questBook, "ItemAdded", true);
                resyncHookAvailable |= TrySubscribeRuntimeEvent(questBook, "ItemRemoved", true);
                resyncHookAvailable |= TrySubscribeRuntimeEvent(questBook, "ItemsAdded", true);
                resyncHookAvailable |= TrySubscribeRuntimeEvent(questBook, "ItemsRemoved", true);
                resyncHookAvailable |= TrySubscribeRuntimeEvent(questBook, "ItemUpdated", true);
                resyncHookAvailable |= TrySubscribeRuntimeEvent(questBook, "AllItemsRemoved", true);
                resyncHookAvailable |= TrySubscribeRuntimeEvent(questBook, "OnQuestExpired", true);
            }

            object questCollection = null;
            if (questBook != null)
            {
                questCollection =
                    ReadMember(questBook, "list_1") ??
                    ReadMember(questBook, "List_1");
            }
            if (questCollection == null)
                questCollection = ResolveLiveQuestCollection(player, world);
            if (questCollection == null)
                questCollection = questBook;

            QuestScratch.Clear();
            FillObjectList(questCollection, QuestScratch);
            var questCount = 0;
            var questStatusHookCount = 0;
            var activeQuestCount = 0;
            var activeQuestConditionHookCount = 0;
            for (var i = 0; i < QuestScratch.Count; i++)
            {
                var quest = QuestScratch[i];
                if (quest == null)
                    continue;

                questCount++;
                if (TrySubscribeRuntimeEvent(quest, "OnStatusChanged", false))
                {
                    statusHookCount++;
                    questStatusHookCount++;
                }

                var status =
                    ReadMember(quest, "QuestStatus") ??
                    ReadMember(quest, "Status") ??
                    ReadMember(quest, "status");
                var activeQuest = IsActiveQuestStatus(status);
                if (activeQuest)
                    activeQuestCount++;

                if (TrySubscribeRuntimeEvent(quest, "OnConditionChanged", false))
                {
                    conditionHookCount++;
                    if (activeQuest)
                        activeQuestConditionHookCount++;
                }
            }
            QuestScratch.Clear();

            // Only disable the low-frequency fingerprint fallback when event coverage is complete.
            // A single hook on one quest is not enough to prove that other active quests or future
            // quest additions will invalidate the compass cache.
            var conditionCoverage = broadConditionalHook ||
                                    activeQuestCount == 0 ||
                                    activeQuestConditionHookCount == activeQuestCount;
            var statusCoverage = broadConditionalHook || controllerStatusHook ||
                                 questCount == 0 || questStatusHookCount == questCount;
            var futureQuestCoverage = broadConditionalHook || resyncHookAvailable;
            _questEventHooksAvailable = conditionCoverage && statusCoverage && futureQuestCoverage;
            _questEventHooksNeedResync = false;

            if (Plugin.IsDebugLoggingEnabled)
                Plugin.Debug("Compass quest event hooks: " + QuestEventSubscriptions.Count +
                             " total, condition=" + conditionHookCount + ", status=" + statusHookCount +
                             ", activeConditionCoverage=" + activeQuestConditionHookCount + "/" + activeQuestCount +
                             ", questStatusCoverage=" + questStatusHookCount + "/" + questCount +
                             ", resync=" + resyncHookAvailable +
                             (_questEventHooksAvailable ? " active" : "; fingerprint fallback enabled"));
            return _questEventHooksAvailable;
        }

        private static bool TrySubscribeRuntimeEvent(object source, string eventName, bool resyncSubscriptions)
        {
            if (source == null || string.IsNullOrWhiteSpace(eventName))
                return false;

            try
            {
                var eventInfo = source.GetType().GetEvent(eventName, AnyInstance);
                if (eventInfo == null || eventInfo.EventHandlerType == null)
                    return false;

                var invoke = eventInfo.EventHandlerType.GetMethod("Invoke");
                if (invoke == null || invoke.ReturnType != typeof(void))
                    return false;

                var invokeParameters = invoke.GetParameters();
                var lambdaParameters = new ParameterExpression[invokeParameters.Length];
                for (var i = 0; i < invokeParameters.Length; i++)
                    lambdaParameters[i] = Expression.Parameter(invokeParameters[i].ParameterType, "arg" + i);

                var callback = typeof(HudTelemetryRuntime).GetMethod(
                    nameof(OnQuestRuntimeChanged), BindingFlags.Static | BindingFlags.NonPublic);
                if (callback == null)
                    return false;

                var body = Expression.Call(callback, Expression.Constant(resyncSubscriptions));
                var lambda = Expression.Lambda(eventInfo.EventHandlerType, body, lambdaParameters);
                var handler = lambda.Compile();
                eventInfo.AddEventHandler(source, handler);

                QuestEventSubscriptions.Add(new RuntimeEventSubscription
                {
                    Source = source,
                    EventInfo = eventInfo,
                    Handler = handler
                });
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void DetachQuestEventHooks()
        {
            for (var i = QuestEventSubscriptions.Count - 1; i >= 0; i--)
            {
                var subscription = QuestEventSubscriptions[i];
                if (subscription == null || subscription.Source == null ||
                    subscription.EventInfo == null || subscription.Handler == null)
                    continue;
                try { subscription.EventInfo.RemoveEventHandler(subscription.Source, subscription.Handler); }
                catch { }
            }

            QuestEventSubscriptions.Clear();
            _questEventController = null;
            _questEventHooksAvailable = false;
            _questEventHooksNeedResync = false;
            _nextQuestEventHookRetry = 0f;
        }

        private static void ProbeQuestMarkerFingerprint(float now, Player player, GameWorld world)
        {
            _nextQuestFingerprintProbe = now + QuestFingerprintProbeInterval;
            if (!TryComputeQuestMarkerFingerprint(player, world, out var fingerprint))
                return;

            if (!_questFingerprintInitialized)
            {
                _lastQuestFingerprint = fingerprint;
                _questFingerprintInitialized = true;
                return;
            }

            if (fingerprint == _lastQuestFingerprint)
                return;

            _lastQuestFingerprint = fingerprint;
            _questMarkersDirty = true;
            _nextMarkerRefresh = 0f;
        }

        private static void CaptureQuestMarkerFingerprint(Player player, GameWorld world)
        {
            if (!TryComputeQuestMarkerFingerprint(player, world, out var fingerprint))
                return;

            _lastQuestFingerprint = fingerprint;
            _questFingerprintInitialized = true;
            _nextQuestFingerprintProbe = Time.realtimeSinceStartup + QuestFingerprintProbeInterval;
        }

        private static bool TryComputeQuestMarkerFingerprint(Player player, GameWorld world, out int fingerprint)
        {
            fingerprint = 0;
            if (player == null)
                return false;

            object questsObj = _cachedLiveQuestCollection;
            if (questsObj == null)
                questsObj = ResolveLiveQuestCollection(player, world);
            if (questsObj == null && player.Profile != null)
            {
                questsObj =
                    ReadMember(player.Profile, "QuestsData") ??
                    ReadMember(player.Profile, "Quests") ??
                    ReadMember(player.Profile, "QuestData");
            }
            if (questsObj == null)
                return false;

            QuestFingerprintScratch.Clear();
            FillObjectList(questsObj, QuestFingerprintScratch);

            unchecked
            {
                var activeCount = 0;
                var activeAggregate = 0;

                for (var i = 0; i < QuestFingerprintScratch.Count; i++)
                {
                    var quest = QuestFingerprintScratch[i];
                    if (quest == null)
                        continue;

                    var status =
                        ReadMember(quest, "QuestStatus") ??
                        ReadMember(quest, "Status") ??
                        ReadMember(quest, "status");
                    if (!IsActiveQuestStatus(status))
                        continue;

                    activeCount++;
                    var questId = ReadStringMember(quest, "Qid", "qid", "QuestId", "QuestID", "Id", "_id");
                    var questHash = questId != null ? StringComparer.Ordinal.GetHashCode(questId) : 0;
                    questHash = questHash * 31 + (status != null ? status.GetHashCode() : 0);

                    var completed =
                        ReadMember(quest, "CompletedConditions") ??
                        ReadMember(quest, "completedConditions") ??
                        ReadMember(quest, "CompletedConditionIds");
                    questHash = questHash * 31 + FingerprintCompletedConditions(completed);

                    if (quest is QuestStatusData nativeQuest &&
                        QuestRuntimeCache.TryGetFinishConditions(nativeQuest, out var nativeConditions) &&
                        nativeConditions != null)
                    {
                        questHash = questHash * 31 +
                                    QuestRuntimeCache.FingerprintConditionCompletion(player, nativeQuest, nativeConditions, 128);
                    }

                    activeAggregate ^= (questHash * 397) ^ (questHash >> 11);
                }

                fingerprint = (activeCount * 486187739) ^ activeAggregate;
            }

            QuestFingerprintScratch.Clear();
            return true;
        }

        private static int FingerprintCompletedConditions(object completed)
        {
            if (completed == null || completed is string || !(completed is IEnumerable enumerable))
                return completed != null ? completed.GetHashCode() : 0;

            unchecked
            {
                var count = 0;
                var aggregate = 0;
                foreach (var item in enumerable)
                {
                    if (item == null)
                        continue;

                    var itemHash = item is string text
                        ? StringComparer.Ordinal.GetHashCode(text)
                        : item.GetHashCode();

                    aggregate ^= (itemHash * 397) ^ (itemHash >> 7);
                    if (++count >= 128)
                        break;
                }
                return (count * 486187739) ^ aggregate;
            }
        }

        private static bool AdvanceQuestMarkerBuild(GameWorld world, Player player)
        {
            try
            {
                if (!_questMarkerBuildInitialized)
                {
                    var profile = player != null ? player.Profile : null;
                    if (profile == null)
                        return true;

                    QuestScratch.Clear();
                    var loadedDirectQuestList = false;

                    NativeQuestScratch.Clear();
                    if (QuestRuntimeCache.TryCopyStartedQuests(player, NativeQuestScratch, out var nativeQuestCollection))
                    {
                        for (var i = 0; i < NativeQuestScratch.Count; i++)
                            QuestScratch.Add(NativeQuestScratch[i]);

                        _cachedLiveQuestCollection = nativeQuestCollection;
                        loadedDirectQuestList = true;
                    }

                    if (!loadedDirectQuestList)
                    {
                        var questsObj = ResolveLiveQuestCollection(player, world);
                        if (questsObj == null)
                        {
                            questsObj =
                                ReadMember(profile, "QuestsData") ??
                                ReadMember(profile, "Quests") ??
                                ReadMember(profile, "QuestData");
                        }

                        FillObjectList(questsObj, QuestScratch);
                    }
                    _questMarkerBuildIndex = 0;
                    _questMarkerBuildActiveCount = 0;
                    _questMarkerBuildMapMatchedCount = 0;
                    _questMarkerBuildStartMarkerCount =
                        _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;
                    _questMarkerPartialPublishActive = _buildingCompassSnapshot && !HasVisibleQuestMarkers();
                    _questMarkerBuildInitialized = true;

                    if (QuestScratch.Count == 0)
                    {
                        if (Plugin.IsDebugLoggingEnabled)
                            Plugin.Debug("Compass quest scan: no active quest collection resolved.");
                        FinishQuestMarkerBuild();
                        return true;
                    }
                }

                var beforeSlice = _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;
                var end = Math.Min(_questMarkerBuildIndex + QuestMarkersPerFrame, QuestScratch.Count);
                for (; _questMarkerBuildIndex < end; _questMarkerBuildIndex++)
                {
                    ProcessQuestMarker(world, player, QuestScratch[_questMarkerBuildIndex],
                        ref _questMarkerBuildActiveCount, ref _questMarkerBuildMapMatchedCount);
                }

                var afterSlice = _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;
                if (_questMarkerPartialPublishActive && afterSlice > beforeSlice)
                    PublishPendingCompassMarkersPartial();

                if (_questMarkerBuildIndex < QuestScratch.Count)
                    return false;

                if (Plugin.IsDebugLoggingEnabled)
                {
                    var after = _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;
                    Plugin.Debug("Compass quest scan: active=" + _questMarkerBuildActiveCount +
                                 ", currentMap=" + _questMarkerBuildMapMatchedCount +
                                 ", worldTriggerIds=" + QuestTriggersById.Count +
                                 ", markersAdded=" + Math.Max(0, after - _questMarkerBuildStartMarkerCount) +
                                 ", map=" + (string.IsNullOrWhiteSpace(_currentRaidMapKey) ? "unknown" : _currentRaidMapKey));
                }

                FinishQuestMarkerBuild();
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Debug("Compass quest scan failed: " + ex.GetType().Name + ": " + ex.Message);
                FinishQuestMarkerBuild();
                return true;
            }
        }

        private static void FinishQuestMarkerBuild()
        {
            _questMarkerBuildInitialized = false;
            _questMarkerBuildIndex = 0;
            _questMarkerBuildActiveCount = 0;
            _questMarkerBuildMapMatchedCount = 0;
            _questMarkerBuildStartMarkerCount = 0;
            _questMarkerPartialPublishActive = false;
            QuestScratch.Clear();
            NativeQuestScratch.Clear();
        }

        private static void ProcessQuestMarker(GameWorld world, Player player, object quest, ref int activeCount, ref int mapMatchedCount)
        {
            if (quest == null)
                return;

            if (quest is QuestStatusData nativeQuest)
            {
                ProcessNativeQuestMarker(world, player, nativeQuest, ref activeCount, ref mapMatchedCount);
                return;
            }

            var questStatus =
                ReadMember(quest, "QuestStatus") ??
                ReadMember(quest, "Status") ??
                ReadMember(quest, "status");
            if (!IsActiveQuestStatus(questStatus))
                return;

            activeCount++;

            var template =
                ReadMember(quest, "Template") ??
                ReadMember(quest, "QuestTemplate") ??
                ReadMember(quest, "Data") ??
                ReadMember(quest, "Quest") ??
                quest;

            if (!QuestMatchesCurrentMap(template))
                return;

            mapMatchedCount++;

            var rawQuestName = ReadStringMember(template, "Name", "QuestName", "name") ?? string.Empty;
            var questName = !QuestRuntimeCache.LooksLikeUnresolvedQuestLocaleKey(rawQuestName)
                ? rawQuestName.Trim()
                : string.Empty;
            if (string.IsNullOrWhiteSpace(questName))
            {
                var localizedName = CombatIntrospection.LocalizeHudText(rawQuestName);
                if (!QuestRuntimeCache.LooksLikeUnresolvedQuestLocaleKey(localizedName))
                    questName = localizedName;
            }
            if (string.IsNullOrWhiteSpace(questName))
            {
                var questId = ReadStringMember(quest, "Qid", "qid", "QuestId", "QuestID", "Id", "_id");
                var localizedId = CombatIntrospection.LocalizeHudText(questId);
                if (!QuestRuntimeCache.LooksLikeUnresolvedQuestLocaleKey(localizedId))
                    questName = localizedId;
            }
            if (string.IsNullOrWhiteSpace(questName))
                questName = "QUEST";

            FillStringSet(
                ReadMember(quest, "CompletedConditions") ??
                ReadMember(quest, "completedConditions") ??
                ReadMember(quest, "CompletedConditionIds"),
                CompletedConditionScratch);

            QuestConditionScratch.Clear();
            CollectQuestFinishConditions(template, QuestConditionScratch);

            if (QuestConditionScratch.Count == 0)
                AppendRuntimeQuestConditions(quest, QuestConditionScratch);

            for (var c = 0; c < QuestConditionScratch.Count; c++)
            {
                var condition = QuestConditionScratch[c];
                if (condition == null)
                    continue;

                var conditionId = ReadStringMember(condition, "id", "Id", "ID", "_id");
                if (!string.IsNullOrWhiteSpace(conditionId) && CompletedConditionScratch.Contains(conditionId))
                    continue;

                if (!IsQuestConditionVisible(quest, condition))
                    continue;

                var conditionTypeName = condition.GetType().Name;
                var explicitConditionType = ReadStringMember(condition, "ConditionType", "conditionType", "Type", "type");
                var typeName = string.IsNullOrWhiteSpace(explicitConditionType)
                    ? conditionTypeName
                    : conditionTypeName + " " + explicitConditionType;

                var addedWorldMarker = false;
                if (IsWorldQuestCondition(condition, typeName))
                    addedWorldMarker = AddQuestConditionLocationMarkers(condition, questName);

                if (!addedWorldMarker &&
                    (typeName.IndexOf("FindItem", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     typeName.IndexOf("QuestItem", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    FillStringSet(
                        ReadMember(condition, "target") ??
                        ReadMember(condition, "Target") ??
                        ReadMember(condition, "TargetItems") ??
                        ReadMember(condition, "targetItems"),
                        QuestTargetScratch);
                    if (QuestTargetScratch.Count > 0)
                        AddQuestLootMarkers(world, QuestTargetScratch, questName);
                }
            }
        }

        private static void ProcessNativeQuestMarker(GameWorld world, Player player, QuestStatusData quest,
            ref int activeCount, ref int mapMatchedCount)
        {
            if (quest == null || quest.Status != EQuestStatus.Started ||
                quest.Template == null || quest.Template.Conditions == null)
                return;

            activeCount++;

            if (!QuestMatchesCurrentMap(quest.Template))
                return;

            mapMatchedCount++;

            var questName = QuestRuntimeCache.ResolveDisplayName(quest);
            if (!QuestRuntimeCache.TryGetFinishConditions(quest, out var conditions) || conditions == null)
                return;

            var context = new QuestConditionResolver.Context
            {
                EmitZone = zoneId => EmitQuestZoneMarkers(zoneId, questName),
                EmitQuestItems = targets => EmitNativeQuestItemMarkers(world, targets, questName),
                EmitExit = exitName => EmitNativeQuestExitMarker(world, exitName, questName),
                IsComplete = condition => QuestRuntimeCache.IsConditionComplete(player, quest, condition),
                IsVisible = condition => IsQuestConditionVisible(quest, condition),
                EmitCompatibilityFallback = condition => EmitNativeQuestCompatibilityMarker(world, condition, questName)
            };

            foreach (var condition in conditions)
            {
                if (condition != null)
                    QuestConditionResolver.Resolve(condition, context);
            }
        }

        private static bool EmitNativeQuestItemMarkers(GameWorld world, string[] targets, string questName)
        {
            if (targets == null || targets.Length == 0)
                return false;

            QuestTargetScratch.Clear();
            for (var i = 0; i < targets.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(targets[i]))
                    QuestTargetScratch.Add(targets[i]);
            }

            var before = _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;
            if (QuestTargetScratch.Count > 0)
                AddQuestLootMarkers(world, QuestTargetScratch, questName);
            var after = _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;
            return after > before;
        }

        private static bool EmitNativeQuestExitMarker(GameWorld world, string exitName, string questName)
        {
            if (world == null || world.ExfiltrationController == null || string.IsNullOrWhiteSpace(exitName))
                return false;

            var exfils = world.ExfiltrationController.ExfiltrationPoints;
            if (exfils == null)
                return false;

            foreach (var exfil in exfils)
            {
                if (exfil == null || !string.Equals(exfil.Settings.Name, exitName, StringComparison.Ordinal))
                    continue;

                AddMarker(CompassMarkerKind.Quest, questName, exfil.transform.position, true);
                return true;
            }

            return false;
        }

        private static bool EmitNativeQuestCompatibilityMarker(GameWorld world, Condition condition, string questName)
        {
            if (condition == null)
                return false;

            var typeName = condition.GetType().Name;
            if (IsWorldQuestCondition(condition, typeName) &&
                AddQuestConditionLocationMarkers(condition, questName))
                return true;

            if (typeName.IndexOf("FindItem", StringComparison.OrdinalIgnoreCase) >= 0 ||
                typeName.IndexOf("QuestItem", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                FillStringSet(
                    ReadMember(condition, "target") ??
                    ReadMember(condition, "Target") ??
                    ReadMember(condition, "TargetItems") ??
                    ReadMember(condition, "targetItems"),
                    QuestTargetScratch);

                var before = _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;
                if (QuestTargetScratch.Count > 0)
                    AddQuestLootMarkers(world, QuestTargetScratch, questName);
                var after = _buildingCompassSnapshot ? PendingCompassMarkers.Count : CompassMarkers.Count;
                return after > before;
            }

            return false;
        }

        private static bool EmitQuestZoneMarkers(string zoneId, string questName)
        {
            if (string.IsNullOrWhiteSpace(zoneId))
                return false;

            QuestWorldResolveScratchIds.Clear();
            var added = false;

            added |= EmitQuestZoneMarkersForKey(zoneId, questName);

            var normalized = NormalizeQuestWorldId(zoneId);
            if (!string.IsNullOrWhiteSpace(normalized) &&
                !string.Equals(normalized, zoneId, StringComparison.OrdinalIgnoreCase))
                added |= EmitQuestZoneMarkersForKey(normalized, questName);

            var simplified = SimplifyQuestWorldId(normalized);
            if (!string.IsNullOrWhiteSpace(simplified) &&
                !string.Equals(simplified, normalized, StringComparison.OrdinalIgnoreCase))
                added |= EmitQuestZoneMarkersForKey(simplified, questName);

            if (!added && TryResolveQuestWorldTarget(zoneId, out var worldTarget) && worldTarget != null)
            {
                AddMarker(CompassMarkerKind.Quest, questName, worldTarget.transform.position, true);
                added = true;
            }

            QuestWorldResolveScratchIds.Clear();
            return added;
        }

        private static bool EmitQuestZoneMarkersForKey(string key, string questName)
        {
            if (string.IsNullOrWhiteSpace(key) ||
                !QuestWorldTargetsById.TryGetValue(key, out var targets) || targets == null)
                return false;

            var added = false;
            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (target == null)
                    continue;

                int instanceId;
                try { instanceId = target.GetInstanceID(); }
                catch { continue; }

                if (!QuestWorldResolveScratchIds.Add(instanceId))
                    continue;

                AddMarker(CompassMarkerKind.Quest, questName, target.transform.position, true);
                added = true;
            }

            return added;
        }

        private static object ResolveLiveQuestCollection(Player player, GameWorld world)
        {
            if (_cachedLiveQuestCollection != null)
                return _cachedLiveQuestCollection;

            try
            {
                var directController = player != null ? player.QuestController : null;
                var directBook = directController != null ? directController.Quests : null;
                if (directBook != null)
                {
                    var directList =
                        ReadMember(directBook, "list_1") ??
                        ReadMember(directBook, "List_1");
                    object accepted;
                    if (directList != null && TryAcceptQuestCollection(directList, out accepted))
                    {
                        _cachedLiveQuestCollection = accepted;
                        Plugin.Debug("Compass quest source: Player.QuestController.Quests list.");
                        return accepted;
                    }
                }
            }
            catch { }

            var now = Time.realtimeSinceStartup;
            if (now < _nextLiveQuestCollectionProbe)
                return null;
            _nextLiveQuestCollectionProbe = now + 3f;

            object collection;
            if (TryResolveQuestCollectionFromOwner(player, out collection) ||
                TryResolveQuestCollectionFromOwner(world, out collection) ||
                TryResolveQuestCollectionFromOwner(player != null ? player.Profile : null, out collection))
            {
                _cachedLiveQuestCollection = collection;
                Plugin.Debug("Compass quest source: live QuestController collection.");
                return collection;
            }

            var session =
                ReadMember(player, "Session") ??
                ReadMember(player, "ClientSession") ??
                ReadMember(world, "Session") ??
                ReadMember(world, "ClientSession") ??
                ReadMember(world, "ClientBackEndSession");

            if (TryResolveQuestCollectionFromOwner(session, out collection))
            {
                _cachedLiveQuestCollection = collection;
                Plugin.Debug("Compass quest source: session QuestController collection.");
                return collection;
            }

            CollectSceneBehaviours();
            for (var i = 0; i < SceneBehaviours.Count; i++)
            {
                var behaviour = SceneBehaviours[i];
                if (behaviour == null)
                    continue;
                var typeName = behaviour.GetType().Name;
                if (typeName.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) < 0 &&
                    typeName.IndexOf("Task", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                if (TryResolveQuestCollectionFromOwner(behaviour, out collection))
                {
                    _cachedLiveQuestCollection = collection;
                    Plugin.Debug("Compass quest source: raid-scene QuestController collection.");
                    return collection;
                }
            }

            if (_broadQuestProbeAttempts < MaxBroadQuestProbeAttempts)
            {
                _broadQuestProbeAttempts++;
                if (TryResolveQuestCollectionFromBroadOwner(player, out collection) ||
                    TryResolveQuestCollectionFromBroadOwner(world, out collection) ||
                    TryResolveQuestCollectionFromBroadOwner(session, out collection))
                {
                    _cachedLiveQuestCollection = collection;
                    Plugin.Debug("Compass quest source: obfuscated controller collection.");
                    return collection;
                }
            }

            return null;
        }

        private static bool TryResolveQuestCollectionFromBroadOwner(object owner, out object collection)
        {
            collection = null;
            if (owner == null)
                return false;

            try
            {
                var ownerType = owner.GetType();
                var fields = ownerType.GetFields(AnyInstance);
                var gameAssembly = typeof(GameWorld).Assembly;
                var inspected = 0;
                for (var i = 0; i < fields.Length && inspected < 48; i++)
                {
                    var field = fields[i];
                    var fieldType = field.FieldType;
                    if (fieldType == null || fieldType.IsPrimitive || fieldType.IsEnum || fieldType == typeof(string))
                        continue;

                    object value;
                    try { value = field.GetValue(owner); }
                    catch { continue; }
                    if (value == null)
                        continue;

                    inspected++;
                    if (TryAcceptQuestCollection(value, out collection))
                        return true;

                    var valueType = value.GetType();
                    if (!ReferenceEquals(valueType.Assembly, gameAssembly))
                        continue;

                    if (TryResolveQuestCollectionFromControllerObject(value, out collection))
                        return true;
                }
            }
            catch
            {

            }

            return false;
        }

        private static bool TryResolveQuestCollectionFromControllerObject(object controller, out object collection)
        {
            collection = null;
            if (controller == null)
                return false;

            if (TryAcceptQuestCollection(
                    ReadMember(controller, "Quests") ??
                    ReadMember(controller, "ActiveQuests") ??
                    ReadMember(controller, "QuestList") ??
                    ReadMember(controller, "QuestClasses"),
                    out collection))
                return true;

            try
            {
                var type = controller.GetType();
                var properties = type.GetProperties(AnyInstance);
                for (var i = 0; i < properties.Length; i++)
                {
                    var property = properties[i];
                    if (property.GetIndexParameters().Length != 0 ||
                        property.PropertyType == typeof(string) ||
                        !typeof(IEnumerable).IsAssignableFrom(property.PropertyType))
                        continue;

                    object value;
                    try { value = property.GetValue(controller, null); }
                    catch { continue; }
                    if (TryAcceptQuestCollection(value, out collection))
                        return true;
                }

                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    if (field.FieldType == typeof(string) ||
                        !typeof(IEnumerable).IsAssignableFrom(field.FieldType))
                        continue;

                    object value;
                    try { value = field.GetValue(controller); }
                    catch { continue; }
                    if (TryAcceptQuestCollection(value, out collection))
                        return true;
                }
            }
            catch
            {

            }

            return false;
        }

        private static bool TryResolveQuestCollectionFromOwner(object owner, out object collection)
        {
            collection = null;
            if (owner == null)
                return false;

            if ((owner.GetType().Name.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 owner.GetType().Name.IndexOf("Task", StringComparison.OrdinalIgnoreCase) >= 0) &&
                TryResolveQuestCollectionFromControllerObject(owner, out collection))
                return true;

            if (TryAcceptQuestCollection(
                    ReadMember(owner, "Quests") ??
                    ReadMember(owner, "ActiveQuests") ??
                    ReadMember(owner, "QuestList") ??
                    ReadMember(owner, "QuestClasses"),
                    out collection))
                return true;

            var controller =
                ReadMember(owner, "QuestController") ??
                ReadMember(owner, "QuestsController") ??
                ReadMember(owner, "ClientQuestController") ??
                ReadMember(owner, "QuestManager") ??
                ReadMember(owner, "TaskController");

            if (controller != null &&
                TryResolveQuestCollectionFromControllerObject(controller, out collection))
                return true;

            try
            {
                var type = owner.GetType();
                var properties = type.GetProperties(AnyInstance);
                for (var i = 0; i < properties.Length; i++)
                {
                    var property = properties[i];
                    if (property.GetIndexParameters().Length != 0)
                        continue;
                    var propertyTypeName = property.PropertyType != null ? property.PropertyType.Name : string.Empty;
                    if (property.Name.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) < 0 &&
                        property.Name.IndexOf("Task", StringComparison.OrdinalIgnoreCase) < 0 &&
                        propertyTypeName.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) < 0 &&
                        propertyTypeName.IndexOf("Task", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    object value;
                    try { value = property.GetValue(owner, null); }
                    catch { continue; }

                    if (TryAcceptQuestCollection(value, out collection))
                        return true;
                    if (value != null &&
                        TryResolveQuestCollectionFromControllerObject(value, out collection))
                        return true;
                }

                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    var fieldTypeName = field.FieldType != null ? field.FieldType.Name : string.Empty;
                    if (field.Name.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) < 0 &&
                        field.Name.IndexOf("Task", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fieldTypeName.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fieldTypeName.IndexOf("Task", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    object value;
                    try { value = field.GetValue(owner); }
                    catch { continue; }

                    if (TryAcceptQuestCollection(value, out collection))
                        return true;
                    if (value != null &&
                        TryResolveQuestCollectionFromControllerObject(value, out collection))
                        return true;
                }
            }
            catch
            {

            }

            return false;
        }

        private static bool TryAcceptQuestCollection(object value, out object collection)
        {
            return TryAcceptQuestCollection(value, out collection, 0);
        }

        private static bool TryAcceptQuestCollection(object value, out object collection, int depth)
        {
            collection = null;
            if (value == null || value is string || depth > 3)
                return false;

            if (!(value is IEnumerable enumerable))
            {
                var nested =
                    ReadMember(value, "list_1") ?? ReadMember(value, "List_1") ??
                    ReadMember(value, "list_0") ?? ReadMember(value, "List_0") ??
                    ReadMember(value, "Items") ?? ReadMember(value, "Values");
                if (nested == null || ReferenceEquals(nested, value))
                    return false;
                return TryAcceptQuestCollection(nested, out collection, depth + 1);
            }

            var checkedCount = 0;
            foreach (var rawItem in enumerable)
            {
                if (rawItem == null)
                    continue;

                var item = UnwrapCollectionValue(rawItem);
                if (item == null)
                    continue;

                checkedCount++;
                var template =
                    ReadMember(item, "Template") ??
                    ReadMember(item, "QuestTemplate") ??
                    ReadMember(item, "Data") ??
                    ReadMember(item, "Quest") ??
                    ReadMember(item, "template") ??
                    ReadMember(item, "data") ??
                    ReadMember(item, "quest");
                var status = ReadMember(item, "QuestStatus") ?? ReadMember(item, "Status") ?? ReadMember(item, "status");
                if (template != null && status != null)
                {
                    collection = value;
                    return true;
                }

                if (checkedCount >= 5)
                    break;
            }

            return false;
        }

        private static object UnwrapCollectionValue(object item)
        {
            if (item == null)
                return null;

            var type = item.GetType();
            if (IsKeyValuePairType(type))
            {
                var value = ReadMember(item, "Value");
                return value ?? item;
            }

            var valueMember = ReadMember(item, "Value");
            var keyMember = ReadMember(item, "Key");
            if (keyMember != null && valueMember != null)
                return valueMember;

            return item;
        }

        private static bool QuestMatchesCurrentMap(object template)
        {
            if (template == null || string.IsNullOrWhiteSpace(_currentRaidMapKey))
                return true;

            var location =
                ReadMember(template, "Location") ??
                ReadMember(template, "location") ??
                ReadMember(template, "LocationId") ??
                ReadMember(template, "LocationID") ??
                ReadMember(template, "locationId") ??
                ReadMember(template, "Locations") ??
                ReadMember(template, "locations") ??
                ReadMember(template, "Map") ??
                ReadMember(template, "map") ??
                ReadMember(template, "DescriptiveLocation") ??
                ReadMember(template, "descriptive_location");

            QuestLocationScratch.Clear();
            FillStringSet(location, QuestLocationScratch);
            if (QuestLocationScratch.Count == 0)
                return true;

            var sawRecognizedMap = false;
            foreach (var raw in QuestLocationScratch)
            {
                if (string.IsNullOrWhiteSpace(raw))
                    continue;
                var value = raw.Trim();
                if (string.Equals(value, "any", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(value, "all", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(value, "-1", StringComparison.OrdinalIgnoreCase))
                    return true;

                var key = CanonicalMapKey(value);
                if (string.IsNullOrWhiteSpace(key))
                    continue;

                sawRecognizedMap = true;
                if (string.Equals(key, _currentRaidMapKey, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return !sawRecognizedMap;
        }

        private static bool IsActiveQuestStatus(object status)
        {
            if (status == null)
                return false;

            try
            {

                if (!(status is string))
                {
                    var statusType = status.GetType();
                    if (statusType.IsEnum || status is byte || status is sbyte ||
                        status is short || status is ushort || status is int || status is uint ||
                        status is long || status is ulong)
                    {
                        var numeric = Convert.ToInt32(status);
                        return numeric == 2 || numeric == 3;
                    }
                }

                var text = status as string ?? status.ToString();
                return !string.IsNullOrEmpty(text) &&
                       (text.IndexOf("Started", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        text.IndexOf("AvailableForFinish", StringComparison.OrdinalIgnoreCase) >= 0);
            }
            catch
            {
                return false;
            }
        }

        private static void AppendRuntimeQuestConditions(object quest, List<object> output)
        {
            if (quest == null || output == null)
                return;

            MethodInfo genericMethod;
            var questType = quest.GetType();
            if (!QuestGetConditionsMethodCache.TryGetValue(questType, out genericMethod))
            {
                genericMethod = ResolveQuestGetConditionsMethod(questType);
                QuestGetConditionsMethodCache[questType] = genericMethod;
            }

            if (genericMethod == null)
                return;

            EnsureRuntimeQuestConditionTypes(questType.Assembly);
            if (RuntimeQuestConditionTypes.Count == 0)
                return;

            var parameters = genericMethod.GetParameters();
            if (parameters.Length != 1)
                return;

            object statusArgument;
            if (!TryGetCachedAvailableForFinishValue(parameters[0].ParameterType, out statusArgument))
                return;

            Dictionary<Type, MethodInfo> closedMethods;
            if (!QuestClosedGetConditionsMethodCache.TryGetValue(questType, out closedMethods))
            {
                closedMethods = new Dictionary<Type, MethodInfo>();
                QuestClosedGetConditionsMethodCache[questType] = closedMethods;
            }

            for (var i = 0; i < RuntimeQuestConditionTypes.Count; i++)
            {
                var conditionType = RuntimeQuestConditionTypes[i];
                if (conditionType == null)
                    continue;

                MethodInfo method;
                if (!closedMethods.TryGetValue(conditionType, out method))
                {
                    try { method = genericMethod.MakeGenericMethod(conditionType); }
                    catch { method = null; }
                    closedMethods[conditionType] = method;
                }

                if (method == null)
                    continue;

                try
                {
                    SingleInvokeArgument[0] = statusArgument;
                    var result = method.Invoke(quest, SingleInvokeArgument);
                    if (!(result is IEnumerable enumerable) || result is string)
                        continue;

                    foreach (var item in enumerable)
                    {
                        if (item != null)
                            CollectConditionObjects(item, output, 0);
                    }
                }
                catch
                {

                }
                finally
                {
                    SingleInvokeArgument[0] = null;
                }
            }
        }

        private static MethodInfo ResolveQuestGetConditionsMethod(Type questType)
        {
            if (questType == null)
                return null;

            try
            {
                var methods = questType.GetMethods(AnyInstance);
                for (var i = 0; i < methods.Length; i++)
                {
                    var method = methods[i];
                    if (!string.Equals(method.Name, "GetConditions", StringComparison.Ordinal) ||
                        !method.IsGenericMethodDefinition ||
                        method.GetGenericArguments().Length != 1)
                        continue;

                    var parameters = method.GetParameters();
                    if (parameters.Length == 1)
                        return method;
                }
            }
            catch
            {

            }

            return null;
        }

        internal static void PrewarmRuntimeQuestConditionTypes(IEnumerable<Type> types, Assembly assembly)
        {
            if (assembly == null || types == null)
                return;

            _runtimeQuestConditionAssembly = assembly;
            RuntimeQuestConditionTypes.Clear();

            foreach (var type in types)
            {
                if (type == null || !type.IsClass || type.IsAbstract)
                    continue;

                var name = type.Name ?? string.Empty;
                if (name.IndexOf("Condition", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                for (var h = 0; h < RuntimeQuestConditionNameHints.Length; h++)
                {
                    if (name.IndexOf(RuntimeQuestConditionNameHints[h], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        RuntimeQuestConditionTypes.Add(type);
                        break;
                    }
                }
            }
        }

        private static void EnsureRuntimeQuestConditionTypes(Assembly assembly)
        {
            if (assembly == null)
                return;
            if (ReferenceEquals(_runtimeQuestConditionAssembly, assembly))
                return;

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types;
            }
            catch
            {
                return;
            }

            PrewarmRuntimeQuestConditionTypes(types, assembly);

            if (Plugin.IsDebugLoggingEnabled)
                Plugin.Debug("Compass runtime quest condition types: " + RuntimeQuestConditionTypes.Count);
        }

        private static bool TryGetCachedAvailableForFinishValue(Type statusType, out object value)
        {
            value = null;
            if (statusType == null)
                return false;

            if (QuestAvailableForFinishValueCache.TryGetValue(statusType, out value))
                return value != null;

            if (!TryCreateAvailableForFinishValue(statusType, out value))
            {
                QuestAvailableForFinishValueCache[statusType] = null;
                return false;
            }

            QuestAvailableForFinishValueCache[statusType] = value;
            return true;
        }

        private static bool TryCreateAvailableForFinishValue(Type statusType, out object value)
        {
            value = null;
            if (statusType == null)
                return false;

            try
            {
                if (statusType.IsEnum)
                {
                    var names = Enum.GetNames(statusType);
                    for (var i = 0; i < names.Length; i++)
                    {
                        if (string.Equals(names[i], "AvailableForFinish", StringComparison.OrdinalIgnoreCase))
                        {
                            value = Enum.Parse(statusType, names[i]);
                            return true;
                        }
                    }

                    value = Enum.ToObject(statusType, 3);
                    return true;
                }

                value = Convert.ChangeType(3, statusType);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsQuestConditionVisible(object quest, object condition)
        {
            if (quest == null || condition == null)
                return true;

            try
            {
                var visible = TryInvoke(quest, "CheckVisibilityStatus", condition);
                if (visible is bool result)
                    return result;
            }
            catch
            {

            }

            return true;
        }

        private static bool IsWorldQuestCondition(object condition, string typeName)
        {
            if (!string.IsNullOrWhiteSpace(typeName))
            {
                if (typeName.IndexOf("VisitPlace", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("CounterCreator", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("ConditionZone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("LeaveItemAtLocation", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("PlaceBeacon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("PlaceItem", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("Signal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("Jammer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("Repair", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("Beacon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("Flare", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("Location", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            var explicitLocation =
                ReadMember(condition, "zoneId") ?? ReadMember(condition, "ZoneId") ?? ReadMember(condition, "zone_id") ??
                ReadMember(condition, "placeId") ?? ReadMember(condition, "PlaceId") ?? ReadMember(condition, "place_id") ??
                ReadMember(condition, "triggerId") ?? ReadMember(condition, "TriggerId") ?? ReadMember(condition, "trigger_id") ??
                ReadMember(condition, "locationId") ?? ReadMember(condition, "LocationId") ?? ReadMember(condition, "location_id");
            if (explicitLocation != null)
                return true;

            return ReadMember(condition, "position") != null ||
                   ReadMember(condition, "Position") != null ||
                   ReadMember(condition, "zones") != null ||
                   ReadMember(condition, "Zones") != null;
        }

        private static void CollectQuestFinishConditions(object template, List<object> output)
        {
            if (template == null || output == null)
                return;

            if (QuestFinishConditionCache.TryGetValue(template, out var cached))
            {
                output.AddRange(cached);
                return;
            }

            cached = new List<object>(8);
            var root =
                ReadMember(template, "Conditions") ??
                ReadMember(template, "conditions") ??
                ReadMember(template, "FinishConditions") ??
                ReadMember(template, "AvailableForFinish");

            if (root != null)
            {

                var finish =
                    ReadMember(root, "AvailableForFinish") ??
                    ReadMember(root, "availableForFinish") ??
                    ReadMember(root, "Finish") ??
                    ReadMember(root, "Success") ??
                    ReadMember(root, "Conditions");

                if (finish != null && !ReferenceEquals(finish, root))
                    CollectConditionObjects(finish, cached, 0);
                else
                    CollectConditionObjects(root, cached, 0);
            }

            try { QuestFinishConditionCache.Add(template, cached); }
            catch (ArgumentException)
            {

            }

            output.AddRange(cached);
        }

        private static void CollectQuestLocationTargets(object condition, HashSet<string> result)
        {
            result.Clear();
            QuestLocationObjectScratch.Clear();
            CollectQuestLocationTargetsRecursive(condition, result, 0);
            QuestLocationObjectScratch.Clear();
        }

        private static void CollectQuestLocationTargetsRecursive(object value, HashSet<string> result, int depth)
        {
            if (value == null || result == null || depth > 8 || value is string)
                return;

            var valueType = value.GetType();
            if (!valueType.IsValueType && !QuestLocationObjectScratch.Add(value))
                return;

            for (var i = 0; i < QuestLocationMemberNames.Length; i++)
            {
                var memberValue = ReadMember(value, QuestLocationMemberNames[i]);
                if (memberValue == null)
                    continue;

                QuestLocationScratch.Clear();
                FillStringSet(memberValue, QuestLocationScratch);
                foreach (var id in QuestLocationScratch)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        result.Add(id.Trim());
                }
            }

            if (value is IDictionary dictionary)
            {
                foreach (DictionaryEntry pair in dictionary)
                    CollectQuestLocationTargetsRecursive(pair.Value, result, depth + 1);
                return;
            }

            if (value is IEnumerable enumerable && !(value is UnityEngine.Object))
            {
                var count = 0;
                foreach (var item in enumerable)
                {
                    if (count++ >= 64)
                        break;
                    CollectQuestLocationTargetsRecursive(item, result, depth + 1);
                }
                return;
            }

            for (var i = 0; i < QuestNestedContainerNames.Length; i++)
            {
                var nested = ReadMember(value, QuestNestedContainerNames[i]);
                if (nested != null && !ReferenceEquals(nested, value))
                    CollectQuestLocationTargetsRecursive(nested, result, depth + 1);
            }
        }

        private static bool AddQuestConditionLocationMarkers(object condition, string questName)
        {
            CollectQuestLocationTargets(condition, QuestTargetScratch);
            var added = false;

            if (TryAddExplicitQuestPosition(condition, questName))
                added = true;

            foreach (var target in QuestTargetScratch)
            {
                if (string.IsNullOrWhiteSpace(target))
                    continue;

                if (TryResolveQuestWorldTarget(target, out var worldTarget))
                {
                    AddMarker(CompassMarkerKind.Quest, questName, worldTarget.transform.position, true);
                    added = true;
                    continue;
                }

                if (Plugin.IsDebugLoggingEnabled)
                {
                    Plugin.Debug("Compass quest target unresolved: " + questName +
                                 " -> " + target +
                                 " [normalized=" + SimplifyQuestWorldId(NormalizeQuestWorldId(target)) + "]");
                }
            }

            return added;
        }

        private static bool TryAddExplicitQuestPosition(object condition, string questName)
        {
            if (condition == null)
                return false;

            if (!QuestMatchesCurrentMap(condition))
                return false;

            var direct =
                ReadMember(condition, "Position") ??
                ReadMember(condition, "position") ??
                ReadMember(condition, "WorldPosition") ??
                ReadMember(condition, "worldPosition") ??
                ReadMember(condition, "Point") ??
                ReadMember(condition, "point");
            if (TryReadVector3(direct, out var directPosition))
            {
                AddMarker(CompassMarkerKind.Quest, questName, directPosition, true);
                return true;
            }

            var zones = ReadMember(condition, "Zones") ?? ReadMember(condition, "zones");
            if (zones is IEnumerable enumerable)
            {
                var added = false;
                foreach (var zone in enumerable)
                {
                    if (zone == null)
                        continue;
                    var map = ReadMember(zone, "Map") ?? ReadMember(zone, "map");
                    var mapId = ReadStringMember(map, "Id", "ID", "id", "Name", "name", "normalizedName");
                    if (!string.IsNullOrWhiteSpace(mapId))
                    {
                        var key = CanonicalMapKey(mapId);
                        if (!string.IsNullOrWhiteSpace(key) &&
                            !string.Equals(key, _currentRaidMapKey, StringComparison.OrdinalIgnoreCase))
                            continue;
                    }

                    var pos = ReadMember(zone, "Position") ?? ReadMember(zone, "position");
                    if (TryReadVector3(pos, out var zonePosition))
                    {
                        AddMarker(CompassMarkerKind.Quest, questName, zonePosition, true);
                        added = true;
                    }
                }
                return added;
            }

            return false;
        }

        private static bool TryReadVector3(object value, out Vector3 position)
        {
            position = Vector3.zero;
            if (value == null)
                return false;
            if (value is Vector3 vector)
            {
                position = vector;
                return true;
            }

            try
            {
                var x = ReadNumericMember(value, "x", "X");
                var y = ReadNumericMember(value, "y", "Y");
                var z = ReadNumericMember(value, "z", "Z");
                if (Math.Abs(x) > 0.0001f || Math.Abs(y) > 0.0001f || Math.Abs(z) > 0.0001f)
                {
                    position = new Vector3(x, y, z);
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static void AddQuestLootMarkers(GameWorld world, HashSet<string> targets, string questName)
        {
            if (world == null || targets == null || targets.Count == 0)
                return;

            if (!_questLootIndexBuilt)
            {
                EnsureQuestLootIndexStarted(world);
                return;
            }

            if (QuestLootPositionsByTemplate.Count == 0)
                return;

            foreach (var target in targets)
            {
                if (string.IsNullOrWhiteSpace(target) || !QuestLootPositionsByTemplate.TryGetValue(target, out var positions))
                    continue;

                for (var i = 0; i < positions.Count; i++)
                    AddMarker(CompassMarkerKind.Quest, questName, positions[i], true);
            }
        }

        private static void EnsureQuestLootIndexStarted(GameWorld world)
        {
            if (_questLootIndexBuilt || _questLootIndexStarted || world == null)
                return;

            var now = Time.realtimeSinceStartup;
            if (now < _nextQuestLootIndexStartRetry)
                return;

            _questLootIndexStartAttempts++;
            _nextQuestLootIndexStartRetry = now + QuestLootIndexStartRetryInterval;

            var lootItems = ReadMember(world, "LootItems");
            if (lootItems == null)
            {
                if (_questLootIndexStartAttempts >= MaxQuestLootIndexStartAttempts)
                    _questLootIndexBuilt = true;
                return;
            }

            var count = ReadIntMember(lootItems, "Count", "Length");
            if (count <= 0)
            {
                if (_questLootIndexStartAttempts >= MaxQuestLootIndexStartAttempts)
                    _questLootIndexBuilt = true;
                return;
            }
            if (count > 10000)
            {
                _questLootIndexBuilt = true;
                return;
            }

            QuestLootPositionsByTemplate.Clear();

            var lootType = lootItems.GetType();
            if (_lootCollectionType != lootType)
            {
                _lootCollectionType = lootType;
                _lootGetByIndexMethod = lootType.GetMethod("GetByIndex", AnyInstance, null, new[] { typeof(int) }, null);
            }

            if (_lootGetByIndexMethod == null)
            {
                _questLootIndexBuilt = true;
                return;
            }

            _questLootCollection = lootItems;
            _questLootIndexCount = count;
            _questLootIndexCursor = 0;
            _questLootIndexLastFrame = -1;
            _questLootIndexStartAttempts = 0;
            _nextQuestLootIndexStartRetry = 0f;
            _questLootIndexStarted = true;
        }

        private static void AdvanceQuestLootIndex(GameWorld world)
        {
            if (_questLootIndexBuilt)
                return;

            if (!_questLootIndexStarted)
            {
                EnsureQuestLootIndexStarted(world);
                if (!_questLootIndexStarted)
                    return;
            }

            var frame = Time.frameCount;
            if (_questLootIndexLastFrame == frame)
                return;
            _questLootIndexLastFrame = frame;

            var lootItems = _questLootCollection;
            var method = _lootGetByIndexMethod;
            if (lootItems == null || method == null)
            {
                FinishQuestLootIndex();
                return;
            }

            var end = Math.Min(_questLootIndexCursor + QuestLootItemsPerSlice, _questLootIndexCount);
            for (var i = _questLootIndexCursor; i < end; i++)
            {
                object loot;
                try
                {
                    LootIndexInvokeArguments[0] = i;
                    loot = method.Invoke(lootItems, LootIndexInvokeArguments);
                }
                catch
                {
                    continue;
                }

                if (loot == null)
                    continue;

                var item = ReadMember(loot, "Item");
                if (item == null)
                    continue;

                var questItem = TryReadBoolMember(item, "QuestItem", "IsQuestItem");
                if (questItem.HasValue && !questItem.Value)
                    continue;

                var templateId = ReadStringMember(item, "TemplateId", "TemplateID", "Tpl");
                if (string.IsNullOrWhiteSpace(templateId) || !TryGetPosition(loot, out var position))
                    continue;

                if (!QuestLootPositionsByTemplate.TryGetValue(templateId, out var positions))
                {
                    positions = new List<Vector3>(2);
                    QuestLootPositionsByTemplate[templateId] = positions;
                }
                positions.Add(position);
            }

            _questLootIndexCursor = end;
            if (_questLootIndexCursor >= _questLootIndexCount)
                FinishQuestLootIndex();
        }

        private static void FinishQuestLootIndex()
        {
            _questLootIndexBuilt = true;
            _questLootIndexStarted = false;
            _questLootCollection = null;
            _questLootIndexCursor = 0;
            _questLootIndexCount = 0;
            _questLootIndexLastFrame = -1;
            _questLootIndexStartAttempts = 0;
            _nextQuestLootIndexStartRetry = 0f;
            LootIndexInvokeArguments[0] = null;

            _questMarkersDirty = true;
            _nextMarkerRefresh = 0f;
        }

        private static void CollectConditionObjects(object root, List<object> output, int depth)
        {
            if (root == null || depth > 10 || root is string)
                return;

            var type = root.GetType();
            var typeName = type.Name;
            var conditionType = ReadStringMember(root, "ConditionType", "conditionType", "Type", "type", "$type");
            if (typeName.IndexOf("Condition", StringComparison.OrdinalIgnoreCase) >= 0 ||
                !string.IsNullOrWhiteSpace(conditionType))
            {
                output.Add(root);
            }

            if (root is IDictionary dictionary)
            {
                foreach (DictionaryEntry pair in dictionary)
                    CollectConditionObjects(pair.Value, output, depth + 1);
                return;
            }

            if (IsKeyValueEnumerable(root))
            {
                foreach (var pair in (IEnumerable)root)
                {
                    var pairValue = ReadMember(pair, "Value");
                    if (pairValue != null)
                        CollectConditionObjects(pairValue, output, depth + 1);
                }
                return;
            }

            if (root is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                    CollectConditionObjects(item, output, depth + 1);
                return;
            }

            for (var i = 0; i < QuestNestedContainerNames.Length; i++)
            {
                var nested = ReadMember(root, QuestNestedContainerNames[i]);
                if (nested != null && !ReferenceEquals(nested, root))
                    CollectConditionObjects(nested, output, depth + 1);
            }
        }

        private static string ResolveCurrentRaidMapKey(GameWorld world, Player player, string sceneName)
        {
            var worldLocation = ReadStringMember(world, "LocationId", "LocationID", "Location", "LocationName", "MapName");
            var key = CanonicalMapKey(worldLocation);
            if (!string.IsNullOrWhiteSpace(key))
                return key;

            var playerLocation = ReadStringMember(player, "LocationId", "LocationID", "Location", "LocationName");
            key = CanonicalMapKey(playerLocation);
            if (!string.IsNullOrWhiteSpace(key))
                return key;

            return CanonicalMapKey(sceneName);
        }

        private static string CanonicalMapKey(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            var token = raw.Trim().ToLowerInvariant();
            var compact = token.Replace(" ", string.Empty)
                               .Replace("-", string.Empty)
                               .Replace("_", string.Empty);

            switch (compact)
            {
                case "55f2d3fd4bdc2d5f408b4567":
                case "59fc81d786f774390775787e":
                    return "factory";
                case "56f40101d2720b2a4d8b45d6":
                    return "customs";
                case "5704e3c2d2720bac5b8b4567":
                    return "woods";
                case "5704e4dad2720bb55b8b4567":
                    return "lighthouse";
                case "5704e554d2720bac5b8b456e":
                    return "shoreline";
                case "5704e5fad2720bc05b8b4567":
                    return "reserve";
                case "5714dbc024597771384a510d":
                    return "interchange";
                case "5b0fc42d86f7744a585f9105":
                    return "laboratory";
                case "5714dc692459777137212e12":
                    return "streets";
                case "653e6760052c01c1c805532f":
                    return "groundzero";
                case "6733700029c367a3d40b02af":
                    return "labyrinth";
            }

            if (compact.Contains("factory4") || compact == "factory")
                return "factory";
            if (compact.Contains("bigmap") || compact.Contains("customs"))
                return "customs";
            if (compact.Contains("woods"))
                return "woods";
            if (compact.Contains("lighthouse"))
                return "lighthouse";
            if (compact.Contains("shoreline"))
                return "shoreline";
            if (compact.Contains("rezervbase") || compact.Contains("reserve"))
                return "reserve";
            if (compact.Contains("interchange"))
                return "interchange";
            if (compact.Contains("laboratory") || compact == "labs")
                return "laboratory";
            if (compact.Contains("tarkovstreets") || compact.Contains("streets"))
                return "streets";
            if (compact.Contains("sandbox") || compact.Contains("groundzero"))
                return "groundzero";
            if (compact.Contains("labyrinth"))
                return "labyrinth";
            if (compact.Contains("terminal"))
                return "terminal";
            if (compact.Contains("icebreaker"))
                return "icebreaker";

            return string.Empty;
        }

        private static string FriendlyLocationName(string raw)
        {
            switch (CanonicalMapKey(raw))
            {
                case "factory": return "Factory";
                case "customs": return "Customs";
                case "woods": return "Woods";
                case "lighthouse": return "Lighthouse";
                case "shoreline": return "Shoreline";
                case "reserve": return "Reserve";
                case "interchange": return "Interchange";
                case "laboratory": return "Labs";
                case "streets": return "Streets";
                case "groundzero": return "Ground Zero";
                case "labyrinth": return "Labyrinth";
                case "terminal": return "Terminal";
                case "icebreaker": return "Icebreaker";
                default: return string.Empty;
            }
        }

        private static CompassMarkerState ResolveExtractMarkerState(string statusText)
        {
            if (string.IsNullOrWhiteSpace(statusText))
                return CompassMarkerState.Unknown;
            if (statusText.IndexOf("UncompleteRequirements", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Requirement", StringComparison.OrdinalIgnoreCase) >= 0)
                return CompassMarkerState.Conditional;
            if (statusText.IndexOf("NotPresent", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Closed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Disabled", StringComparison.OrdinalIgnoreCase) >= 0)
                return CompassMarkerState.Closed;
            if (statusText.IndexOf("Countdown", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("RegularMode", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Available", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Open", StringComparison.OrdinalIgnoreCase) >= 0)
                return CompassMarkerState.Open;
            return CompassMarkerState.Unknown;
        }

        private static CompassMarkerState ResolveTrainMarkerState(string statusText)
        {
            if (string.IsNullOrWhiteSpace(statusText))
                return CompassMarkerState.Unknown;

            if (statusText.IndexOf("Countdown", StringComparison.OrdinalIgnoreCase) >= 0)
                return CompassMarkerState.Open;

            if (statusText.IndexOf("UncompleteRequirements", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Requirement", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Pending", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Conditional", StringComparison.OrdinalIgnoreCase) >= 0)
                return CompassMarkerState.Conditional;

            if (statusText.IndexOf("NotPresent", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Closed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Disabled", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("RegularMode", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Available", StringComparison.OrdinalIgnoreCase) >= 0 ||
                statusText.IndexOf("Open", StringComparison.OrdinalIgnoreCase) >= 0)
                return CompassMarkerState.Closed;

            return CompassMarkerState.Unknown;
        }

        private static bool IsArmoredTrainExtract(string rawName, string localizedName)
        {
            return ContainsTrainToken(rawName) || ContainsTrainToken(localizedName);
        }

        private static bool ContainsTrainToken(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;
            var value = text.Trim().ToLowerInvariant();
            return value == "train" || value.Contains("armored train") || value.Contains("armoured train") ||
                   value.Contains("exfil_train") || value.StartsWith("train ") || value.EndsWith(" train");
        }

        private static void AddDynamicWorldEventMarkers(GameWorld world, Player player, bool showAirdrops, bool showBtr)
        {
            if (world == null)
                return;

            if (showBtr)
                AddBtrMarker(world, player);

            if (showAirdrops && _airdropLandingHookAvailable)
                AddCachedAirdropMarkers();
        }

        private static void AddBtrMarker(GameWorld world, Player player)
        {
            try
            {

                var controller = world.BtrController;
                object source = controller != null ? (object)controller.BtrView : null;

                if (source == null && IsRuntimeSourceAlive(_cachedBtrRuntimeSource))
                    source = _cachedBtrRuntimeSource;

                if (source == null || !TryGetPosition(source, out var position))
                {
                    if (!IsRuntimeSourceAlive(_cachedBtrRuntimeSource))
                        _cachedBtrRuntimeSource = null;
                    return;
                }

                _cachedBtrRuntimeSource = source;
                var hostile = ResolveBtrHostile(controller != null ? (object)controller : source, player);
                AddMarker(CompassMarkerKind.Btr, "BTR", position, true,
                    hostile ? CompassMarkerState.Hostile : CompassMarkerState.Friendly, source);
            }
            catch (Exception ex)
            {
                Plugin.Debug("BTR compass marker resolve failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static bool ResolveBtrHostile(object source, Player player)
        {
            if (source == null)
                return false;

            var direct = TryReadBoolMember(source,
                "IsHostile", "Hostile", "isHostile", "IsEnemy", "IsAggressive", "Aggressive");
            if (direct.HasValue)
                return direct.Value;

            var shooter = ReadMember(source, "shooterBTR") ?? ReadMember(source, "ShooterBTR") ??
                          ReadMember(source, "BtrBotShooter") ?? ReadMember(source, "BTRShooter");
            if (shooter == null)
            {
                var nestedView = ReadMember(source, "BTRView") ?? ReadMember(source, "BtrView");
                if (nestedView != null)
                    shooter = ReadMember(nestedView, "shooterBTR") ?? ReadMember(nestedView, "ShooterBTR") ??
                              ReadMember(nestedView, "BtrBotShooter") ?? ReadMember(nestedView, "BTRShooter");
            }

            if (shooter != null && player != null)
            {
                var owner = ReadMember(shooter, "BotOwner") ?? ReadMember(shooter, "Owner") ??
                            ReadMember(shooter, "botOwner") ?? shooter;
                var memory = ReadMember(owner, "Memory");
                var goalEnemy = ReadMember(memory, "GoalEnemy") ?? ReadMember(owner, "GoalEnemy");
                var enemyPerson = ReadMember(goalEnemy, "Person") ?? ReadMember(goalEnemy, "Player") ??
                                  ReadMember(goalEnemy, "Enemy");
                if (ReferenceEquals(enemyPerson, player))
                    return true;

                var enemiesController = ReadMember(owner, "EnemiesController") ?? ReadMember(owner, "EnemyController");
                var isEnemy = TryInvoke(enemiesController, "IsEnemy", player) ?? TryInvoke(owner, "IsEnemy", player);
                if (isEnemy is bool enemyFlag)
                    return enemyFlag;
            }

            return false;
        }

        private static void AddCachedAirdropMarkers()
        {
            for (var i = CachedAirdropRuntimeSources.Count - 1; i >= 0; i--)
            {
                var candidate = CachedAirdropRuntimeSources[i];
                if (!IsRuntimeSourceAlive(candidate) || !TryGetPosition(candidate, out var position))
                {
                    CachedAirdropRuntimeSources.RemoveAt(i);
                    continue;
                }

                AddMarker(CompassMarkerKind.Airdrop, "AIRDROP", position, true,
                    CompassMarkerState.Open, candidate);
            }
        }

        private static bool IsRuntimeSourceAlive(object source)
        {
            if (source == null)
                return false;

            var unityObject = source as UnityEngine.Object;
            if (!ReferenceEquals(unityObject, null))
            {
                if (unityObject == null)
                    return false;

                var component = unityObject as Component;
                if (component != null)
                {
                    if (component.gameObject == null || !component.gameObject.activeInHierarchy)
                        return false;
                    var scene = component.gameObject.scene;

                    return scene.IsValid() && scene.isLoaded && !IsNonRaidScene(scene.name);
                }
            }

            return true;
        }

        private static int GetSceneHandle(Scene scene)
        {
            if (!scene.IsValid())
                return 0;

            try
            {
                var hash = scene.GetHashCode();
                if (hash != 0)
                    return hash;
            }
            catch
            {
            }

            var key = !string.IsNullOrEmpty(scene.path) ? scene.path : scene.name;
            return string.IsNullOrEmpty(key) ? 0 : StringComparer.Ordinal.GetHashCode(key);
        }

        private static void RefreshDynamicCompassMarkerRuntimeState(float now, Player player)
        {

            if (now >= _nextDynamicMarkerPositionRefresh)
            {
                _nextDynamicMarkerPositionRefresh = now + DynamicMarkerPositionRefreshInterval;
                for (var i = CompassMarkers.Count - 1; i >= 0; i--)
                {
                    var marker = CompassMarkers[i];
                    if (marker == null || marker.Kind != CompassMarkerKind.Btr || marker.RuntimeSource == null)
                        continue;

                    if (IsRuntimeSourceAlive(marker.RuntimeSource) &&
                        TryGetPosition(marker.RuntimeSource, out var livePosition))
                        marker.Position = livePosition;
                }
            }

            if (!_dynamicMarkerStateCycleActive)
            {
                if (now < _nextDynamicMarkerStateRefresh)
                    return;

                _dynamicMarkerStateCycleActive = true;
                _dynamicMarkerStateCursor = 0;
            }

            var processed = 0;
            var inspected = 0;
            while (_dynamicMarkerStateCursor < CompassMarkers.Count &&
                   processed < DynamicMarkerStatesPerFrame &&
                   inspected < DynamicMarkerEntriesInspectedPerFrame)
            {
                inspected++;
                var marker = CompassMarkers[_dynamicMarkerStateCursor];
                if (marker == null || marker.RuntimeSource == null)
                {
                    _dynamicMarkerStateCursor++;
                    continue;
                }

                if (marker.Kind == CompassMarkerKind.Airdrop)
                {

                    if (!IsRuntimeSourceAlive(marker.RuntimeSource))
                    {
                        CompassMarkers.RemoveAt(_dynamicMarkerStateCursor);
                        continue;
                    }

                    _dynamicMarkerStateCursor++;
                    continue;
                }

                var extractNeedsFallbackPolling =
                    (marker.Kind == CompassMarkerKind.Extract || marker.Kind == CompassMarkerKind.Train) &&
                    (!(marker.RuntimeSource is ExfiltrationPoint exfil) || !SubscribedExtractPoints.Contains(exfil));
                var relevant = extractNeedsFallbackPolling || marker.Kind == CompassMarkerKind.Btr;
                if (!relevant)
                {
                    _dynamicMarkerStateCursor++;
                    continue;
                }

                processed++;

                if (marker.Kind == CompassMarkerKind.Btr && !IsRuntimeSourceAlive(marker.RuntimeSource))
                {
                    CompassMarkers.RemoveAt(_dynamicMarkerStateCursor);
                    continue;
                }

                if (marker.Kind == CompassMarkerKind.Extract || marker.Kind == CompassMarkerKind.Train)
                {
                    var status = ReadMember(marker.RuntimeSource, "Status");
                    var statusText = status != null ? status.ToString() : string.Empty;
                    marker.State = marker.Kind == CompassMarkerKind.Train
                        ? ResolveTrainMarkerState(statusText)
                        : ResolveExtractMarkerState(statusText);
                }
                else if (marker.Kind == CompassMarkerKind.Btr)
                {
                    var controller = _raidWorld != null ? _raidWorld.BtrController : null;
                    marker.State = ResolveBtrHostile(controller != null ? (object)controller : marker.RuntimeSource, player)
                        ? CompassMarkerState.Hostile
                        : CompassMarkerState.Friendly;
                }

                _dynamicMarkerStateCursor++;
            }

            if (_dynamicMarkerStateCursor >= CompassMarkers.Count)
            {
                _dynamicMarkerStateCycleActive = false;
                _dynamicMarkerStateCursor = 0;
                _nextDynamicMarkerStateRefresh = now + DynamicMarkerStateRefreshInterval;
            }
        }

        private static void AddMarker(CompassMarkerKind kind, string name, Vector3 position, bool eligible)
        {
            AddMarker(kind, name, position, eligible, CompassMarkerState.Unknown, null);
        }

        private static void AddMarker(CompassMarkerKind kind, string name, Vector3 position, bool eligible,
            CompassMarkerState state, object runtimeSource)
        {
            if (float.IsNaN(position.x) || float.IsNaN(position.z))
                return;

            var cleanName = CleanMarkerName(name, kind);
            var markers = _buildingCompassSnapshot ? PendingCompassMarkers : CompassMarkers;

            if (kind == CompassMarkerKind.Transit)
            {
                var generic = IsGenericTransitLabel(cleanName);
                if (generic)
                {

                    var nearbyResolved = TryGetResolvedTransitNameNearPosition(position, 100f);
                    if (!string.IsNullOrWhiteSpace(nearbyResolved) && !IsGenericTransitLabel(nearbyResolved))
                    {
                        cleanName = CleanMarkerName(nearbyResolved, CompassMarkerKind.Transit);
                        generic = false;
                    }
                    else
                    {
                        var inferredDestination = InferTransitDestinationFromNearbyExtract(position);
                        if (!string.IsNullOrWhiteSpace(inferredDestination))
                        {
                            cleanName = "Transit to " + inferredDestination;
                            generic = false;
                            RememberResolvedTransitName(position, cleanName);
                        }
                    }
                }

                if (generic)
                    cleanName = "TRANSIT";

                for (var i = markers.Count - 1; i >= 0; i--)
                {
                    var existing = markers[i];
                    if (existing == null || existing.Kind != CompassMarkerKind.Transit)
                        continue;

                    var existingGeneric = IsGenericTransitLabel(existing.Name);
                    var mergeDistance = (generic || existingGeneric) ? 90f : 32f;
                    if ((existing.Position - position).sqrMagnitude > mergeDistance * mergeDistance)
                        continue;

                    if (generic && !existingGeneric)
                        return;
                    if (!generic && existingGeneric)
                    {
                        markers.RemoveAt(i);
                        continue;
                    }

                    if (!generic && !existingGeneric &&
                        string.Equals(existing.Name, cleanName, StringComparison.OrdinalIgnoreCase) &&
                        (existing.Position - position).sqrMagnitude <= 90f * 90f)
                        return;
                }
            }

            var key = BuildMarkerKey(kind, position, cleanName);
            var keys = _buildingCompassSnapshot ? PendingMarkerKeys : MarkerKeys;
            if (!keys.Add(key))
                return;

            markers.Add(new CompassMarkerRecord
            {
                Kind = kind,
                Name = cleanName,
                Position = position,
                Eligible = eligible,
                State = state,
                RuntimeSource = runtimeSource,
                CachedMarkerKey = key
            });
        }

        private static string BuildMarkerKey(CompassMarkerKind kind, Vector3 position, string cleanName)
        {
            return kind + ":" + Mathf.RoundToInt(position.x * 2f) + ":" +
                   Mathf.RoundToInt(position.z * 2f) + ":" + (cleanName ?? string.Empty);
        }

        private static string CleanMarkerName(string name, CompassMarkerKind kind)
        {
            var fallback = kind == CompassMarkerKind.Extract ? "EXTRACT" :
                           kind == CompassMarkerKind.Transit ? "TRANSIT" :
                           kind == CompassMarkerKind.Airdrop ? "AIRDROP" :
                           kind == CompassMarkerKind.Btr ? "BTR" :
                           kind == CompassMarkerKind.Train ? "TRAIN" : "QUEST";
            if (string.IsNullOrWhiteSpace(name))
                return fallback;

            var text = name.Trim().Replace("\n", " ").Replace("\r", " ");
            if (text.Length == 24)
            {
                var allHex = true;
                for (var i = 0; i < text.Length; i++)
                {
                    if (!Uri.IsHexDigit(text[i])) { allHex = false; break; }
                }
                if (allHex)
                    return fallback;
            }

            for (var i = 0; i < InternalMarkerNamePrefixes.Length; i++)
            {
                if (text.StartsWith(InternalMarkerNamePrefixes[i], StringComparison.OrdinalIgnoreCase))
                {
                    text = text.Substring(InternalMarkerNamePrefixes[i].Length);
                    break;
                }
            }
            if (text.EndsWith("(Clone)", StringComparison.OrdinalIgnoreCase))
                text = text.Substring(0, text.Length - 7).Trim();

            if (kind == CompassMarkerKind.Transit)
            {

                for (var i = 0; i < TransitDisplayPrefixes.Length; i++)
                {
                    if (!text.StartsWith(TransitDisplayPrefixes[i], StringComparison.OrdinalIgnoreCase))
                        continue;

                    var rawDestination = text.Substring(TransitDisplayPrefixes[i].Length).Trim();
                    var destination = FriendlyLocationName(rawDestination);
                    if (string.IsNullOrWhiteSpace(destination))
                        destination = rawDestination;

                    if (!string.IsNullOrWhiteSpace(destination))
                        return "Transit to " + destination;
                }

                var friendly = FriendlyLocationName(text);
                if (!string.IsNullOrWhiteSpace(friendly))
                    return "Transit to " + friendly;
            }

            if (text.IndexOf('_') >= 0)
                text = text.Replace('_', ' ');

            if (text.Length > 34)
                text = text.Substring(0, 31) + "...";
            return text;
        }

        private static object ReadMember(object instance, string name)
        {
            if (instance == null || string.IsNullOrWhiteSpace(name))
                return null;

            try
            {
                if (instance is IDictionary dictionary)
                {
                    if (dictionary.Contains(name))
                        return dictionary[name];
                    foreach (DictionaryEntry entry in dictionary)
                    {
                        if (entry.Key != null && string.Equals(entry.Key.ToString(), name, StringComparison.OrdinalIgnoreCase))
                            return entry.Value;
                    }
                    return null;
                }

                var type = instance.GetType();

                if (IsJsonObjectLike(type))
                {
                    foreach (var pair in (IEnumerable)instance)
                    {
                        if (pair == null)
                            continue;
                        var pairType = pair.GetType();
                        var keyProp = GetCachedKeyValueProperty(pairType, true);
                        var valueProp = GetCachedKeyValueProperty(pairType, false);
                        if (keyProp == null || valueProp == null)
                            continue;
                        var key = keyProp.GetValue(pair, null);
                        if (key != null && string.Equals(key.ToString(), name, StringComparison.OrdinalIgnoreCase))
                            return valueProp.GetValue(pair, null);
                    }
                }

                if (!MemberLookupCache.TryGetValue(type, out var members))
                {
                    members = new Dictionary<string, MemberInfo>(StringComparer.Ordinal);
                    MemberLookupCache[type] = members;
                }

                if (!members.TryGetValue(name, out var member))
                {
                    var prop = type.GetProperty(name, AnyInstance);
                    if (prop != null && prop.GetIndexParameters().Length == 0)
                        member = prop;
                    else
                        member = type.GetField(name, AnyInstance);
                    members[name] = member;
                }

                if (member is PropertyInfo property)
                    return property.GetValue(instance, null);
                if (member is FieldInfo field)
                    return field.GetValue(instance);

                if ((string.Equals(name, "Value", StringComparison.OrdinalIgnoreCase)) &&
                    type.FullName != null && type.FullName.IndexOf("Newtonsoft.Json.Linq.JValue", StringComparison.Ordinal) >= 0)
                {
                    var valueProp = type.GetProperty("Value", AnyInstance);
                    if (valueProp != null)
                        return valueProp.GetValue(instance, null);
                }
            }
            catch
            {

            }
            return null;
        }

        private static bool IsJsonObjectLike(Type type)
        {
            if (type == null)
                return false;
            if (JsonObjectLikeTypeCache.TryGetValue(type, out var cached))
                return cached;

            var fullName = type.FullName ?? string.Empty;
            var result = fullName.IndexOf("Newtonsoft.Json.Linq.JObject", StringComparison.Ordinal) >= 0;
            JsonObjectLikeTypeCache[type] = result;
            return result;
        }

        private static bool IsKeyValuePairType(Type type)
        {
            if (type == null)
                return false;
            if (KeyValuePairTypeCache.TryGetValue(type, out var cached))
                return cached;

            var result = false;
            try
            {
                result = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>);
            }
            catch { }

            KeyValuePairTypeCache[type] = result;
            return result;
        }

        private static PropertyInfo GetCachedKeyValueProperty(Type type, bool key)
        {
            if (type == null)
                return null;

            var cache = key ? KeyValueKeyPropertyCache : KeyValueValuePropertyCache;
            if (cache.TryGetValue(type, out var cached))
                return cached;

            PropertyInfo property = null;
            try { property = type.GetProperty(key ? "Key" : "Value", AnyInstance); }
            catch { }
            cache[type] = property;
            return property;
        }

        private static bool IsKeyValueEnumerable(object instance)
        {
            if (instance == null || instance is string || instance is IDictionary || !(instance is IEnumerable))
                return false;

            var type = instance.GetType();
            if (KeyValueEnumerableTypeCache.TryGetValue(type, out var cached))
                return cached;

            var result = IsJsonObjectLike(type);
            if (!result)
            {
                try
                {
                    var interfaces = type.GetInterfaces();
                    for (var i = 0; i < interfaces.Length; i++)
                    {
                        var it = interfaces[i];
                        if (!it.IsGenericType)
                            continue;
                        var definition = it.GetGenericTypeDefinition();
                        if (definition == typeof(IDictionary<,>) || definition == typeof(IReadOnlyDictionary<,>))
                        {
                            result = true;
                            break;
                        }
                    }
                }
                catch { }
            }

            KeyValueEnumerableTypeCache[type] = result;
            return result;
        }

        private static float ReadNumericMember(object instance, params string[] names)
        {
            if (instance == null)
                return 0f;
            try
            {
                if (instance is float directFloat) return directFloat;
                if (instance is double directDouble) return (float)directDouble;
                if (instance is int directInt) return directInt;
                if (instance is long directLong) return directLong;
                if (instance is decimal directDecimal) return (float)directDecimal;
            }
            catch { }
            for (var i = 0; i < names.Length; i++)
            {
                try
                {
                    var value = ReadMember(instance, names[i]);
                    if (value == null)
                        continue;
                    if (value is float f) return f;
                    if (value is double d) return (float)d;
                    if (value is int n) return n;
                    if (value is long l) return l;
                    if (value is decimal m) return (float)m;
                    if (value.GetType().IsPrimitive)
                        return Convert.ToSingle(value);
                    var nested = ReadMember(value, "Current") ?? ReadMember(value, "Value");
                    if (nested != null)
                        return Convert.ToSingle(nested);
                }
                catch { }
            }
            return 0f;
        }

        private static float ReadNestedNumericMember(object instance, params string[] names)
        {
            if (instance == null)
                return 0f;
            for (var i = 0; i < names.Length; i++)
            {
                try
                {
                    var value = ReadMember(instance, names[i]);
                    if (value == null)
                        continue;
                    if (value is float f) return f;
                    if (value is double d) return (float)d;
                    if (value is int n) return n;
                    if (value is long l) return l;
                    if (value is decimal m) return (float)m;
                    return Convert.ToSingle(value);
                }
                catch { }
            }
            return 0f;
        }

        private static int ReadIntMember(object instance, params string[] names)
        {
            if (instance == null)
                return -1;
            for (var i = 0; i < names.Length; i++)
            {
                try
                {
                    var value = ReadMember(instance, names[i]);
                    if (value != null)
                        return Convert.ToInt32(value);
                }
                catch { }
            }
            return -1;
        }

        private static string ReadStringMember(object instance, params string[] names)
        {
            if (instance == null)
                return string.Empty;
            for (var i = 0; i < names.Length; i++)
            {
                try
                {
                    var value = ReadMember(instance, names[i]);
                    if (value == null)
                        continue;
                    var text = CombatIntrospection.SafeToString(value);
                    if (!string.IsNullOrWhiteSpace(text))
                        return text;
                }
                catch { }
            }
            return string.Empty;
        }

        private static bool? TryReadBoolMember(object instance, params string[] names)
        {
            if (instance == null)
                return null;
            for (var i = 0; i < names.Length; i++)
            {
                try
                {
                    var value = ReadMember(instance, names[i]);
                    if (value is bool b)
                        return b;
                }
                catch { }
            }
            return null;
        }

        private static object TryInvokeNoArgs(object instance, string name)
        {
            if (instance == null)
                return null;

            var methods = GetCachedMethods(instance.GetType(), name, 0);
            for (var m = 0; m < methods.Length; m++)
            {
                try { return methods[m].Invoke(instance, null); }
                catch { }
            }
            return null;
        }

        private static object TryInvokeNoArgs(object instance, params string[] names)
        {
            if (instance == null)
                return null;

            for (var i = 0; i < names.Length; i++)
            {
                var methods = GetCachedMethods(instance.GetType(), names[i], 0);
                for (var m = 0; m < methods.Length; m++)
                {
                    try { return methods[m].Invoke(instance, null); }
                    catch { }
                }
            }
            return null;
        }

        private static object TryInvoke(object instance, string name, object argument)
        {
            if (instance == null)
                return null;

            var methods = GetCachedMethods(instance.GetType(), name, 1);
            SingleInvokeArgument[0] = argument;
            try
            {
                for (var i = 0; i < methods.Length; i++)
                {
                    try { return methods[i].Invoke(instance, SingleInvokeArgument); }
                    catch { }
                }
            }
            finally
            {
                SingleInvokeArgument[0] = null;
            }
            return null;
        }

        private static MethodInfo[] GetCachedMethods(Type type, string name, int argumentCount)
        {
            if (type == null || string.IsNullOrEmpty(name))
                return Array.Empty<MethodInfo>();

            if (!MethodLookupCache.TryGetValue(type, out var methodsByKey))
            {
                methodsByKey = new Dictionary<MethodLookupKey, MethodInfo[]>();
                MethodLookupCache[type] = methodsByKey;
            }

            var key = new MethodLookupKey(name, argumentCount);
            if (methodsByKey.TryGetValue(key, out var cached))
                return cached;

            try
            {
                var all = type.GetMethods(AnyInstance);
                var count = 0;
                for (var i = 0; i < all.Length; i++)
                {
                    if (string.Equals(all[i].Name, name, StringComparison.Ordinal) &&
                        all[i].GetParameters().Length == argumentCount)
                        count++;
                }

                if (count == 0)
                {
                    cached = Array.Empty<MethodInfo>();
                }
                else
                {
                    cached = new MethodInfo[count];
                    var write = 0;
                    for (var i = 0; i < all.Length; i++)
                    {
                        if (string.Equals(all[i].Name, name, StringComparison.Ordinal) &&
                            all[i].GetParameters().Length == argumentCount)
                            cached[write++] = all[i];
                    }
                }
            }
            catch
            {
                cached = Array.Empty<MethodInfo>();
            }

            methodsByKey[key] = cached;
            return cached;
        }

        private static void FillObjectList(object value, List<object> result)
        {
            result.Clear();
            if (value == null || value is string)
                return;

            if (value is IDictionary dictionary)
            {
                foreach (DictionaryEntry pair in dictionary)
                {
                    if (pair.Value != null)
                        result.Add(pair.Value);
                }
                return;
            }

            if (!(value is IEnumerable enumerable))
                return;

            foreach (var item in enumerable)
            {
                if (item == null)
                    continue;

                var itemType = item.GetType();
                if (IsKeyValuePairType(itemType))
                {
                    var pairValue = ReadMember(item, "Value");
                    if (pairValue != null)
                        result.Add(pairValue);
                }
                else
                {
                    result.Add(item);
                }
            }
        }

        private static void FillStringSet(object value, HashSet<string> result)
        {
            result.Clear();
            AppendStrings(value, result, 0);
        }

        private static void AppendStrings(object value, HashSet<string> result, int depth)
        {
            if (value == null || result == null || depth > 4)
                return;

            if (value is string text)
            {
                if (!string.IsNullOrWhiteSpace(text))
                    result.Add(text.Trim());
                return;
            }

            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum || value is decimal)
            {
                var scalar = CombatIntrospection.SafeToString(value);
                if (!string.IsNullOrWhiteSpace(scalar))
                    result.Add(scalar.Trim());
                return;
            }

            if (value is IDictionary dictionary)
            {
                foreach (DictionaryEntry pair in dictionary)
                    AppendStrings(pair.Value, result, depth + 1);
                return;
            }

            if (IsKeyValueEnumerable(value))
            {
                foreach (var pair in (IEnumerable)value)
                {
                    var pairValue = ReadMember(pair, "Value");
                    if (pairValue != null)
                        AppendStrings(pairValue, result, depth + 1);
                }
                return;
            }

            if (value is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                    AppendStrings(item, result, depth + 1);
                return;
            }

            var nested =
                ReadMember(value, "Id") ?? ReadMember(value, "ID") ?? ReadMember(value, "id") ?? ReadMember(value, "_id") ??
                ReadMember(value, "ZoneId") ?? ReadMember(value, "zoneId") ??
                ReadMember(value, "TriggerId") ?? ReadMember(value, "triggerId") ??
                ReadMember(value, "LocationId") ?? ReadMember(value, "locationId") ??
                ReadMember(value, "Target") ?? ReadMember(value, "target") ??
                ReadMember(value, "Value") ?? ReadMember(value, "value");
            if (nested != null && !ReferenceEquals(nested, value))
                AppendStrings(nested, result, depth + 1);
        }

        private static bool TryGetPosition(object instance, out Vector3 position)
        {
            position = Vector3.zero;
            if (instance == null)
                return false;
            try
            {
                if (instance is Component component)
                {
                    position = component.transform.position;
                    return true;
                }
                if (instance is GameObject gameObject)
                {
                    position = gameObject.transform.position;
                    return true;
                }
                var transform = ReadMember(instance, "transform") ?? ReadMember(instance, "Transform");
                if (transform is Transform t)
                {
                    position = t.position;
                    return true;
                }
                var direct = ReadMember(instance, "Position") ?? ReadMember(instance, "position");
                if (TryReadVector3(direct, out var vector))
                {
                    position = vector;
                    return true;
                }
            }
            catch { }
            return false;
        }
    }
}
