using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.Interactive;
using EFT.Vehicle;
using HarmonyLib;

namespace Dizzlow.ImpactCue
{

    internal static class RaidRuntimePatcher
    {
        private const BindingFlags DeclaredInstance =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        internal static void Apply(Harmony harmony)
        {
            var gameStartedHooks = PatchGameWorldStarted(harmony);
            HudTelemetryRuntime.SetGameWorldStartedHookAvailable(gameStartedHooks > 0);

            var battleUiHooks = PatchBattleUiShow(harmony);
            HudTelemetryRuntime.SetBattleUiShowHookAvailable(battleUiHooks > 0);

            var airdropHooks = PatchAirdropLanding(harmony);
            HudTelemetryRuntime.SetAirdropLandingHookAvailable(airdropHooks > 0);

            var transitTimerHooks = PatchTransitTimerSet(harmony);
            HudTelemetryRuntime.SetTransitTimerUiHookAvailable(transitTimerHooks > 0);

            var btrPassengerHooks = PatchBtrPassengerLifecycle(harmony);
            HudTelemetryRuntime.SetBtrPassengerLifecycleHookAvailable(btrPassengerHooks >= 2);

            PatchQuestTriggerAwake(harmony);
            // Skip TriggerWithId.SetId on IL2CPP: its native body is ICF-folded with 230+ unrelated setters
            // (e.g. AmplifyMotionPostProcess.set_Instance), causing an access violation on startup if detoured.
            // Dynamic MOD quest zones automatically use the sliced scene-index fallback.

            var targets = FindExfilInitializationTargets();
            if (targets.Count == 0)
            {
                Plugin.Log?.LogWarning(
                    "ImpactCue: no exfil initialization method candidate was patchable. " +
                    "GameWorld runtime capture fallback remains enabled.");
                return;
            }

            var postfixMethod = typeof(RaidRuntimePatcher).GetMethod(
                nameof(ExfilInitializationPostfix),
                BindingFlags.Static | BindingFlags.NonPublic);
            var postfix = new HarmonyMethod(postfixMethod);

            var patched = 0;
            for (var i = 0; i < targets.Count; i++)
            {
                var method = targets[i];
                try
                {
                    harmony.CreateProcessor(method).AddPostfix(postfix).Patch();
                    patched++;
                    Plugin.Log?.LogInfo(
                        "ImpactCue exfil init hook: " +
                        method.DeclaringType?.FullName + "." + method.Name +
                        " (" + method.GetParameters().Length + " args)");
                }
                catch (Exception ex)
                {
                    Plugin.Log?.LogWarning(
                        "ImpactCue: could not patch exfil init candidate " +
                        method.DeclaringType?.FullName + "." + method.Name + ": " + ex.Message);
                }
            }

            Plugin.Log?.LogInfo("ImpactCue exfil initialization hooks ready: " + patched);
        }

        private static int PatchBtrPassengerLifecycle(Harmony harmony)
        {
            var patched = 0;
            try
            {
                var attachedPostfix = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(BtrPassengerAttachedPostfix), BindingFlags.Static | BindingFlags.NonPublic);
                var detachedPostfix = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(BtrPassengerDetachedPostfix), BindingFlags.Static | BindingFlags.NonPublic);

                var addPassenger = AccessTools.Method(typeof(BTRSide), nameof(BTRSide.AddPassenger),
                    new[] { typeof(Player), typeof(int) });
                if (addPassenger != null && attachedPostfix != null)
                {
                    harmony.CreateProcessor(addPassenger)
                        .AddPostfix(new HarmonyMethod(attachedPostfix))
                        .Patch();
                    patched++;
                }

                var removePassenger = AccessTools.Method(typeof(BTRSide), nameof(BTRSide.RemovePassenger),
                    new[] { typeof(Player) });
                if (removePassenger != null && detachedPostfix != null)
                {
                    harmony.CreateProcessor(removePassenger)
                        .AddPostfix(new HarmonyMethod(detachedPostfix))
                        .Patch();
                    patched++;
                }

                if (patched >= 2)
                    Plugin.Log?.LogInfo("ImpactCue BTR local-passenger lifecycle hooks ready: " + patched);
                else if (patched > 0)
                    Plugin.Log?.LogWarning("ImpactCue: BTR passenger lifecycle hooks are partial (" + patched + "/2); full-rate BtrState fallback remains enabled.");
                else
                    Plugin.Log?.LogWarning("ImpactCue: BTR passenger lifecycle methods were not found; full-rate BtrState fallback remains enabled.");
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue BTR passenger lifecycle hook setup failed: " + ex.Message);
            }

            return patched;
        }

        private static void BtrPassengerAttachedPostfix(BTRSide __instance, Player player, int placeId)
        {
            try
            {
                if (player != null && player.IsYourPlayer)
                    HudTelemetryRuntime.NotifyLocalBtrPassengerAttached(player, __instance, placeId);
            }
            catch
            {
            }
        }

        private static void BtrPassengerDetachedPostfix(Player player)
        {
            try
            {
                if (player != null && player.IsYourPlayer)
                    HudTelemetryRuntime.NotifyLocalBtrPassengerDetached(player);
            }
            catch
            {
            }
        }

        private static int PatchQuestTriggerAwake(Harmony harmony)
        {
            var patched = 0;
            try
            {
                var postfixMethod = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(QuestTriggerAwakePostfix), BindingFlags.Static | BindingFlags.NonPublic);
                if (postfixMethod == null)
                    return 0;

                var postfix = new HarmonyMethod(postfixMethod);
                var baseAwake = AccessTools.Method(typeof(TriggerWithId), "Awake");
                if (baseAwake != null)
                {
                    harmony.CreateProcessor(baseAwake).AddPostfix(postfix).Patch();
                    patched++;
                }

                var experienceAwake = AccessTools.Method(typeof(ExperienceTrigger), "Awake");
                if (experienceAwake != null && !ReferenceEquals(experienceAwake, baseAwake))
                {
                    harmony.CreateProcessor(experienceAwake).AddPostfix(postfix).Patch();
                    patched++;
                }

                if (patched > 0)
                    Plugin.Log?.LogInfo("ImpactCue quest TriggerWithId Awake hooks ready: " + patched);
                else
                    Plugin.Log?.LogWarning("ImpactCue: quest TriggerWithId Awake hooks were not found; startup convergence fallback remains enabled.");
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue quest TriggerWithId Awake hook setup failed: " + ex.Message);
            }

            return patched;
        }

        private static void QuestTriggerAwakePostfix(TriggerWithId __instance)
        {
            try
            {
                HudTelemetryRuntime.NotifyQuestTriggerRegistered(__instance);
            }
            catch
            {

            }
        }

        private static int PatchQuestTriggerSetId(Harmony harmony)
        {
            try
            {
                var target = AccessTools.Method(typeof(TriggerWithId), nameof(TriggerWithId.SetId),
                    new[] { typeof(string) });
                if (target == null)
                {
                    Plugin.Log?.LogWarning("ImpactCue: TriggerWithId.SetId was not found; dynamic MOD quest zones use the sliced scene-index fallback.");
                    return 0;
                }

                var postfixMethod = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(QuestTriggerSetIdPostfix), BindingFlags.Static | BindingFlags.NonPublic);
                if (postfixMethod == null)
                    return 0;

                harmony.CreateProcessor(target)
                    .AddPostfix(new HarmonyMethod(postfixMethod))
                    .Patch();

                Plugin.Log?.LogInfo("ImpactCue TriggerWithId.SetId hook ready (dynamic MOD quest zones).");
                return 1;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue dynamic quest-zone hook setup failed: " + ex.Message);
                return 0;
            }
        }

        private static void QuestTriggerSetIdPostfix(TriggerWithId __instance)
        {
            try
            {
                HudTelemetryRuntime.NotifyQuestTriggerRegistered(__instance);
            }
            catch
            {

            }
        }

        private static int PatchTransitTimerSet(Harmony harmony)
        {
            try
            {
                var panelType = AccessTools.TypeByName("EFT.UI.ExtractionTimersPanel");
                if (panelType == null)
                {
                    Plugin.Log?.LogWarning("ImpactCue: EFT.UI.ExtractionTimersPanel was not found; transit compass markers are disabled.");
                    return 0;
                }

                MethodInfo target = null;
                var methods = panelType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                for (var i = 0; i < methods.Length; i++)
                {
                    var candidate = methods[i];
                    if (!string.Equals(candidate.Name, "SetTransits", StringComparison.Ordinal))
                        continue;

                    var parameters = candidate.GetParameters();
                    if (parameters.Length != 2 || parameters[1].ParameterType != typeof(bool))
                        continue;

                    target = candidate;
                    break;
                }

                if (target == null)
                {
                    Plugin.Log?.LogWarning("ImpactCue: ExtractionTimersPanel.SetTransits was not found; transit compass markers are disabled.");
                    return 0;
                }

                var postfixMethod = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(TransitTimerSetPostfix), BindingFlags.Static | BindingFlags.NonPublic);
                if (postfixMethod == null)
                    return 0;

                harmony.CreateProcessor(target)
                    .AddPostfix(new HarmonyMethod(postfixMethod))
                    .Patch();

                Plugin.Log?.LogInfo("ImpactCue ExtractionTimersPanel.SetTransits hook ready (strict TransitPoint path).");
                return 1;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue transit timer hook setup failed: " + ex.Message);
                return 0;
            }
        }

        private static void TransitTimerSetPostfix(Il2CppSystem.Collections.Generic.IEnumerable<TransitPoint> __0, bool __1)
        {
            HudTelemetryRuntime.NotifyTransitTimerPoints(__0, __1);
        }

        private static int PatchAirdropLanding(Harmony harmony)
        {
            try
            {
                var postfixMethod = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(AirdropLandingPostfix), BindingFlags.Static | BindingFlags.NonPublic);
                if (postfixMethod == null)
                    return 0;

                var postfix = new HarmonyMethod(postfixMethod);

                var clientAirDropType = AccessTools.TypeByName("EFT.Airdrop.ClientAirDrop");
                var closeParachute = clientAirDropType != null
                    ? AccessTools.Method(clientAirDropType, "CloseParachute")
                    : null;
                if (closeParachute != null)
                {
                    harmony.CreateProcessor(closeParachute).AddPostfix(postfix).Patch();
                    Plugin.Log?.LogInfo("ImpactCue ClientAirDrop.CloseParachute hook ready (SPT 4.1.x path).");
                    return 1;
                }

                var legacyLogicType = AccessTools.TypeByName("AirdropLogicClass");
                var legacyLogicTarget = legacyLogicType != null
                    ? AccessTools.Method(legacyLogicType, "method_3")
                    : null;
                if (legacyLogicTarget != null)
                {
                    harmony.CreateProcessor(legacyLogicTarget).AddPostfix(postfix).Patch();
                    Plugin.Log?.LogInfo("ImpactCue AirdropLogicClass.method_3 hook ready (legacy fallback).");
                    return 1;
                }

                var oldAirdropType = AccessTools.TypeByName("SPT.Custom.Airdrops.AirdropBox");
                var oldTarget = oldAirdropType != null
                    ? AccessTools.Method(oldAirdropType, "OnBoxLand")
                    : null;
                if (oldTarget != null)
                {
                    harmony.CreateProcessor(oldTarget).AddPostfix(postfix).Patch();
                    Plugin.Log?.LogInfo("ImpactCue AirdropBox.OnBoxLand hook ready (old fallback).");
                    return 1;
                }

                Plugin.Log?.LogWarning(
                    "ImpactCue: no supported airdrop landing hook was found; airdrop compass markers are disabled " +
                    "instead of using an expensive scene-wide fallback scan.");
                return 0;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning(
                    "ImpactCue airdrop landing hook setup failed: " + ex.Message +
                    ". Scene-wide airdrop scanning remains disabled for performance.");
                return 0;
            }
        }

        private static void AirdropLandingPostfix(object __instance)
        {
            if (__instance == null)
                return;

            object source = __instance;
            try
            {
                var type = __instance.GetType();
                var names = new[]
                {
                    "_syncObject", "AirdropSynchronizableObject_0",
                    "SyncObject", "AirdropSynchronizableObject"
                };

                for (var i = 0; i < names.Length; i++)
                {
                    var field = AccessTools.Field(type, names[i]);
                    if (field != null)
                    {
                        var value = field.GetValue(__instance);
                        if (value != null)
                        {
                            source = value;
                            break;
                        }
                    }

                    var property = AccessTools.Property(type, names[i]);
                    if (property != null && property.GetIndexParameters().Length == 0)
                    {
                        var value = property.GetValue(__instance, null);
                        if (value != null)
                        {
                            source = value;
                            break;
                        }
                    }
                }
            }
            catch
            {

            }

            HudTelemetryRuntime.NotifyAirdropLanded(source);
        }

        private static int PatchGameWorldStarted(Harmony harmony)
        {
            try
            {
                var postfixMethod = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(GameWorldStartedPostfix), BindingFlags.Static | BindingFlags.NonPublic);
                if (postfixMethod == null)
                    return 0;

                var postfix = new HarmonyMethod(postfixMethod);
                var methods = typeof(GameWorld).GetMethods(BindingFlags.Instance | BindingFlags.Public |
                                                           BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                var patched = 0;
                for (var i = 0; i < methods.Length; i++)
                {
                    var method = methods[i];
                    if (method == null || method.IsAbstract || method.ContainsGenericParameters ||
                        !string.Equals(method.Name, "OnGameStarted", StringComparison.Ordinal))
                        continue;

                    try
                    {
                        harmony.CreateProcessor(method).AddPostfix(postfix).Patch();
                        patched++;
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log?.LogWarning("ImpactCue: could not patch GameWorld.OnGameStarted: " + ex.Message);
                    }
                }

                if (patched > 0)
                    Plugin.Log?.LogInfo("ImpactCue GameWorld.OnGameStarted hook ready: " + patched);
                else
                    Plugin.Log?.LogWarning("ImpactCue: GameWorld.OnGameStarted not patchable; tactical HUD uses battle-UI compatibility gate.");

                return patched;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue game-start hook setup failed: " + ex.Message);
                return 0;
            }
        }

        private static void GameWorldStartedPostfix(GameWorld __instance)
        {
            HudTelemetryRuntime.NotifyGameWorldStarted(__instance);
        }

        private static int PatchBattleUiShow(Harmony harmony)
        {
            try
            {
                var battleUiType = AccessTools.TypeByName("EFT.UI.EftBattleUIScreen");
                if (battleUiType == null)
                {
                    Plugin.Log?.LogWarning("ImpactCue: EftBattleUIScreen type not found; tactical HUD requires another reliable raid-start hook or remains hidden for safety.");
                    return 0;
                }

                var postfixMethod = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(BattleUiShowPostfix), BindingFlags.Static | BindingFlags.NonPublic);
                if (postfixMethod == null)
                    return 0;

                var postfix = new HarmonyMethod(postfixMethod);
                var methods = battleUiType.GetMethods(BindingFlags.Instance | BindingFlags.Public |
                                                      BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                var patched = 0;
                for (var i = 0; i < methods.Length; i++)
                {
                    var method = methods[i];
                    if (method == null || method.IsAbstract || method.ContainsGenericParameters ||
                        !string.Equals(method.Name, "Show", StringComparison.Ordinal))
                        continue;

                    try
                    {
                        harmony.CreateProcessor(method).AddPostfix(postfix).Patch();
                        patched++;
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log?.LogWarning("ImpactCue: could not patch EftBattleUIScreen.Show: " + ex.Message);
                    }
                }

                if (patched > 0)
                    Plugin.Log?.LogInfo("ImpactCue battle UI show hook ready: " + patched);
                else
                    Plugin.Log?.LogWarning("ImpactCue: EftBattleUIScreen.Show not patchable; tactical HUD requires another reliable raid-start hook or remains hidden for safety.");

                PatchVanillaHudMethods(harmony, battleUiType);
                return patched;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue battle UI hook setup failed: " + ex.Message);
                return 0;
            }
        }

        private static void BattleUiShowPostfix(object __instance)
        {
            HudTelemetryRuntime.NotifyBattleUiShown(__instance);
        }

        private static void PatchVanillaHudMethods(Harmony harmony, Type battleUiType)
        {
            try
            {
                var visibilityPostfixMethod = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(BattleUiVisibilityPostfix), BindingFlags.Static | BindingFlags.NonPublic);
                var fireModePrefixMethod = typeof(RaidRuntimePatcher).GetMethod(
                    nameof(BattleUiFireModePrefix), BindingFlags.Static | BindingFlags.NonPublic);

                var visibilityMethod = AccessTools.Method(battleUiType, "UpdatePanelsVisibility");
                if (visibilityMethod != null && visibilityPostfixMethod != null)
                    harmony.CreateProcessor(visibilityMethod).AddPostfix(new HarmonyMethod(visibilityPostfixMethod)).Patch();

                var fireModeMethod = AccessTools.Method(battleUiType, "ShowFireMode");
                if (fireModeMethod != null && fireModePrefixMethod != null)
                    harmony.CreateProcessor(fireModeMethod).AddPrefix(new HarmonyMethod(fireModePrefixMethod)).Patch();
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue vanilla HUD hook setup failed: " + ex.Message);
            }
        }

        private static void BattleUiVisibilityPostfix(object __instance)
        {
            VanillaHudController.Bind(__instance);
            VanillaHudController.ApplySuppression();
        }

        private static bool BattleUiFireModePrefix()
        {
            if (Plugin.ImpactCueEnabled != null && !Plugin.ImpactCueEnabled.Value)
                return true;
            return Plugin.HideVanillaFireModeText == null || !Plugin.HideVanillaFireModeText.Value;
        }

        private static List<MethodInfo> FindExfilInitializationTargets()
        {
            var assembly = typeof(Player).Assembly;
            var exact = new List<MethodInfo>();
            var assemblyTypes = SafeGetTypes(assembly);

            HudTelemetryRuntime.PrewarmRuntimeQuestConditionTypes(assemblyTypes, assembly);

            foreach (var type in assemblyTypes)
            {
                if (type == null)
                    continue;

                MethodInfo[] methods;
                try { methods = type.GetMethods(DeclaredInstance); }
                catch { continue; }

                for (var i = 0; i < methods.Length; i++)
                {
                    var method = methods[i];
                    if (method == null || method.IsAbstract || method.ContainsGenericParameters)
                        continue;

                    if (string.Equals(method.Name, "InitAllExfiltrationPoints", StringComparison.Ordinal))
                        exact.Add(method);
                }
            }

            return exact;
        }

        private static IEnumerable<Type> SafeGetTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                var types = ex.Types;
                if (types == null || types.Length == 0)
                    return Array.Empty<Type>();

                var validCount = 0;
                for (var i = 0; i < types.Length; i++)
                {
                    if (types[i] != null)
                        validCount++;
                }

                if (validCount == types.Length)
                    return types;

                var valid = new Type[validCount];
                var index = 0;
                for (var i = 0; i < types.Length; i++)
                {
                    if (types[i] != null)
                        valid[index++] = types[i];
                }

                return valid;
            }
        }

        private static void ExfilInitializationPostfix(object __instance, MethodBase __originalMethod)
        {
            RaidRuntimeData.CaptureAfterExfilInitialization(__instance, __originalMethod);
        }

    }
}
