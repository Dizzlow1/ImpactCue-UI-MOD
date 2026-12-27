using System;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using SPTushonka.Reflection.Patching;

namespace Dizzlow.ImpactCue
{
    internal static class CombatPatcher
    {
        [ThreadStatic] private static int _damageHookDepth;

        internal static void Apply()
        {
            ImpactPatch.Install<ImpactCueShotCountPatch>(typeof(Player), "OnMakingShot");
            foreach (var type in new[] { typeof(Player), typeof(ClientPlayer) })
            {
                ImpactPatch.Install<ImpactCueDamagePatch>(type, nameof(Player.ApplyDamageInfo));
                ImpactPatch.Install<ImpactCueShotPatch>(type, nameof(Player.ApplyShot));
            }
            ImpactPatch.Install<ImpactCueKillPatch>(typeof(Player), nameof(Player.OnBeenKilledByAggressor));
            ImpactPatch.Install<ImpactCueKillPatch>(typeof(LocalPlayer), nameof(Player.OnBeenKilledByAggressor));
            ImpactPatch.Install<ImpactCueArmorBreakPatch>(typeof(ArmorComponent), nameof(ArmorComponent.ApplyDamage));
            ImpactPatch.Install<ImpactCueArmorPatch>(typeof(Player), nameof(Player.ProceedDamageThroughArmor));
        }

        private sealed class ImpactCueShotCountPatch : ImpactPatch
        {
            [PatchPostfix]
            private static void Postfix(Player __instance)
            {
                if (__instance != null && __instance.IsYourPlayer) RaidReadout.Fired();
            }
        }

        private sealed class ImpactCueDamagePatch : ImpactPatch
        {
            [PatchPrefix]
            private static void DamagePrefix(out bool __state)
            {
                _damageHookDepth++;
                __state = _damageHookDepth == 1;
            }

            [PatchPostfix]
            private static void DamagePostfix(object __instance, DamageInfo __0, EBodyPart __1, bool __state)
            {
                if (__0 == null) return;
                try { Handle(__instance, __0, __1, __state); }
                catch (Exception ex) { Plugin.Debug("DamagePostfix: " + ex.Message); }
            }

            private static void Handle(object __instance, DamageInfo __0, EBodyPart __1, bool __state)
            {
                if (!__state || !Plugin.ImpactCueEnabled.Value)
                    return;

                if (!(__instance is Player victim))
                    return;

                var info = __0;
                if (victim.IsYourPlayer && Plugin.IncomingDirection.Value && (info.DamageType & EDamageType.Bullet) != 0)
                    RaidReadout.Incoming(info.Direction);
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

            [PatchFinalizer]
            private static Exception DamageFinalizer(Exception __exception)
            {
                if (_damageHookDepth > 0)
                    _damageHookDepth--;
                return __exception;
            }
        }

        private sealed class ImpactCueShotPatch : ImpactPatch
        {
            [PatchPrefix]
            private static void ShotPrefix(object __instance, DamageInfo __0, EBodyPart __1,
                EBodyPartColliderType __2, EArmorPlateCollider __3, out int __state)
            {
                __state = 0;
                try
                {
                    if (Plugin.ImpactCueEnabled == null || !Plugin.ImpactCueEnabled.Value)
                        return;
                    if (!(__instance is Player victim) || __0 == null || __0.Player == null)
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

            [PatchFinalizer]
            private static Exception ShotFinalizer(Exception __exception, int __state)
            {
                if (__state > 0)
                {
                    ArmorContactTracker.DiscardContext(__state);
                    ShotCorrelationContext.End(__state);
                }

                return __exception;
            }
        }

        private sealed class ImpactCueKillPatch : ImpactPatch
        {
            [PatchPostfix]
            private static void KillPostfix(object __instance, IPlayer __0, DamageInfo __1, EBodyPart __2)
            {
                if (__1 == null) return;
                try { Handle(__instance, __0, __1, __2); }
                catch (Exception ex) { Plugin.Debug("KillPostfix: " + ex.Message); }
            }

            private static void Handle(object __instance, IPlayer __0, DamageInfo __1, EBodyPart __2)
            {
                if (!Plugin.ImpactCueEnabled.Value)
                    return;

                if (!(__instance is Player victim))
                    return;

                object aggressor = __0 != null ? (object)__0 : (object)__1.Player;
                var killWeapon = __1.Weapon;
                var part = __2;

                var localKill = CombatIntrospection.IsLocalActor(aggressor);
                CombatRuntime.ReportKill(victim, aggressor, part, true, localKill, killWeapon, __1);
            }
        }

        private sealed class ImpactCueArmorBreakPatch : ImpactPatch
        {
            [PatchPrefix]
            private static void Prefix(ArmorComponent __instance, ref DamageInfo __0, out float __state)
            {
                __state = 0f;
                if (!Plugin.ImpactCueEnabled.Value || (!Plugin.BreakSound.Value && !Plugin.CustomShield.Value)) return;
                try
                {
                    if (__0 == null || (__0.DamageType & EDamageType.Bullet) == 0 || __0.Player == null ||
                        !CombatIntrospection.IsLocalActor(__0.Player)) return;
                    __state = __instance.Repairable?.Durability ?? 0f;
                }
                catch (Exception ex) { Plugin.Debug("Read armor: " + ex.Message); }
            }

            [PatchPostfix]
            private static void Postfix(ArmorComponent __instance, ref DamageInfo __0, float __state)
            {
                if (!(__state > 0f)) return;
                try
                {
                    if (__0 == null || !(__instance.Repairable?.Durability <= 0f)) return;
                    if (Plugin.CustomShield.Value)
                        ArmorHitIconRenderer.Trigger(CombatRuntime.IsResolvedArmorPenetration(__0), true);
                    if (Plugin.BreakSound.Value && Plugin.HitSoundEnabled.Value)
                        HitSoundManager.QueueBreak(Plugin.HitSoundMuteScoped.Value && CombatIntrospection.IsAiming(__0.Player));
                }
                catch (Exception ex) { Plugin.Debug("Armor break: " + ex.Message); }
            }
        }

        private sealed class ImpactCueArmorPatch : ImpactPatch
        {
            [PatchPostfix]
            private static void ArmorTraversalPostfix(object __instance, ref DamageInfo __0,
                EBodyPartColliderType __1, EArmorPlateCollider __2, Il2CppSystem.Collections.Generic.List<ArmorComponent> __result)
            {
                try
                {
                    if (Plugin.ImpactCueEnabled == null || !Plugin.ImpactCueEnabled.Value)
                        return;
                    if (!(__instance is Player victim) || __0 == null || __0.Player == null)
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
        }
    }
}
