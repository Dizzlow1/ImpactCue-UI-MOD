using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using HarmonyLib;

namespace Dizzlow.ImpactCue
{
    internal static class CombatPatcher
    {
        [ThreadStatic]
        private static int _damageHookDepth;

        private const BindingFlags DeclaredInstance = BindingFlags.Instance | BindingFlags.Public |
                                                      BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        internal static void Apply(Harmony harmony)
        {
            var damagePrefix = new HarmonyMethod(typeof(CombatPatcher).GetMethod(
                nameof(DamagePrefix), BindingFlags.Static | BindingFlags.NonPublic));
            var damagePostfix = new HarmonyMethod(typeof(CombatPatcher).GetMethod(
                nameof(DamagePostfix), BindingFlags.Static | BindingFlags.NonPublic));
            var damageFinalizer = new HarmonyMethod(typeof(CombatPatcher).GetMethod(
                nameof(DamageFinalizer), BindingFlags.Static | BindingFlags.NonPublic));
            var killPostfix = new HarmonyMethod(typeof(CombatPatcher).GetMethod(
                nameof(KillPostfix), BindingFlags.Static | BindingFlags.NonPublic));
            var armorTraversalPostfix = new HarmonyMethod(typeof(CombatPatcher).GetMethod(
                nameof(ArmorTraversalPostfix), BindingFlags.Static | BindingFlags.NonPublic));
            var shotPrefix = new HarmonyMethod(typeof(CombatPatcher).GetMethod(
                nameof(ShotPrefix), BindingFlags.Static | BindingFlags.NonPublic));
            var shotFinalizer = new HarmonyMethod(typeof(CombatPatcher).GetMethod(
                nameof(ShotFinalizer), BindingFlags.Static | BindingFlags.NonPublic));

            var damagePatched = 0;
            var killPatched = 0;
            var shotContextPatched = 0;
            var armorTraversalPatched = 0;

            foreach (var type in SafeGetTypes(typeof(Player).Assembly))
            {
                if (type == null || !typeof(Player).IsAssignableFrom(type))
                    continue;

                foreach (var method in type.GetMethods(DeclaredInstance))
                {
                    try
                    {
                        if (method.Name == "ApplyDamageInfo" && IsCompatibleDamageMethod(method))
                        {
                            harmony.CreateProcessor(method)
                                .AddPrefix(damagePrefix)
                                .AddPostfix(damagePostfix)
                                .AddFinalizer(damageFinalizer)
                                .Patch();
                            damagePatched++;
                        }
                        else if (IsCompatibleShotMethod(method))
                        {
                            harmony.CreateProcessor(method)
                                .AddPrefix(shotPrefix)
                                .AddFinalizer(shotFinalizer)
                                .Patch();
                            shotContextPatched++;
                        }
                        else if (method.Name == "OnBeenKilledByAggressor" && IsCompatibleKillMethod(method))
                        {
                            harmony.CreateProcessor(method).AddPostfix(killPostfix).Patch();
                            killPatched++;
                        }
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log?.LogWarning($"ImpactCue: could not patch {type.FullName}.{method.Name}: {ex.Message}");
                    }
                }
            }

            foreach (var method in typeof(Player).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (!IsCompatibleArmorTraversalMethod(method))
                    continue;

                try
                {
                    harmony.CreateProcessor(method).AddPostfix(armorTraversalPostfix).Patch();
                    armorTraversalPatched++;
                }
                catch (Exception ex)
                {
                    Plugin.Log?.LogWarning($"ImpactCue: could not patch Player.{method.Name} armor traversal: {ex.Message}");
                }
            }

            Plugin.Log?.LogInfo($"ImpactCue combat hooks ready: damage={damagePatched}, kills={killPatched}, shotContext={shotContextPatched}, armorTraversal={armorTraversalPatched}");
        }

        private static bool IsCompatibleArmorTraversalMethod(MethodInfo method)
        {
            if (method == null || method.Name != "ProceedDamageThroughArmor")
                return false;

            var parameters = method.GetParameters();
            if (parameters.Length < 3)
                return false;

            var first = parameters[0].ParameterType;
            var damageType = first.IsByRef ? first.GetElementType() : first;
            return damageType == typeof(DamageInfo) &&
                   parameters[1].ParameterType == typeof(EBodyPartColliderType) &&
                   parameters[2].ParameterType == typeof(EArmorPlateCollider) &&
                   typeof(List<ArmorComponent>).IsAssignableFrom(method.ReturnType);
        }

        private static void ArmorTraversalPostfix(object __instance, ref DamageInfo __0,
            EBodyPartColliderType __1, EArmorPlateCollider __2, List<ArmorComponent> __result)
        {
            try
            {
                if (Plugin.ImpactCueEnabled == null || !Plugin.ImpactCueEnabled.Value)
                    return;
                if (!(__instance is Player victim) || __0.Player == null)
                    return;

                if (!CombatIntrospection.IsLocalActor(__0.Player))
                    return;

                var armorContact = __result != null && __result.Count > 0;
                ArmorContactTracker.RecordTraversal(victim, __0, __1, __2, armorContact);

                if (armorContact && (__0.DamageType & EDamageType.Bullet) != 0)
                    ArmorHitIconRenderer.Trigger(CombatRuntime.IsResolvedArmorPenetration(__0));
            }
            catch (Exception ex)
            {
                Plugin.Debug("Armor traversal tracking failed: " +
                             ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static bool IsCompatibleShotMethod(MethodInfo method)
        {
            if (method == null ||
                (method.Name != "ApplyShot" && method.Name != "ApplyClientShot" && method.Name != "HandleSniperShot"))
                return false;

            var parameters = method.GetParameters();
            return parameters.Length >= 4 &&
                   parameters[0].ParameterType == typeof(DamageInfo) &&
                   parameters[1].ParameterType == typeof(EBodyPart) &&
                   parameters[2].ParameterType == typeof(EBodyPartColliderType) &&
                   parameters[3].ParameterType == typeof(EArmorPlateCollider);
        }

        private static void ShotPrefix(object __instance, DamageInfo __0, EBodyPart __1,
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
                Plugin.Debug("Shot correlation begin failed: " +
                             ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static Exception ShotFinalizer(Exception __exception, int __state)
        {
            if (__state > 0)
            {
                ArmorContactTracker.DiscardContext(__state);
                ShotCorrelationContext.End(__state);
            }

            return __exception;
        }

        private static bool IsCompatibleDamageMethod(MethodInfo method)
        {
            if (method == null)
                return false;

            var parameters = method.GetParameters();
            return parameters.Length >= 2 &&
                   typeof(DamageInfo).IsAssignableFrom(parameters[0].ParameterType) &&
                   parameters[1].ParameterType == typeof(EBodyPart);
        }

        private static bool IsCompatibleKillMethod(MethodInfo method)
        {
            if (method == null)
                return false;

            var parameters = method.GetParameters();
            return parameters.Length >= 3 &&
                   typeof(IPlayer).IsAssignableFrom(parameters[0].ParameterType) &&
                   typeof(DamageInfo).IsAssignableFrom(parameters[1].ParameterType) &&
                   parameters[2].ParameterType == typeof(EBodyPart);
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
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue: failed to inspect EFT player types: " + ex.Message);
                return Array.Empty<Type>();
            }
        }

        private static void DamagePrefix(out bool __state)
        {

            _damageHookDepth++;
            __state = _damageHookDepth == 1;
        }

        private static void DamagePostfix(object __instance, DamageInfo __0, EBodyPart __1, bool __state)
        {
            if (!__state || !Plugin.ImpactCueEnabled.Value)
                return;

            if (!(__instance is Player victim))
                return;

            var info = __0;
            if (info.Player == null)
                return;

            var localAggressor = CombatIntrospection.IsLocalActor(info.Player);
            var wantsLocalHitFeedback = localAggressor &&
                ((Plugin.EnableHitMarker != null && Plugin.EnableHitMarker.Value) ||
                 (Plugin.ShowDamageNumber != null && Plugin.ShowDamageNumber.Value) ||
                 (Plugin.HitSoundEnabled != null && Plugin.HitSoundEnabled.Value));
            var trackKillFeedHit = Plugin.EnableKillFeed != null && Plugin.EnableKillFeed.Value &&
                                   (localAggressor || (Plugin.OwnKillsOnly != null && !Plugin.OwnKillsOnly.Value));

            if (!wantsLocalHitFeedback && !trackKillFeedHit)
                return;

            var lethal = false;
            try
            {
                var controller = victim.HealthController;
                lethal = controller != null && !controller.IsAlive;
            }
            catch
            {
                lethal = false;
            }

            if (trackKillFeedHit)
                CombatRuntime.RecordBulletHit(victim, info, __1, true, lethal, localAggressor);

            if (!wantsLocalHitFeedback || victim.IsYourPlayer)
                return;

            CombatRuntime.ReportHit(victim, info, __1, true, lethal);
        }

        private static Exception DamageFinalizer(Exception __exception)
        {

            if (_damageHookDepth > 0)
                _damageHookDepth--;
            return __exception;
        }

        private static void KillPostfix(object __instance, IPlayer __0, DamageInfo __1, EBodyPart __2)
        {
            if (!Plugin.ImpactCueEnabled.Value)
                return;

            if (!(__instance is Player victim))
                return;

            object aggressor = __0 != null ? (object)__0 : (object)__1.Player;
            var killWeapon = __1.Weapon;
            var part = __2;

            var localKill = CombatIntrospection.IsLocalActor(aggressor);
            CombatRuntime.ReportKill(victim, aggressor, part, true, localKill, killWeapon);
        }
    }
}
