using System;
using System.Collections.Generic;
using EFT;
using EFT.Ballistics;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal enum ImpactKind
    {
        Body,
        Armor,
        Head,
        Kill
    }

    internal sealed class HitPulse
    {
        public float Started;
        public ImpactKind Kind;
        public bool WasAiming;
        public bool IsHeadshot;
        public Vector3 Point;
    }

    internal sealed class KillEffectPulse
    {
        public float Started;
        public bool Headshot;
        public bool Boss;
        public bool WasAiming;
    }

    internal sealed class FloatingDamageEntry
    {
        public float Started;
        public int VictimId;
        public float Damage;
        public ImpactKind Kind;
        public float HorizontalOffset;
        public float HorizontalDrift;
        public int Sequence;
        public bool CachedShowDecimal;
        public string CachedDisplayText;
        public int CachedMeasureFontSize = -1;
        public float CachedTextWidth;
        public float CachedTextHeight;
    }

    internal sealed class KillFeedEntry
    {
        public float Started;
        public string Killer;
        public string Victim;
        public int VictimLevel;
        public string WeaponShortName;
        public string WeaponTemplateId;
        public float DistanceMeters;
        public bool Headshot;
        public bool LocalKill;
        public ImpactFaction KillerFaction;
        public ImpactFaction VictimFaction;
        public ImpactBoss KillerBoss;
        public ImpactBoss VictimBoss;
        public string KillerAssetHint;
        public string VictimAssetHint;
        public string KillerRole;
        public string VictimRole;
        public int KillerRoleValue;
        public int VictimRoleValue;
        public bool KillerIsPlayer;
        public bool VictimIsPlayer;
        public bool KillerIsFollower;
        public bool VictimIsFollower;
        public int CachedDistanceMeters = int.MinValue;
        public string CachedDistanceText = string.Empty;
        public string CachedVictimColorRoleSource;
        public string CachedVictimColorRoleNormalized = string.Empty;
        public Texture2D CachedWeaponIcon;
        public bool CachedWeaponIconResolved;
    }

    internal sealed class LastHitRecord
    {
        public float Time;
        public float Damage;
        public EBodyPart BodyPart;
        public bool HasBodyPart;
        public bool Lethal;
        public EDamageType DamageType;
        public object Aggressor;
        public bool LocalAggressor;
        public string WeaponShortName;
        public string WeaponTemplateId;
        public float DistanceMeters;
    }

    internal static class CombatRuntime
    {
        private static readonly List<KillFeedEntry> Feed = new List<KillFeedEntry>();
        private static readonly List<FloatingDamageEntry> FloatingDamage = new List<FloatingDamageEntry>();
        private static readonly Dictionary<int, LastHitRecord> LastHits = new Dictionary<int, LastHitRecord>();
        private static readonly Dictionary<int, float> RecentKills = new Dictionary<int, float>();
        private static readonly List<KillFeedEntry> VisibleFeed = new List<KillFeedEntry>(10);
        private static readonly Stack<FloatingDamageEntry> FloatingDamagePool = new Stack<FloatingDamageEntry>(32);
        private static readonly HitPulse ReusableHitPulse = new HitPulse();
        private static readonly KillEffectPulse ReusableKillEffectPulse = new KillEffectPulse();
        private const int MaxFloatingDamagePoolSize = 64;
        private static readonly float[] DamageSpreadPatternValues = { -10f, 8f, -3f, 14f, -15f, 4f };
        private static readonly float[] DamageDriftPatternValues = { -4f, 3f, 2f, -3f, 5f, -2f };

        private static int _damageSequence;
        private static float _lastCachePruneAt = -100f;
        private static int _lastFeedExpiryFrame = -1;
        private static int _lastFloatingDamageExpiryFrame = -1;
        private static readonly List<int> CachePruneKeys = new List<int>();

        internal static HitPulse CurrentHit { get; private set; }
        internal static KillEffectPulse CurrentKillEffect { get; private set; }

        internal static void ClearTransientFeedback()
        {
            CurrentHit = null;
            CurrentKillEffect = null;
            ArmorHitIconRenderer.Reset();
        }

        internal static void Reset()
        {
            RaidReadout.Reset();
            Feed.Clear();
            ReleaseAllFloatingDamageEntries();
            FloatingDamage.Clear();
            LastHits.Clear();
            RecentKills.Clear();
            VisibleFeed.Clear();
            CurrentHit = null;
            CurrentKillEffect = null;
            KillSoundManager.Reset();
            HitSoundManager.Reset();
            ArmorContactTracker.Reset();
            ArmorHitIconRenderer.Reset();
            _damageSequence = 0;
            _lastCachePruneAt = -100f;
            _lastFeedExpiryFrame = -1;
            _lastFloatingDamageExpiryFrame = -1;
            CachePruneKeys.Clear();
        }

        internal static void RecordBulletHit(Player victim, DamageInfo info, EBodyPart bodyPart, bool hasBodyPart, bool lethal, bool localAggressor)
        {
            if (victim == null || info.Player == null)
                return;

            var now = Plugin.HudTime;
            PruneCombatCaches(now);
            var victimId = victim.GetInstanceID();

            CombatIntrospection.ResolveWeaponIdentity(info.Weapon, info.Player, out var weaponShortName, out var weaponTemplateId);

            if (!LastHits.TryGetValue(victimId, out var hitRecord) || hitRecord == null)
            {
                hitRecord = new LastHitRecord();
                LastHits[victimId] = hitRecord;
            }

            hitRecord.Time = now;
            hitRecord.Damage = info.Damage;
            hitRecord.BodyPart = bodyPart;
            hitRecord.HasBodyPart = hasBodyPart;
            hitRecord.Lethal = lethal;
            hitRecord.DamageType = info.DamageType;
            hitRecord.Aggressor = info.Player;
            hitRecord.LocalAggressor = localAggressor;
            hitRecord.WeaponShortName = weaponShortName;
            hitRecord.WeaponTemplateId = weaponTemplateId;
            hitRecord.DistanceMeters = CombatIntrospection.GetDistanceMeters(info.Player, victim);
        }

        internal static bool IsResolvedArmorPenetration(DamageInfo info)
        {
            return info.Penetrated && info.BlockedBy?.HasValue != true && info.DeflectedBy?.HasValue != true;
        }

        internal static void ReportHit(Player victim, DamageInfo info, EBodyPart bodyPart, bool hasBodyPart, bool lethal,
            bool? explicitArmorContact = null)
        {
            if (victim == null)
                return;

            var now = Plugin.HudTime;
            PruneCombatCaches(now);
            var victimId = victim.GetInstanceID();

            var wantsMarker = Plugin.EnableHitMarker != null && Plugin.EnableHitMarker.Value;
            var wantsDamage = Plugin.ShowDamageNumber != null && Plugin.ShowDamageNumber.Value;
            var bulletHit = (info.DamageType & EDamageType.Bullet) != 0;
            var wantsHitSound = Plugin.HitSoundEnabled != null && Plugin.HitSoundEnabled.Value && !lethal && bulletHit;
            var wantsArmorIcon = Plugin.ArmorHitIconEnabled != null && Plugin.ArmorHitIconEnabled.Value && bulletHit;
            if (!wantsMarker && !wantsDamage && !wantsHitSound && !wantsArmorIcon)
                return;

            bool armorHit;
            string armorEvidence;
            if (explicitArmorContact.HasValue)
            {
                armorHit = explicitArmorContact.Value;
                armorEvidence = armorHit ? "FikaMaterialArmor" : "FikaMaterialBody";
                ArmorContactTracker.TryConsume(victim, info, bodyPart, out _);
            }
            else if (ArmorContactTracker.TryConsume(victim, info, bodyPart, out var trackedArmorContact))
            {
                armorHit = trackedArmorContact;
                armorEvidence = armorHit ? "ArmorTraversal" : "ArmorTraversalNone";
            }
            else if ((info.BlockedBy?.HasValue == true))
            {
                armorHit = true;
                armorEvidence = "BlockedBy";
            }
            else if ((info.DeflectedBy?.HasValue == true))
            {
                armorHit = true;
                armorEvidence = "DeflectedBy";
            }
            else if (info.DidArmorDamage > 0.001f)
            {
                armorHit = true;
                armorEvidence = "DidArmorDamage";
            }
            else
            {
                armorHit = false;
                armorEvidence = "NoArmorEvidence";
            }

            var armorSoundHit = armorHit;
            var armorPenetrated = armorHit && IsResolvedArmorPenetration(info);
            var fleshSoundHit = info.DidBodyDamage > 0.001f || (!armorHit && info.Damage > 0.001f);
            var headshot = hasBodyPart && bodyPart == EBodyPart.Head;

            if (Plugin.IsDebugLoggingEnabled && (info.DamageType & EDamageType.Bullet) != 0)
            {
                Plugin.Debug("Hit classifier: part=" + bodyPart +
                             " armor=" + armorHit +
                             " evidence=" + armorEvidence +
                             " blocked=" + (info.BlockedBy?.HasValue == true) +
                             " deflected=" + (info.DeflectedBy?.HasValue == true) +
                             " didArmor=" + info.DidArmorDamage.ToString("0.###") +
                             " armorParam=" + info.ArmorDamage.ToString("0.###") +
                             " didBody=" + info.DidBodyDamage.ToString("0.###") +
                             " penetrated=" + armorPenetrated +
                             " damage=" + info.Damage.ToString("0.###"));
            }

            var markerKind = lethal ? ImpactKind.Kill : headshot ? ImpactKind.Head : armorHit ? ImpactKind.Armor : ImpactKind.Body;
            var damageKind = headshot ? ImpactKind.Head : lethal ? ImpactKind.Kill : armorHit ? ImpactKind.Armor : ImpactKind.Body;

            var needsAimState = wantsMarker ||
                                (wantsHitSound && Plugin.HitSoundMuteScoped != null && Plugin.HitSoundMuteScoped.Value);
            var wasAiming = needsAimState && CombatIntrospection.IsAiming(info.Player);

            if (wantsMarker)
            {
                ReusableHitPulse.Started = now;
                ReusableHitPulse.Kind = markerKind;
                ReusableHitPulse.IsHeadshot = headshot;
                ReusableHitPulse.Point = info.HitPoint;
                ReusableHitPulse.WasAiming = wasAiming;
                CurrentHit = ReusableHitPulse;
            }

            if (wantsHitSound)
                HitSoundManager.QueueHit(headshot, armorSoundHit, fleshSoundHit, false, wasAiming);

            if (wantsArmorIcon && armorHit)
                ArmorHitIconRenderer.Trigger(armorPenetrated);

            if (!wantsDamage)
                return;

            var damage = Math.Max(0f, info.Damage);
            var combined = false;
            if (Plugin.CombineRapidHits.Value && FloatingDamage.Count > 0)
            {
                var previous = FloatingDamage[FloatingDamage.Count - 1];
                var mergeWindow = Math.Max(0.01f, Plugin.DamageMergeWindow.Value);
                if (previous.VictimId == victimId && now - previous.Started <= mergeWindow)
                {
                    previous.Damage += damage;
                    previous.Started = now;
                    previous.Kind = StrongerImpact(previous.Kind, damageKind);
                    previous.CachedDisplayText = null;
                    previous.CachedMeasureFontSize = -1;
                    combined = true;
                }
            }

            if (!combined)
            {
                var sequence = _damageSequence++;
                var pattern = sequence % DamageSpreadPatternValues.Length;
                var entry = AcquireFloatingDamageEntry();
                entry.Started = now;
                entry.VictimId = victimId;
                entry.Damage = damage;
                entry.Kind = damageKind;
                entry.HorizontalOffset = DamageSpreadPatternValues[pattern];
                entry.HorizontalDrift = DamageDriftPatternValues[pattern];
                entry.Sequence = sequence;
                FloatingDamage.Add(entry);
            }

            var damageLimit = Plugin.MaxActiveDamageNumbers != null
                ? Math.Max(4, Plugin.MaxActiveDamageNumbers.Value)
                : 24;
            while (FloatingDamage.Count > damageLimit)
            {
                var expired = FloatingDamage[0];
                FloatingDamage.RemoveAt(0);
                ReleaseFloatingDamageEntry(expired);
            }
        }

        private static ImpactKind StrongerImpact(ImpactKind current, ImpactKind incoming)
        {
            if (current == ImpactKind.Kill || incoming == ImpactKind.Kill)
                return ImpactKind.Kill;
            if (current == ImpactKind.Head || incoming == ImpactKind.Head)
                return ImpactKind.Head;
            if (current == ImpactKind.Armor || incoming == ImpactKind.Armor)
                return ImpactKind.Armor;
            return ImpactKind.Body;
        }

        internal static bool TryGetFinalLethalBullet(Player victim, out object aggressor, out bool localKill)
        {
            aggressor = null;
            localKill = false;

            if (victim == null)
                return false;

            if (!LastHits.TryGetValue(victim.GetInstanceID(), out var hit) || hit == null)
                return false;

            return TryResolveFinalLethalBullet(hit, Plugin.HudTime, out aggressor, out localKill);
        }

        private static bool TryResolveFinalLethalBullet(LastHitRecord hit, float now, out object aggressor, out bool localKill)
        {
            aggressor = null;
            localKill = false;

            if (hit == null || !hit.Lethal || hit.Aggressor == null || (hit.DamageType & EDamageType.Bullet) == 0)
                return false;

            if (now - hit.Time > 1.0f)
                return false;

            aggressor = hit.Aggressor;
            localKill = hit.LocalAggressor;
            return true;
        }

        private static readonly List<ArmorComponent> BodyPlates = new(10);

        private static int BodyArmorClass(Player victim)
        {
            var equipment = victim?.Inventory?.Equipment;
            if (equipment == null) return 0;
            var max = 0;
            try
            {
                ArmorEquipmentReader.Collect(equipment.GetSlot(EquipmentSlot.ArmorVest)?.ContainedItem, BodyPlates);
                ArmorEquipmentReader.Collect(equipment.GetSlot(EquipmentSlot.TacticalVest)?.ContainedItem, BodyPlates);
                foreach (var plate in BodyPlates)
                    if (plate != null) max = Math.Max(max, plate.ArmorClass);
                return max;
            }
            finally { BodyPlates.Clear(); }
        }

        internal static void ReportKill(Player victim, object aggressor, EBodyPart bodyPart, bool hasBodyPart, bool localKill)
        {
            ReportKill(victim, aggressor, bodyPart, hasBodyPart, localKill, null);
        }

        internal static void ReportKill(Player victim, object aggressor, EBodyPart bodyPart, bool hasBodyPart, bool localKill, object killWeapon, DamageInfo finalDamage = null)
        {
            if (victim == null)
                return;

            var now = Plugin.HudTime;
            var victimId = victim.GetInstanceID();

            LastHits.TryGetValue(victimId, out var lastHit);
            var resolvedFromFinalBullet = TryResolveFinalLethalBullet(
                lastHit, now, out var finalBulletAggressor, out var finalBulletLocalKill);
            if (resolvedFromFinalBullet)
            {
                aggressor = finalBulletAggressor;
                localKill = finalBulletLocalKill;
            }

            if (Plugin.OwnKillsOnly != null && Plugin.OwnKillsOnly.Value && !localKill)
                return;

            PruneCombatCaches(now);
            if (RecentKills.TryGetValue(victimId, out var previous) && now - previous < 1.0f)
                return;

            RecentKills[victimId] = now;
            if (localKill && !victim.IsYourPlayer) RaidReadout.Killed();

            var headshot = resolvedFromFinalBullet && lastHit != null && lastHit.HasBodyPart
                ? lastHit.BodyPart == EBodyPart.Head
                : hasBodyPart
                    ? bodyPart == EBodyPart.Head
                    : lastHit != null && lastHit.HasBodyPart && lastHit.BodyPart == EBodyPart.Head;

            var killerName = CombatIntrospection.GetActorName(aggressor);
            if (string.IsNullOrWhiteSpace(killerName) && localKill)
                killerName = "YOU";

            var victimName = CombatIntrospection.GetActorName(victim);
            CombatIdentity killerIdentity;
            if (localKill)
            {
                var localIdentity = CombatIntrospection.GetLocalPlayerIdentity();
                killerIdentity = localIdentity.Faction != ImpactFaction.Unknown || localIdentity.Boss != ImpactBoss.None
                    ? localIdentity
                    : CombatIntrospection.GetIdentity(aggressor);
            }
            else
            {
                killerIdentity = CombatIntrospection.GetIdentity(aggressor);
            }
            var victimIdentity = CombatIntrospection.GetIdentity(victim);
            var weaponShortName = lastHit?.WeaponShortName;
            var weaponTemplateId = lastHit?.WeaponTemplateId;
            var mappedWeaponIdentity = WeaponIconRegistry.HasDefinition(weaponTemplateId, weaponShortName);

            if (killWeapon != null)
            {
                CombatIntrospection.ResolveWeaponIdentity(killWeapon, aggressor, out var killWeaponName, out var killWeaponTemplateId);
                var killWeaponMapped = WeaponIconRegistry.HasDefinition(killWeaponTemplateId, killWeaponName);

                if (killWeaponMapped || !mappedWeaponIdentity)
                {
                    if (!CombatIntrospection.IsGenericWeaponLabel(killWeaponName))
                        weaponShortName = killWeaponName;
                    if (!string.IsNullOrWhiteSpace(killWeaponTemplateId))
                        weaponTemplateId = killWeaponTemplateId;
                    mappedWeaponIdentity = killWeaponMapped;
                }
                else if (CombatIntrospection.IsGenericWeaponLabel(weaponShortName) &&
                         !CombatIntrospection.IsGenericWeaponLabel(killWeaponName))
                {
                    weaponShortName = killWeaponName;
                }
            }

            if (!mappedWeaponIdentity || CombatIntrospection.IsGenericWeaponLabel(weaponShortName) ||
                string.IsNullOrWhiteSpace(weaponTemplateId))
            {
                CombatIntrospection.ResolveWeaponIdentity(null, aggressor, out var heldWeaponName, out var heldWeaponTemplateId);
                var heldWeaponMapped = WeaponIconRegistry.HasDefinition(heldWeaponTemplateId, heldWeaponName);

                if (heldWeaponMapped)
                {
                    if (!CombatIntrospection.IsGenericWeaponLabel(heldWeaponName))
                        weaponShortName = heldWeaponName;
                    if (!string.IsNullOrWhiteSpace(heldWeaponTemplateId))
                        weaponTemplateId = heldWeaponTemplateId;
                    mappedWeaponIdentity = true;
                }
                else
                {
                    if (CombatIntrospection.IsGenericWeaponLabel(weaponShortName) &&
                        !CombatIntrospection.IsGenericWeaponLabel(heldWeaponName))
                        weaponShortName = heldWeaponName;
                    if (string.IsNullOrWhiteSpace(weaponTemplateId) && !string.IsNullOrWhiteSpace(heldWeaponTemplateId))
                        weaponTemplateId = heldWeaponTemplateId;
                }
            }
            var distance = lastHit?.DistanceMeters ?? CombatIntrospection.GetDistanceMeters(aggressor, victim);
            var killerIsPlayer = localKill || CombatIntrospection.IsLocalActor(aggressor);
            var victimIsPlayer = CombatIntrospection.IsLocalActor(victim);

            var level = 0;
            try
            {
                if (Plugin.ShowLevel.Value || Plugin.LevelIcons.Value)
                    level = victim.Profile?.Info?.Level ?? 0;
                if (Plugin.LatinVictims.Value) victimName = ImpactCore.LatinName(victimName);
                if (Plugin.TextFaction.Value)
                {
                    var label = victimIdentity.Boss != ImpactBoss.None ? "BOSS" :
                        victimIdentity.Faction.ToString().ToUpperInvariant();
                    victimName = "[" + label + "] " + victimName;
                }
                if (Plugin.ShowLevel.Value && level > 0)
                    victimName += "  LV " + level;
                if (Plugin.ShowVictimArmor.Value)
                {
                    var armor = BodyArmorClass(victim);
                    if (armor > 0) victimName += "  C" + armor;
                }
                if (Plugin.ShowRound.Value && finalDamage != null && (finalDamage.DamageType & EDamageType.Bullet) != 0 &&
                    !string.IsNullOrWhiteSpace(finalDamage.SourceId))
                {
                    string key = finalDamage.SourceId + " ShortName";
                    string round = CombatIntrospection.LocalizeHudText(key);
                    if (key != round && !string.IsNullOrWhiteSpace(round)) victimName += "  /  " + round;
                }
            }
            catch (Exception ex) { Plugin.Debug("Feed details: " + ex.Message); }

            Feed.Insert(0, new KillFeedEntry
            {
                Started = now,
                Killer = string.IsNullOrWhiteSpace(killerName) ? "UNKNOWN" : killerName,
                VictimLevel = level,
                Victim = string.IsNullOrWhiteSpace(victimName) ? "UNKNOWN" : victimName,
                WeaponShortName = string.IsNullOrWhiteSpace(weaponShortName) ? "WEAPON" : weaponShortName,
                WeaponTemplateId = weaponTemplateId ?? string.Empty,
                DistanceMeters = distance,
                Headshot = headshot,
                LocalKill = localKill,
                KillerFaction = killerIdentity.Faction,
                VictimFaction = victimIdentity.Faction,
                KillerBoss = killerIdentity.Boss,
                VictimBoss = victimIdentity.Boss,
                KillerAssetHint = killerIdentity.AssetHint,
                VictimAssetHint = victimIdentity.AssetHint,
                KillerRole = killerIdentity.RoleName,
                VictimRole = victimIdentity.RoleName,
                KillerRoleValue = killerIdentity.RoleValue,
                VictimRoleValue = victimIdentity.RoleValue,
                KillerIsPlayer = killerIsPlayer,
                VictimIsPlayer = victimIsPlayer,
                KillerIsFollower = killerIdentity.IsFollower,
                VictimIsFollower = victimIdentity.IsFollower
            });

            if (Plugin.IsDebugLoggingEnabled)
            {
                Plugin.Log?.LogInfo(
                    $"Kill Feed identity: killer '{killerName}' faction={killerIdentity.Faction} boss={killerIdentity.Boss} player={killerIsPlayer} role='{killerIdentity.RoleName}'({killerIdentity.RoleValue}); " +
                    $"victim '{victimName}' faction={victimIdentity.Faction} boss={victimIdentity.Boss} follower={victimIdentity.IsFollower} player={victimIsPlayer} role='{victimIdentity.RoleName}'({victimIdentity.RoleValue}); " +
                    $"weapon='{weaponShortName ?? string.Empty}' template='{weaponTemplateId ?? string.Empty}'.");
            }

            while (Feed.Count > 20)
                Feed.RemoveAt(Feed.Count - 1);

            if (localKill)
            {
                var wasAiming = CombatIntrospection.IsAiming(aggressor);
                var bossKill = victimIdentity.Boss != ImpactBoss.None || victimIdentity.Faction == ImpactFaction.BlackDivision;

                ReusableHitPulse.Started = now;
                ReusableHitPulse.Kind = ImpactKind.Kill;
                ReusableHitPulse.IsHeadshot = headshot;
                ReusableHitPulse.Point = finalDamage?.HitPoint ?? Vector3.zero;
                ReusableHitPulse.WasAiming = wasAiming;
                CurrentHit = ReusableHitPulse;

                ReusableKillEffectPulse.Started = now;
                ReusableKillEffectPulse.Headshot = headshot;
                ReusableKillEffectPulse.Boss = bossKill;
                ReusableKillEffectPulse.WasAiming = wasAiming;
                CurrentKillEffect = ReusableKillEffectPulse;

                KillSoundManager.QueueKill(headshot, bossKill, wasAiming);
            }

            LastHits.Remove(victimId);
        }

        private static void PruneCombatCaches(float now)
        {
            if (now - _lastCachePruneAt < 5f)
                return;

            _lastCachePruneAt = now;

            CachePruneKeys.Clear();
            foreach (var pair in LastHits)
            {
                if (now - pair.Value.Time > 15f)
                    CachePruneKeys.Add(pair.Key);
            }
            for (var i = 0; i < CachePruneKeys.Count; i++)
                LastHits.Remove(CachePruneKeys[i]);

            CachePruneKeys.Clear();
            foreach (var pair in RecentKills)
            {
                if (now - pair.Value > 3f)
                    CachePruneKeys.Add(pair.Key);
            }
            for (var i = 0; i < CachePruneKeys.Count; i++)
                RecentKills.Remove(CachePruneKeys[i]);

            CachePruneKeys.Clear();
        }

        internal static void PreviewKillEffect()
        {
            ReusableKillEffectPulse.Started = Plugin.HudTime;
            ReusableKillEffectPulse.Headshot = false;
            ReusableKillEffectPulse.Boss = false;
            ReusableKillEffectPulse.WasAiming = false;
            CurrentKillEffect = ReusableKillEffectPulse;
        }

        internal static IReadOnlyList<KillFeedEntry> GetVisibleFeed(float lifetime, int maxEntries)
        {
            var frame = Time.frameCount;
            if (_lastFeedExpiryFrame != frame)
            {
                _lastFeedExpiryFrame = frame;
                var now = Plugin.HudTime;
                for (var i = Feed.Count - 1; i >= 0; i--)
                {
                    if (now - Feed[i].Started > lifetime)
                        Feed.RemoveAt(i);
                }
            }

            if (Feed.Count <= maxEntries)
                return Feed;

            VisibleFeed.Clear();
            var count = Math.Min(maxEntries, Feed.Count);
            for (var i = 0; i < count; i++)
                VisibleFeed.Add(Feed[i]);
            return VisibleFeed;
        }

        internal static IReadOnlyList<FloatingDamageEntry> GetVisibleFloatingDamage(float lifetime)
        {
            var frame = Time.frameCount;
            if (_lastFloatingDamageExpiryFrame != frame)
            {
                _lastFloatingDamageExpiryFrame = frame;
                var now = Plugin.HudTime;
                for (var i = FloatingDamage.Count - 1; i >= 0; i--)
                {
                    if (now - FloatingDamage[i].Started <= lifetime)
                        continue;

                    var expired = FloatingDamage[i];
                    FloatingDamage.RemoveAt(i);
                    ReleaseFloatingDamageEntry(expired);
                }
            }

            return FloatingDamage;
        }

        private static FloatingDamageEntry AcquireFloatingDamageEntry()
        {
            if (FloatingDamagePool.Count > 0)
                return FloatingDamagePool.Pop();

            return new FloatingDamageEntry();
        }

        private static void ReleaseFloatingDamageEntry(FloatingDamageEntry entry)
        {
            if (entry == null)
                return;

            entry.Started = 0f;
            entry.VictimId = 0;
            entry.Damage = 0f;
            entry.Kind = ImpactKind.Body;
            entry.HorizontalOffset = 0f;
            entry.HorizontalDrift = 0f;
            entry.Sequence = 0;
            entry.CachedShowDecimal = false;
            entry.CachedDisplayText = null;
            entry.CachedMeasureFontSize = -1;
            entry.CachedTextWidth = 0f;
            entry.CachedTextHeight = 0f;

            if (FloatingDamagePool.Count < MaxFloatingDamagePoolSize)
                FloatingDamagePool.Push(entry);
        }

        private static void ReleaseAllFloatingDamageEntries()
        {
            for (var i = 0; i < FloatingDamage.Count; i++)
                ReleaseFloatingDamageEntry(FloatingDamage[i]);
        }
    }
}
