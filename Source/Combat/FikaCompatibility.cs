using System;
using System.Reflection;
using System.Threading;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class FikaCompatibility
    {
        private const string FikaAssemblyName = "Fika.Core";
        private const string ObservedPlayerTypeName = "Fika.Core.Main.Players.ObservedPlayer";
        private const string FikaPlayerTypeName = "Fika.Core.Main.Players.FikaPlayer";
        private const string FikaPluginTypeName = "Fika.Core.FikaPlugin";
        private const string SharedQuestControllerTypeName = "Fika.Core.Main.ClientClasses.ClientSharedQuestController";
        private const string FikaClientTypeName = "Fika.Core.Networking.FikaClient";
        private const string FikaHostServerTypeName = "Fika.Core.Networking.FikaServer";
        private const string BaseGameControllerTypeName = "Fika.Core.Main.GameMode.BaseGameController";
        private const string BtrSpawnPacketTypeName = "Fika.Core.Networking.Packets.Generic.SubPackets.BtrSpawn";
        private const string ExfilCountdownPacketTypeName = "Fika.Core.Networking.Packets.Generic.SubPackets.ExfilCountdown";

        private const BindingFlags DeclaredInstance = BindingFlags.Instance | BindingFlags.Public |
                                                      BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static Assembly _fikaAssembly;
        private static Assembly _pendingAssembly;
        private static Type _observedPlayerType;
        private static Type _fikaPlayerType;
        private static PropertyInfo _downedProperty;
        private static FieldInfo _downedField;
        private static Type _localDownedMemberType;
        private static PropertyInfo _localDownedProperty;
        private static FieldInfo _localDownedField;

        private static PropertyInfo _pluginInstanceProperty;
        private static PropertyInfo _pluginSettingsProperty;
        private static PropertyInfo _useBtrProperty;
        private static PropertyInfo _enableTransitsProperty;
        private static PropertyInfo _sharedQuestProgressionProperty;

        private static bool _initialized;
        private static bool _patchesApplied;
        private static bool _assemblyLoadSubscribed;

        private static bool _serverAllowsBtr = true;
        private static bool _serverAllowsTransits = true;
        private static bool _sharedQuestProgression;
        private static bool _runtimeSettingsKnown;
        private static float _nextSettingsProbe;
        private static bool _localPlayerDeadForHud;
        private static float _nextLocalDeathProbe;
        private static bool _localHudLifecycleHooksAvailable;
        private static Player _cachedFikaMainPlayer;
        private static Type _localHealthControllerType;
        private static FieldInfo _localHealthControllerBledOutField;
        private static PropertyInfo _worldMainPlayerProperty;
        private static FieldInfo _worldMainPlayerField;

        private static GameWorld _lastFikaWorld;
        private static float _nextWorldSyncProbe;
        private static int _worldSyncProbeCount;
        private static int _worldSyncProbeLimit = StartupWorldSyncProbeLimit;

        private const int StartupWorldSyncProbeLimit = 6;
        private const int ReconnectWorldSyncProbeLimit = 12;
        private const float WorldSyncProbeInterval = 0.50f;
        private const float RuntimeSettingsProbeInterval = 1.0f;
        private const float LocalHudStateProbeIntervalWithHooks = 1.0f;
        private const float LocalHudStateProbeIntervalFallback = 0.25f;

        internal static bool Active => _patchesApplied;
        internal static bool LocalPlayerDeadForHud => _patchesApplied && _localPlayerDeadForHud;
        internal static bool AllowsBtr => !_patchesApplied || !_runtimeSettingsKnown || _serverAllowsBtr;
        internal static bool AllowsTransits => !_patchesApplied || !_runtimeSettingsKnown || _serverAllowsTransits;
        internal static bool SharedQuestProgression => _patchesApplied && _runtimeSettingsKnown && _sharedQuestProgression;

        internal static void Initialize()
        {
            if (_initialized)
                return;

            _initialized = true;

            if (!TryFindAndPatchFika())
            {
                AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
                _assemblyLoadSubscribed = true;
                Plugin.Log?.LogInfo("ImpactCue Fika compatibility: Fika.Core not loaded; waiting for optional runtime detection.");
            }
        }

        internal static void Shutdown()
        {
            if (_assemblyLoadSubscribed)
            {
                try { AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad; }
                catch { }
                _assemblyLoadSubscribed = false;
            }

            Interlocked.Exchange(ref _pendingAssembly, null);
            _fikaAssembly = null;
            _observedPlayerType = null;
            _fikaPlayerType = null;
            _downedProperty = null;
            _downedField = null;
            _localDownedMemberType = null;
            _localDownedProperty = null;
            _localDownedField = null;
            _pluginInstanceProperty = null;
            _pluginSettingsProperty = null;
            _useBtrProperty = null;
            _enableTransitsProperty = null;
            _sharedQuestProgressionProperty = null;
            _patchesApplied = false;
            _initialized = false;
            _serverAllowsBtr = true;
            _serverAllowsTransits = true;
            _sharedQuestProgression = false;
            _runtimeSettingsKnown = false;
            _nextSettingsProbe = 0f;
            _localPlayerDeadForHud = false;
            _nextLocalDeathProbe = 0f;
            _localHudLifecycleHooksAvailable = false;
            _cachedFikaMainPlayer = null;
            _localHealthControllerType = null;
            _localHealthControllerBledOutField = null;
            _worldMainPlayerProperty = null;
            _worldMainPlayerField = null;
            _lastFikaWorld = null;
            _nextWorldSyncProbe = 0f;
            _worldSyncProbeCount = 0;
            _worldSyncProbeLimit = StartupWorldSyncProbeLimit;
        }

        internal static void Update()
        {
            if (!_patchesApplied)
            {
                if (!_initialized || Volatile.Read(ref _pendingAssembly) == null)
                    return;
                var loaded = Interlocked.Exchange(ref _pendingAssembly, null);
                if (loaded == null || !TryPatchFikaAssembly(loaded))
                    return;
            }

            var now = Time.realtimeSinceStartup;

            GameWorld world = null;
            try { world = Singleton<GameWorld>.Instance; }
            catch { }

            if (world == null || (!ReferenceEquals(world, _lastFikaWorld) && !IsFikaWorld(world)))
            {
                _localPlayerDeadForHud = false;
                _cachedFikaMainPlayer = null;
                _lastFikaWorld = null;
                _worldSyncProbeCount = 0;
                _worldSyncProbeLimit = StartupWorldSyncProbeLimit;
                _nextWorldSyncProbe = 0f;
                return;
            }

            if (!ReferenceEquals(world, _lastFikaWorld))
            {
                _localPlayerDeadForHud = false;
                _cachedFikaMainPlayer = null;
                _lastFikaWorld = world;
                _nextLocalDeathProbe = 0f;
                ArmWorldSyncProbes(now + 0.15f, StartupWorldSyncProbeLimit);
                RefreshServerBackedRuntimeSettings(true);
                _nextSettingsProbe = now + RuntimeSettingsProbeInterval;
            }
            else if (now >= _nextSettingsProbe)
            {
                _nextSettingsProbe = now + RuntimeSettingsProbeInterval;
                RefreshServerBackedRuntimeSettings(false);
            }

            if (now >= _nextLocalDeathProbe)
            {
                _nextLocalDeathProbe = now + (_localHudLifecycleHooksAvailable
                    ? LocalHudStateProbeIntervalWithHooks
                    : LocalHudStateProbeIntervalFallback);
                ProbeLocalPlayerHudState(world);
            }

            if (_worldSyncProbeCount >= _worldSyncProbeLimit || now < _nextWorldSyncProbe)
                return;

            _worldSyncProbeCount++;
            _nextWorldSyncProbe = now + WorldSyncProbeInterval;
            HudTelemetryRuntime.NotifyCompatibilityRuntimeSynchronized(world);
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            var assembly = args?.LoadedAssembly;
            if (assembly == null || !IsFikaAssembly(assembly))
                return;

            Interlocked.Exchange(ref _pendingAssembly, assembly);
        }

        private static bool TryFindAndPatchFika()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (var i = 0; i < assemblies.Length; i++)
            {
                var assembly = assemblies[i];
                if (!IsFikaAssembly(assembly))
                    continue;

                return TryPatchFikaAssembly(assembly);
            }

            return false;
        }

        private static bool TryPatchFikaAssembly(Assembly assembly)
        {
            if (_patchesApplied || assembly == null)
                return _patchesApplied;

            try
            {
                var observedPlayerType = assembly.GetType(ObservedPlayerTypeName, false);
                if (observedPlayerType == null || !typeof(Player).IsAssignableFrom(observedPlayerType))
                {
                    Plugin.Log?.LogWarning("ImpactCue Fika compatibility: ObservedPlayer type was not found in Fika.Core.");
                    return false;
                }

                _fikaAssembly = assembly;
                _observedPlayerType = observedPlayerType;
                _fikaPlayerType = assembly.GetType(FikaPlayerTypeName, false);
                _downedProperty = observedPlayerType.GetProperty("Downed", AnyInstance);
                _downedField = observedPlayerType.GetField("Downed", AnyInstance);
                CacheFikaSettingsMembers(assembly);
                var shotPatched = 0;
                var killPatched = 0;
                foreach (var method in observedPlayerType.GetMethods(DeclaredInstance))
                {
                    try
                    {
                        if (IsObservedShotMethod(method))
                        {
                            if (ImpactPatch.Install<ImpactCueObservedShotPatch>(method)) shotPatched++;
                        }
                        else if (method.Name == "OnBeenKilledByAggressor")
                        {
                            if (ImpactPatch.Install<ImpactCueObservedKillPatch>(method)) killPatched++;
                        }
                    }
                    catch (Exception ex)
                    {
                        LogPatchFailure(observedPlayerType, method, ex);
                    }
                }

                if (shotPatched == 0)
                {
                    Plugin.Log?.LogWarning("ImpactCue Fika compatibility: no ObservedPlayer shot methods were patchable.");
                    return false;
                }

                var questPatched = PatchNamedMethods<ImpactCueSharedQuestRuntimePatch>(
                    assembly.GetType(SharedQuestControllerTypeName, false),
                    new[] { "ReceiveQuestPacket", "ReceiveQuestItemPacket", "ReceiveQuestDropItemPacket" });

                var fikaClientType = assembly.GetType(FikaClientTypeName, false);
                var reconnectPatched = PatchNamedMethods<ImpactCueReconnectPacketPatch>(fikaClientType,
                    new[] { "OnReconnectPacketReceived" });
                var transitPatched = PatchNamedMethods<ImpactCueTransitRuntimePatch>(fikaClientType,
                    new[] { "OnSyncTransitControllersPacketReceived", "OnTransitEventPacketReceived" });
                var dynamicWorldPatched = PatchNamedMethods<ImpactCueBtrRuntimePatch>(fikaClientType,
                    new[] { "OnSpawnSyncObjectPacketReceived" });
                transitPatched += PatchNamedMethods<ImpactCueTransitRuntimePatch>(
                    assembly.GetType(FikaHostServerTypeName, false),
                    new[] { "OnSyncTransitControllersPacketReceived", "OnTransitInteractPacketReceived" });

                var baseGameControllerType = assembly.GetType(BaseGameControllerTypeName, false);
                transitPatched += PatchNamedMethods<ImpactCueTransitRuntimePatch>(baseGameControllerType,
                    new[] { "InitializeTransitSystem" });

                var btrPatched = PatchNamedMethods<ImpactCueBtrRuntimePatch>(baseGameControllerType,
                    new[] { "InitBTRController" });
                btrPatched += PatchNamedMethods<ImpactCueBtrRuntimePatch>(
                    assembly.GetType(BtrSpawnPacketTypeName, false),
                    new[] { "Execute" });
                dynamicWorldPatched += btrPatched;

                var extractPatched = PatchNamedMethods<ImpactCueExtractRuntimePatch>(
                    assembly.GetType(ExfilCountdownPacketTypeName, false),
                    new[] { "Execute" });

                var localDeathPatched = PatchNamedMethods<ImpactCueLocalPlayerDeathPatch>(
                    _fikaPlayerType,
                    new[] { "OnDead" });
                var localDownedPatched = PatchNamedMethods<ImpactCueLocalPlayerDownedStatePatch>(
                    _fikaPlayerType,
                    new[] { "ToggleDowned" });
                _localHudLifecycleHooksAvailable = localDeathPatched > 0 && localDownedPatched > 0;

                _patchesApplied = true;
                RefreshServerBackedRuntimeSettings(true);

                if (_assemblyLoadSubscribed)
                {
                    try { AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad; }
                    catch { }
                    _assemblyLoadSubscribed = false;
                }

                var version = assembly.GetName().Version;
                Plugin.Log?.LogInfo("ImpactCue Fika compatibility active: Fika.Core " +
                    (version != null ? version.ToString() : "detected") +
                    ", observedShots=" + shotPatched +
                    ", observedKills=" + killPatched +
                    ", sharedQuest=" + questPatched +
                    ", reconnect=" + reconnectPatched +
                    ", transit=" + transitPatched +
                    ", dynamicWorld=" + dynamicWorldPatched +
                    ", extract=" + extractPatched +
                    ", localDeath=" + localDeathPatched +
                    ", localDowned=" + localDownedPatched + ".");
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue Fika compatibility initialization failed: " +
                    ex.GetType().Name + ": " + ex.Message);
                return false;
            }
        }

        private static void ProbeLocalPlayerHudState(GameWorld world)
        {
            if (world == null)
                return;

            try
            {
                var player = GetWorldMainPlayer(world);
                if (player == null)
                    return;

                var controller = player.ActiveHealthController;
                if (controller == null)
                    return;

                if (controller.IsAlive)
                {
                    SetLocalPlayerDeadForHud(false, "local player is alive/revived");
                    return;
                }

                if (_localPlayerDeadForHud || IsFikaBledOut(controller))
                {
                    SetLocalPlayerDeadForHud(true, "local player is dead/bleedout complete");
                    return;
                }

                if (IsFikaDowned(player))
                {
                    SetLocalPlayerDeadForHud(false, "local player is downed/revivable");
                    return;
                }

                SetLocalPlayerDeadForHud(true, "local player is dead");
            }
            catch (Exception ex)
            {
                Plugin.Debug("Fika local HUD-state probe failed: " +
                             ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static Player GetWorldMainPlayer(GameWorld world)
        {
            if (world == null)
                return null;

            try
            {
                if (_cachedFikaMainPlayer != null && _cachedFikaMainPlayer.IsYourPlayer)
                    return _cachedFikaMainPlayer;

                Player ownerPlayer = null;
                try { ownerPlayer = GamePlayerOwner.MyPlayer; }
                catch { ownerPlayer = null; }
                if (ownerPlayer != null && ownerPlayer.IsYourPlayer)
                {
                    _cachedFikaMainPlayer = ownerPlayer;
                    return ownerPlayer;
                }

                var type = world.GetType();
                if ((_worldMainPlayerProperty != null && _worldMainPlayerProperty.DeclaringType != null &&
                     !_worldMainPlayerProperty.DeclaringType.IsAssignableFrom(type)) ||
                    (_worldMainPlayerField != null && _worldMainPlayerField.DeclaringType != null &&
                     !_worldMainPlayerField.DeclaringType.IsAssignableFrom(type)))
                {
                    _worldMainPlayerProperty = null;
                    _worldMainPlayerField = null;
                }

                if (_worldMainPlayerProperty == null && _worldMainPlayerField == null)
                {
                    _worldMainPlayerProperty = type.GetProperty("MainPlayer", AnyInstance);
                    _worldMainPlayerField = type.GetField("MainPlayer", AnyInstance);
                }

                var resolved = (_worldMainPlayerProperty != null
                        ? _worldMainPlayerProperty.GetValue(world, null)
                        : _worldMainPlayerField != null ? _worldMainPlayerField.GetValue(world) : null) as Player;
                if (resolved != null && resolved.IsYourPlayer)
                    _cachedFikaMainPlayer = resolved;
                return resolved;
            }
            catch
            {
                return null;
            }
        }

        private static void SetLocalPlayerDeadForHud(bool dead, string reason)
        {
            if (_localPlayerDeadForHud == dead)
                return;

            _localPlayerDeadForHud = dead;
            HudTelemetryRuntime.NotifyCompatibilityLocalPlayerHudStateChanged();

            if (dead)
                Plugin.Debug("Fika local player confirmed dead; ImpactCue HUD hidden for spectate (" + reason + ").");
            else
                Plugin.Debug("Fika local player HUD restored (" + reason + ").");
        }

        private static int PatchNamedMethods<T>(Type type, string[] names) where T : ImpactPatch, new()
        {
            if (type == null || names == null)
                return 0;

            var patched = 0;
            var methods = type.GetMethods(AnyInstance);
            for (var i = 0; i < methods.Length; i++)
            {
                var method = methods[i];
                var match = false;
                for (var n = 0; n < names.Length; n++)
                {
                    if (method.Name == names[n])
                    {
                        match = true;
                        break;
                    }
                }

                if (!match)
                    continue;

                try
                {
                    if (ImpactPatch.Install<T>(method)) patched++;
                }
                catch (Exception ex)
                {
                    LogPatchFailure(type, method, ex);
                }
            }

            return patched;
        }

        private static void LogPatchFailure(Type type, MethodInfo method, Exception ex)
        {
            Plugin.Log?.LogWarning("ImpactCue Fika compatibility: could not patch " +
                (type != null ? type.FullName : "<unknown>") + "." +
                (method != null ? method.Name : "<unknown>") + ": " + ex.Message);
        }

        private static bool IsObservedShotMethod(MethodInfo method)
        {
            if (method == null)
                return false;

            if (method.Name != "ApplyShot" &&
                method.Name != "ApplyClientShot" &&
                method.Name != "HandleSniperShot")
                return false;

            var parameters = method.GetParameters();
            return parameters.Length >= 4 &&
                   parameters[0].ParameterType == typeof(DamageInfo) &&
                   parameters[1].ParameterType == typeof(EBodyPart) &&
                   parameters[2].ParameterType == typeof(EBodyPartColliderType) &&
                   parameters[3].ParameterType == typeof(EArmorPlateCollider);
        }

        private static void CacheFikaSettingsMembers(Assembly assembly)
        {
            try
            {
                var pluginType = assembly?.GetType(FikaPluginTypeName, false);
                _pluginInstanceProperty = pluginType?.GetProperty("Instance", AnyStatic);
                _pluginSettingsProperty = pluginType?.GetProperty("Settings", AnyInstance);

                var settingsType = _pluginSettingsProperty?.PropertyType;
                _useBtrProperty = settingsType?.GetProperty("UseBTR", AnyInstance);
                _enableTransitsProperty = settingsType?.GetProperty("EnableTransits", AnyInstance);
                _sharedQuestProgressionProperty = settingsType?.GetProperty("SharedQuestProgression", AnyInstance);
            }
            catch
            {
                _pluginInstanceProperty = null;
                _pluginSettingsProperty = null;
                _useBtrProperty = null;
                _enableTransitsProperty = null;
                _sharedQuestProgressionProperty = null;
            }
        }

        private static void RefreshServerBackedRuntimeSettings(bool force)
        {
            if (_fikaAssembly == null)
                return;

            try
            {
                if (_pluginInstanceProperty == null || _pluginSettingsProperty == null)
                    CacheFikaSettingsMembers(_fikaAssembly);

                var plugin = _pluginInstanceProperty?.GetValue(null, null);
                var settings = plugin != null ? _pluginSettingsProperty?.GetValue(plugin, null) : null;
                if (settings == null)
                    return;

                var useBtr = ReadBoolProperty(settings, _useBtrProperty, true);
                var enableTransits = ReadBoolProperty(settings, _enableTransitsProperty, true);
                var sharedQuest = ReadBoolProperty(settings, _sharedQuestProgressionProperty, false);

                var first = !_runtimeSettingsKnown;
                var btrChanged = first || useBtr != _serverAllowsBtr;
                var transitChanged = first || enableTransits != _serverAllowsTransits;
                var questChanged = first || sharedQuest != _sharedQuestProgression;

                _serverAllowsBtr = useBtr;
                _serverAllowsTransits = enableTransits;
                _sharedQuestProgression = sharedQuest;
                _runtimeSettingsKnown = true;

                if (!force && !btrChanged && !transitChanged && !questChanged)
                    return;

                if (transitChanged)
                    HudTelemetryRuntime.NotifyCompatibilityTransitRuntimeChanged();
                if (btrChanged)
                    HudTelemetryRuntime.NotifyCompatibilityDynamicWorldChanged();
                if (questChanged)
                    HudTelemetryRuntime.NotifyCompatibilityQuestRuntimeChanged();

                Plugin.Debug("Fika server-backed settings: transits=" + enableTransits +
                             ", btr=" + useBtr +
                             ", sharedQuest=" + sharedQuest + ".");
            }
            catch (Exception ex)
            {
                Plugin.Debug("Fika runtime-settings read failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static bool ReadBoolProperty(object instance, PropertyInfo property, bool fallback)
        {
            if (instance == null || property == null || property.PropertyType != typeof(bool))
                return fallback;

            try { return (bool)property.GetValue(instance, null); }
            catch { return fallback; }
        }

        private static bool? TryReadBool(object source, string memberName)
        {
            if (source == null || string.IsNullOrWhiteSpace(memberName))
                return null;

            try
            {
                var type = source.GetType();
                var property = type.GetProperty(memberName, AnyInstance);
                if (property != null && property.PropertyType == typeof(bool))
                    return (bool)property.GetValue(source, null);

                var field = type.GetField(memberName, AnyInstance);
                if (field != null && field.FieldType == typeof(bool))
                    return (bool)field.GetValue(source);
            }
            catch { }

            return null;
        }

        private static string ReadMemberText(object source, string memberName)
        {
            if (RuntimeValue.IsMissing(source) || string.IsNullOrWhiteSpace(memberName))
                return string.Empty;

            try
            {
                var type = source.GetType();
                var property = type.GetProperty(memberName, AnyInstance);
                if (property != null && property.GetIndexParameters().Length == 0)
                    return RuntimeValue.Text(property.GetValue(source, null));

                var field = type.GetField(memberName, AnyInstance);
                if (field != null)
                    return RuntimeValue.Text(field.GetValue(source));
            }
            catch { }

            return string.Empty;
        }

        private static void ArmCurrentWorldSyncProbes(int limit)
        {
            var now = Time.realtimeSinceStartup;
            var world = GetCurrentFikaWorld();
            if (world != null)
            {
                _lastFikaWorld = world;
                var player = GetWorldMainPlayer(world);
                if (player != null)
                    _cachedFikaMainPlayer = player;
            }
            ArmWorldSyncProbes(now, limit);
        }

        private static void ArmWorldSyncProbes(float firstAt, int limit)
        {
            _worldSyncProbeCount = 0;
            _worldSyncProbeLimit = Math.Max(StartupWorldSyncProbeLimit, limit);
            _nextWorldSyncProbe = firstAt;
        }

        private static GameWorld GetCurrentFikaWorld()
        {
            try
            {
                var world = Singleton<GameWorld>.Instance;
                return world != null && IsFikaWorld(world) ? world : null;
            }
            catch
            {
                return null;
            }
        }

        private static bool ResolveActualDeath(Player victim)
        {
            if (victim == null || IsFikaDowned(victim))
                return false;

            try
            {
                var controller = victim.HealthController;
                return controller != null && !controller.IsAlive;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsFikaBledOut(object healthController)
        {
            if (healthController == null)
                return false;

            try
            {
                var runtimeType = healthController.GetType();
                if (!ReferenceEquals(_localHealthControllerType, runtimeType))
                {
                    _localHealthControllerType = runtimeType;
                    _localHealthControllerBledOutField = runtimeType.GetField("_bledOut", AnyInstance);
                }

                return _localHealthControllerBledOutField != null &&
                       _localHealthControllerBledOutField.FieldType == typeof(bool) &&
                       (bool)_localHealthControllerBledOutField.GetValue(healthController);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsFikaDowned(Player player)
        {
            if (player == null)
                return false;

            try
            {
                if (_observedPlayerType != null && _observedPlayerType.IsInstanceOfType(player))
                {
                    if (_downedProperty != null && _downedProperty.PropertyType == typeof(bool))
                        return (bool)_downedProperty.GetValue(player, null);
                    if (_downedField != null && _downedField.FieldType == typeof(bool))
                        return (bool)_downedField.GetValue(player);
                }

                var runtimeType = player.GetType();
                if (_fikaPlayerType != null && _fikaPlayerType.IsAssignableFrom(runtimeType))
                {
                    if (!ReferenceEquals(_localDownedMemberType, runtimeType))
                    {
                        _localDownedMemberType = runtimeType;
                        _localDownedProperty = runtimeType.GetProperty("Downed", AnyInstance);
                        _localDownedField = runtimeType.GetField("Downed", AnyInstance);
                    }

                    if (_localDownedProperty != null && _localDownedProperty.PropertyType == typeof(bool))
                        return (bool)_localDownedProperty.GetValue(player, null);
                    if (_localDownedField != null && _localDownedField.FieldType == typeof(bool))
                        return (bool)_localDownedField.GetValue(player);
                }
            }
            catch { }

            return false;
        }

        private static bool IsFikaWorld(GameWorld world)
        {
            if (world == null)
                return false;

            try
            {
                var type = world.GetType();
                var assembly = type.Assembly;

                if (_fikaAssembly != null && ReferenceEquals(assembly, _fikaAssembly))
                    return true;

                return IsFikaAssembly(assembly) ||
                       (type.FullName != null &&
                        type.FullName.StartsWith("Fika.Core.", StringComparison.Ordinal));
            }
            catch
            {
                return false;
            }
        }

        private static bool IsFikaAssembly(Assembly assembly)
        {
            if (assembly == null)
                return false;

            try
            {
                return string.Equals(assembly.GetName().Name, FikaAssemblyName, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private sealed class ImpactCueSharedQuestRuntimePatch : ImpactPatch
        {
            [PatchPostfix]
            private static void SharedQuestRuntimePostfix()
            {
                try
                {
                    HudTelemetryRuntime.NotifyCompatibilityQuestRuntimeChanged();
                    ArmCurrentWorldSyncProbes(StartupWorldSyncProbeLimit);
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika shared-quest refresh failed: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        private sealed class ImpactCueTransitRuntimePatch : ImpactPatch
        {
            [PatchPostfix]
            private static void TransitRuntimePostfix()
            {
                try
                {
                    RefreshServerBackedRuntimeSettings(false);
                    HudTelemetryRuntime.NotifyCompatibilityTransitRuntimeChanged();
                    ArmCurrentWorldSyncProbes(StartupWorldSyncProbeLimit);
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika transit refresh failed: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        private sealed class ImpactCueBtrRuntimePatch : ImpactPatch
        {
            [PatchPostfix]
            private static void BtrRuntimePostfix()
            {
                try
                {
                    RefreshServerBackedRuntimeSettings(false);
                    HudTelemetryRuntime.NotifyCompatibilityDynamicWorldChanged();
                    ArmCurrentWorldSyncProbes(StartupWorldSyncProbeLimit);
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika BTR refresh failed: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        private sealed class ImpactCueExtractRuntimePatch : ImpactPatch
        {
            [PatchPostfix]
            private static void ExtractRuntimePostfix()
            {
                try
                {
                    HudTelemetryRuntime.NotifyCompatibilityExtractRuntimeChanged();
                    ArmCurrentWorldSyncProbes(StartupWorldSyncProbeLimit);
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika extract/train refresh failed: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        private sealed class ImpactCueLocalPlayerDeathPatch : ImpactPatch
        {
            [PatchPostfix]
            private static void LocalPlayerDeathPostfix(object __instance)
            {
                try
                {
                    if (!(__instance is Player player))
                        return;

                    if (!player.IsYourPlayer)
                        return;

                    _cachedFikaMainPlayer = player;

                    SetLocalPlayerDeadForHud(true, "local player died");
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika local-death HUD bridge failed: " +
                                 ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        private sealed class ImpactCueLocalPlayerDownedStatePatch : ImpactPatch
        {
            [PatchPostfix]
            private static void LocalPlayerDownedStatePostfix(object __instance, bool __0)
            {
                try
                {
                    if (!(__instance is Player player) || !player.IsYourPlayer)
                        return;

                    _cachedFikaMainPlayer = player;
                    SetLocalPlayerDeadForHud(false,
                        __0 ? "local player entered downed state" : "local player revived");
                    _nextLocalDeathProbe = Time.realtimeSinceStartup + LocalHudStateProbeIntervalWithHooks;
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika local downed/revive HUD bridge failed: " +
                                 ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        private sealed class ImpactCueReconnectPacketPatch : ImpactPatch
        {
            [PatchPostfix]
            private static void ReconnectPacketPostfix(object __0)
            {
                try
                {
                    var packet = __0;
                    if (packet == null)
                    {
                        ArmCurrentWorldSyncProbes(ReconnectWorldSyncProbeLimit);
                        return;
                    }

                    var isRequest = TryReadBool(packet, "IsRequest");
                    if (isRequest.HasValue && isRequest.Value)
                        return;

                    var typeText = ReadMemberText(packet, "Type");
                    if (string.Equals(typeText, "Quests", StringComparison.OrdinalIgnoreCase))
                        HudTelemetryRuntime.NotifyCompatibilityQuestRuntimeChanged();

                    if (string.Equals(typeText, "Finished", StringComparison.OrdinalIgnoreCase))
                    {
                        RefreshServerBackedRuntimeSettings(true);
                        HudTelemetryRuntime.NotifyCompatibilityRuntimeSynchronized(GetCurrentFikaWorld());
                    }

                    ArmCurrentWorldSyncProbes(ReconnectWorldSyncProbeLimit);
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika reconnect refresh failed: " +
                                 ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        private sealed class ImpactCueObservedKillPatch : ImpactPatch
        {
            [PatchPostfix]
            private static void ObservedKillPostfix(
                object __instance,
                object __0,
                object __1,
                EBodyPart __2)
            {
                try
                {
                    if (Plugin.ImpactCueEnabled == null || !Plugin.ImpactCueEnabled.Value)
                        return;
                    if (!(__instance is Player victim) || IsFikaDowned(victim))
                        return;

                    object aggressor = __0;
                    object killWeapon = null;
                    if (__1 is DamageInfo damageInfo)
                    {
                        killWeapon = damageInfo.Weapon;
                        if (aggressor == null && damageInfo.Player != null)
                            aggressor = damageInfo.Player;
                    }

                    var bodyPart = __2;
                    var localKill = CombatIntrospection.IsLocalActor(aggressor);
                    CombatRuntime.ReportKill(victim, aggressor, bodyPart, true, localKill, killWeapon, __1 is DamageInfo hit ? hit : null);
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika observed-kill bridge failed: " +
                                 ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        private sealed class ImpactCueObservedShotPatch : ImpactPatch
        {
            [PatchPrefix]
            private static void ObservedShotPrefix(object __instance, DamageInfo __0, EBodyPart __1,
                EBodyPartColliderType __2, EArmorPlateCollider __3, out int __state)
            {
                __state = 0;
                try
                {
                    if (Plugin.ImpactCueEnabled == null || !Plugin.ImpactCueEnabled.Value)
                        return;
                    if (!(__instance is Player victim) || __0.Player == null)
                        return;
                    if ((__0.DamageType & EDamageType.Bullet) == 0)
                        return;
                    if (!CombatIntrospection.IsLocalActor(__0.Player))
                        return;

                    __state = ShotCorrelationContext.Begin(victim, __1, __2, __3);
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika shot correlation begin failed: " +
                                 ex.GetType().Name + ": " + ex.Message);
                }
            }
            [PatchPostfix]
            private static void ObservedShotPostfix(
                object __instance,
                DamageInfo __0,
                EBodyPart __1,
                PlayerHitInfo __result,
                MethodBase __originalMethod)
            {
                try
                {
                    if (Plugin.ImpactCueEnabled == null || !Plugin.ImpactCueEnabled.Value)
                        return;
                    if (!(__instance is Player victim) || __result == null)
                        return;

                    var info = __0;
                    if (info.Player == null)
                        return;

                    var localAggressor = CombatIntrospection.IsLocalActor(info.Player);
                    var wantsLocalHitFeedback = localAggressor &&
                        ((Plugin.EnableHitMarker != null && Plugin.EnableHitMarker.Value) ||
                         (Plugin.ShowDamageNumber != null && Plugin.ShowDamageNumber.Value) ||
                         (Plugin.HitSoundEnabled != null && Plugin.HitSoundEnabled.Value) ||
                         (Plugin.ArmorHitIconEnabled != null && Plugin.ArmorHitIconEnabled.Value));
                    var trackKillFeedHit = Plugin.EnableKillFeed != null && Plugin.EnableKillFeed.Value &&
                                           (localAggressor || (Plugin.OwnKillsOnly != null && !Plugin.OwnKillsOnly.Value));
                    if (!wantsLocalHitFeedback && !trackKillFeedHit)
                        return;

                    var bodyPart = __1;
                    var lethal = ResolveActualDeath(victim);
                    if (trackKillFeedHit)
                        CombatRuntime.RecordBulletHit(victim, info, bodyPart, true, lethal, localAggressor);

                    if (!wantsLocalHitFeedback || victim.IsYourPlayer)
                        return;

                    bool? armorContact = null;
                    if (__originalMethod == null || __originalMethod.Name != "HandleSniperShot")
                        armorContact = __result.Material != MaterialType.Body;

                    CombatRuntime.ReportHit(victim, info, bodyPart, true, lethal, armorContact);
                }
                catch (Exception ex)
                {
                    Plugin.Debug("Fika observed-hit bridge failed: " +
                                 ex.GetType().Name + ": " + ex.Message);
                }
            }
            [PatchFinalizer]
            private static Exception ObservedShotFinalizer(Exception __exception, int __state)
            {
                if (__state > 0)
                {
                    ArmorContactTracker.DiscardContext(__state);
                    ShotCorrelationContext.End(__state);
                }

                return __exception;
            }
        }
    }
}
