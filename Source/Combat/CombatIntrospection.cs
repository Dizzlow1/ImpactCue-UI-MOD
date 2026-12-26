using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using Comfort.Common;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class CombatIntrospection
    {
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly string[] AimingStateMembers = { "IsAiming", "Aiming", "IsScoped", "IsInScope" };
        private static readonly string[] ScopedStateMembers = { "IsScoped", "IsInScope", "Scoped", "InScope" };
        private static readonly string[] AimingNestedMembers =
        {
            "ProceduralWeaponAnimation", "WeaponAnimation", "HandsController", "FirearmController",
            "Controller", "iPlayer", "Player"
        };
        private static readonly string[] ActorWrapperMembers =
        {
            "iPlayer", "Player", "Owner", "Character", "ObservedPlayer", "PlayerBridge", "Bridge", "SourcePlayer"
        };
        private static Player _cachedLocalPlayer;
        private static float _nextLocalPlayerGlobalScanAt;
        private const float LocalPlayerGlobalScanInterval = 2.0f;

        private static readonly Dictionary<Type, Dictionary<string, MemberInfo>> IntrospectionMemberCache =
            new Dictionary<Type, Dictionary<string, MemberInfo>>();

        internal static bool LooksLikeActor(object value)
        {
            if (value == null)
                return false;

            if (value is Player)
                return true;

            var type = value.GetType();
            return type.GetProperty("IsYourPlayer", AnyInstance) != null ||
                   type.GetProperty("Profile", AnyInstance) != null ||
                   type.GetProperty("iPlayer", AnyInstance) != null;
        }

        internal static bool IsLocalActor(object value)
        {
            if (value == null)
                return false;

            if (value is IObserverToPlayerBridge bridge)
                return IsLocalActor(bridge.iPlayer);

            if (value is Player player)
            {
                if (player.IsYourPlayer)
                    _cachedLocalPlayer = player;
                return player.IsYourPlayer;
            }

            if (value is IPlayer iPlayer)
            {
                var castPlayer = iPlayer.TryCast<Player>();
                if (castPlayer != null && castPlayer.IsYourPlayer)
                    _cachedLocalPlayer = castPlayer;
                return iPlayer.IsYourPlayer;
            }

            try
            {
                var localFlag = ReadMember(value, "IsYourPlayer");
                if (localFlag is bool isLocal)
                    return isLocal;

                var inner = ReadMember(value, "iPlayer");
                if (inner != null && !ReferenceEquals(inner, value))
                    return IsLocalActor(inner);
            }
            catch
            {

            }

            return false;
        }

        internal static bool IsAiming(object actor)
        {
            return TryReadAiming(actor, 0);
        }

        private static bool TryReadAiming(object instance, int depth)
        {
            if (instance == null || depth > 5)
                return false;

            try
            {
                foreach (var name in AimingStateMembers)
                {
                    var value = ReadMember(instance, name);
                    if (value is bool state)
                        return state;
                }

                foreach (var name in AimingNestedMembers)
                {
                    var inner = ReadMember(instance, name);
                    if (inner != null && !ReferenceEquals(inner, instance) && TryReadAiming(inner, depth + 1))
                        return true;
                }
            }
            catch
            {

            }

            return false;
        }

        internal static bool IsScoped(object actor)
        {
            return TryReadScoped(actor, 0);
        }

        private static bool TryReadScoped(object instance, int depth)
        {
            if (instance == null || depth > 5)
                return false;

            try
            {
                foreach (var name in ScopedStateMembers)
                {
                    var value = ReadMember(instance, name);
                    if (value is bool state && state)
                        return true;
                }

                foreach (var name in AimingNestedMembers)
                {
                    var inner = ReadMember(instance, name);
                    if (inner != null && !ReferenceEquals(inner, instance) && TryReadScoped(inner, depth + 1))
                        return true;
                }
            }
            catch
            {
            }

            return false;
        }

        internal static string GetActorName(object actor)
        {
            if (actor == null)
                return string.Empty;

            try
            {
                var inner = ReadMember(actor, "iPlayer");
                if (inner != null && !ReferenceEquals(inner, actor))
                {
                    var innerName = GetActorName(inner);
                    if (!string.IsNullOrWhiteSpace(innerName))
                        return innerName;
                }

                var profile = ReadMember(actor, "Profile");
                var nickname = ReadString(profile, "Nickname", "Name");
                if (!string.IsNullOrWhiteSpace(nickname))
                    return nickname;
            }
            catch
            {

            }

            var direct = ReadString(actor, "Nickname", "PlayerName", "Name");
            if (!string.IsNullOrWhiteSpace(direct))
                return direct;

            if (IsLocalActor(actor))
                return "YOU";

            return actor.GetType().Name;
        }

        internal static ImpactFaction GetFaction(object actor)
        {
            return GetIdentity(actor).Faction;
        }

        internal static CombatIdentity GetIdentity(object actor)
        {
            if (actor == null)
                return new CombatIdentity();

            try
            {
                var inner = ReadMember(actor, "iPlayer");
                if (inner != null && !ReferenceEquals(inner, actor))
                {
                    var innerIdentity = GetIdentity(inner);
                    if (innerIdentity.Faction != ImpactFaction.Unknown || innerIdentity.Boss != ImpactBoss.None)
                        return innerIdentity;
                }

                var profile = ReadMember(actor, "Profile");
                var info = ReadMember(profile, "Info");
                var settings = ReadMember(info, "Settings");
                var roleObject = ReadMember(settings, "Role");
                var roleName = roleObject?.ToString() ?? ReadText(settings, "Role");
                var roleValue = TryGetRoleValue(roleObject);
                var role = NormalizeFactionToken(roleName);

                var side = ReadText(info, "Side", "Faction");
                if (string.IsNullOrWhiteSpace(side))
                    side = ReadText(profile, "Side", "Faction");
                var normalizedSide = NormalizeFactionToken(side);

                var actorName = NormalizeFactionToken(GetActorName(actor));
                var boss = ClassifyBoss(role, roleValue, actorName);

                var isLocalPlayer = IsLocalActor(actor);
                var faction = isLocalPlayer
                    ? ClassifyLocalPlayerFaction(normalizedSide, role, roleValue, boss)
                    : ClassifyFaction(role, roleValue, normalizedSide, boss);

                // EFT/Fika PMC squad members can still expose BotFollower/BossGroup state.
                // Keep their actual PMC faction authoritative instead of treating them as
                // boss followers in Kill Feed identity/color handling.
                var isPmcFaction = faction == ImpactFaction.USEC || faction == ImpactFaction.BEAR;
                var isFollower = !isPmcFaction && IsFollowerActor(actor, role);

                return new CombatIdentity
                {
                    Faction = faction,
                    Boss = boss,
                    RoleName = roleName ?? string.Empty,
                    RoleValue = roleValue,
                    AssetHint = BuildAssetHint(faction, boss, roleName),
                    IsFollower = isFollower
                };
            }
            catch (Exception ex)
            {
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Log?.LogInfo($"Identity classification failed for '{GetActorName(actor)}': {ex.GetType().Name}: {ex.Message}");
            }

            return new CombatIdentity();
        }

        internal static ImpactFaction GetLocalPlayerFaction()
        {
            return GetLocalPlayerIdentity().Faction;
        }

        internal static void CacheLocalPlayer(Player player)
        {
            if (player != null && player.IsYourPlayer)
                _cachedLocalPlayer = player;
        }

        internal static void ResetLocalPlayerCache()
        {
            _cachedLocalPlayer = null;
            _nextLocalPlayerGlobalScanAt = 0f;
            _cachedWeaponIdentitySource = null;
            _cachedWeaponIdentityName = null;
            _cachedWeaponIdentityTemplateId = null;
        }

        internal static Player GetLocalPlayer()
        {
            try
            {
                if (_cachedLocalPlayer != null && _cachedLocalPlayer.IsYourPlayer)
                    return _cachedLocalPlayer;

                try
                {
                    var ownerPlayer = GamePlayerOwner.MyPlayer;
                    if (ownerPlayer != null && ownerPlayer.IsYourPlayer)
                    {
                        _cachedLocalPlayer = ownerPlayer;
                        return _cachedLocalPlayer;
                    }
                }
                catch
                {
                }

                _cachedLocalPlayer = TryGetLocalPlayerFromGameWorld();
                if (_cachedLocalPlayer != null)
                    return _cachedLocalPlayer;

                var now = Time.realtimeSinceStartup;
                if (now < _nextLocalPlayerGlobalScanAt)
                    return null;
                _nextLocalPlayerGlobalScanAt = now + LocalPlayerGlobalScanInterval;

                var players = Resources.FindObjectsOfTypeAll<Player>();
                for (var i = 0; i < players.Length; i++)
                {
                    var player = players[i];
                    if (player != null && player.IsYourPlayer)
                    {
                        _cachedLocalPlayer = player;
                        return player;
                    }
                }
            }
            catch
            {
                _cachedLocalPlayer = null;
            }

            return null;
        }

        internal static CombatIdentity GetLocalPlayerIdentity()
        {
            var player = GetLocalPlayer();
            return player != null ? GetIdentity(player) : new CombatIdentity();
        }

        private static Player TryGetLocalPlayerFromGameWorld()
        {
            try
            {
                var world = Singleton<GameWorld>.Instance;
                if (world == null)
                    return null;

                var main =
                    ReadMember(world, "MainPlayer") ??
                    ReadMember(world, "Player") ??
                    ReadMember(world, "LocalPlayer");

                if (main is Player player && player.IsYourPlayer)
                    return player;
            }
            catch
            {

            }

            return null;
        }

        private static int TryGetRoleValue(object roleObject)
        {
            if (roleObject == null)
                return int.MinValue;

            try
            {
                return Convert.ToInt32(roleObject);
            }
            catch
            {
                return int.MinValue;
            }
        }

        private static ImpactBoss ClassifyBoss(string role, int roleValue, string actorName)
        {

            if (roleValue == 848424 || role == "BOSSWEDGE" || role == "BOSSWEDGELAB" ||
                role.Contains("WEDGE") || actorName == "WEDGE")
                return ImpactBoss.Wedge;

            if (role == "BOSSBULLYBLACKDIV" || role == "BOSSBLACKDIV" || role == "BLACKDIVBOSS")
                return ImpactBoss.BlackDivisionBoss;

            if ((roleValue >= 848420 && roleValue <= 848423) || role.Contains("BLACKDIV") ||
                role.Contains("BLACKDIVISION"))
                return ImpactBoss.Generic;

            switch (role)
            {
                case "BOSSBULLY": return ImpactBoss.Reshala;
                case "BOSSGLUHAR": return ImpactBoss.Glukhar;
                case "BOSSKILLA": return ImpactBoss.Killa;
                case "BOSSKILLAAGRO": return ImpactBoss.VengefulKilla;
                case "BOSSKNIGHT": return ImpactBoss.Knight;
                case "BOSSKOJANIY": return ImpactBoss.Shturman;
                case "BOSSKOLONTAY": return ImpactBoss.Kollontay;
                case "BOSSPARTISAN": return ImpactBoss.Partisan;
                case "BOSSSANITAR": return ImpactBoss.Sanitar;
                case "BOSSTAGILLA": return ImpactBoss.Tagilla;
                case "BOSSTAGILLAAGRO": return ImpactBoss.ShadowTagilla;
                case "BOSSGIFTER":
                case "GIFTER": return ImpactBoss.SantaClaus;
                case "BOSSZRYACHIY":
                case "RAVANGEZRYACHIYEVENT":
                case "PEACEFULLZRYACHIYEVENT":
                case "FOLLOWERZRYACHIY": return ImpactBoss.Zryachiy;
                case "BOSSBOAR": return ImpactBoss.Kaban;
                case "FOLLOWERBIGPIPE": return ImpactBoss.BigPipe;
                case "FOLLOWERBIRDEYE": return ImpactBoss.Birdeye;
                case "SECTANTPRIEST":
                case "SECTACTPRIESTEVENT": return ImpactBoss.CultistPriest;
                case "SECTANTWARRIOR":
                case "SECTANTONI":
                case "SECTANTPREDVESTNIK":
                case "SECTANTPRIZRAK": return ImpactBoss.Cultist;
                case "INFECTEDTAGILLA": return ImpactBoss.Tagilla;
            }

            if (role == "FOLLOWERTEST")
                return ImpactBoss.None;

            if (role.StartsWith("FOLLOWER") || role.Contains("GUARD") ||
                role == "BOSSBOARSNIPER" || role == "TAGILLAHELPERAGRO")
                return ImpactBoss.Generic;

            return ImpactBoss.None;
        }

        private static bool IsFollowerActor(object actor, string normalizedRole)
        {
            if (!string.IsNullOrEmpty(normalizedRole))
            {
                if (normalizedRole.StartsWith("FOLLOWER", StringComparison.Ordinal) ||
                    normalizedRole.Contains("GUARD") ||
                    normalizedRole == "BOSSBOARSNIPER" ||
                    normalizedRole == "TAGILLAHELPERAGRO")
                    return true;
            }

            try
            {
                var aiData = ReadMember(actor, "AIData");
                var botOwner = ReadMember(aiData, "BotOwner");
                var botFollower = ReadMember(botOwner, "BotFollower");
                var haveBoss = ReadMember(botFollower, "HaveBoss");
                if (haveBoss is bool followsBoss && followsBoss)
                    return true;

                // Fallback for AI variants where BotFollower is not populated but the bot
                // still belongs to an EFT BossGroup. The Boss itself must not be marked as
                // its own follower.
                var botsGroup = ReadMember(botOwner, "BotsGroup");
                var bossGroup = ReadMember(botsGroup, "BossGroup");
                var groupBoss = ReadMember(bossGroup, "Boss");
                if (groupBoss != null && botOwner != null && !ReferenceEquals(groupBoss, botOwner))
                    return true;
            }
            catch
            {
            }

            return false;
        }

        private static ImpactFaction ClassifyLocalPlayerFaction(string side, string role, int roleValue, ImpactBoss boss)
        {

            if (side == "USEC")
                return ImpactFaction.USEC;
            if (side == "BEAR")
                return ImpactFaction.BEAR;
            if (side == "SAVAGE" || side == "SCAV")
                return ImpactFaction.Scav;

            return ClassifyFaction(role, roleValue, side, boss);
        }

        private static ImpactFaction ClassifyFaction(string role, int roleValue, string side, ImpactBoss boss)
        {

            if (roleValue >= 848420 && roleValue <= 848424)
                return ImpactFaction.BlackDivision;
            if (roleValue >= 848400 && roleValue <= 848419)
                return ImpactFaction.RUAF;
            if (roleValue >= 1170 && roleValue <= 1179)
                return ImpactFaction.UNTAR;

            if (role.Contains("BLACKDIV") || role.Contains("BLACKDIVISION"))
                return ImpactFaction.BlackDivision;
            if (role.Contains("UNTAR"))
                return ImpactFaction.UNTAR;
            if (role == "RUAF" || role.StartsWith("RUAF"))
                return ImpactFaction.RUAF;
            if (role == "ISB" || role.StartsWith("ISB") || role.Contains("ISRAELSECURITY"))
                return ImpactFaction.ISB;
            if (role.Contains("REMNANT"))
                return ImpactFaction.Remnant;

            // Preserve the explicit EFT PMC side before broad boss/follower-role fallbacks.
            // Squad membership can surface through BossGroup/BotFollower without changing
            // the actor's real USEC/BEAR faction.
            if (side == "USEC")
                return ImpactFaction.USEC;
            if (side == "BEAR")
                return ImpactFaction.BEAR;

            switch (boss)
            {
                case ImpactBoss.Wedge:
                case ImpactBoss.BlackDivisionBoss:
                    return ImpactFaction.BlackDivision;
                case ImpactBoss.CultistPriest:
                case ImpactBoss.Cultist:
                case ImpactBoss.Zryachiy:
                    return ImpactFaction.Cultist;
                case ImpactBoss.Knight:
                case ImpactBoss.BigPipe:
                case ImpactBoss.Birdeye:
                    return ImpactFaction.Rogue;
                case ImpactBoss.Partisan:
                    return ImpactFaction.Unknown;
                case ImpactBoss.SantaClaus:
                    return ImpactFaction.Santa;
                case ImpactBoss.Tagilla when role == "INFECTEDTAGILLA":
                    return ImpactFaction.Zombie;
                case ImpactBoss.None:
                    break;
                default:
                    return ImpactFaction.Scav;
            }

            switch (role)
            {
                case "PMCUSEC":
                case "USEC":
                    return ImpactFaction.USEC;
                case "PMCBEAR":
                case "BEAR":
                    return ImpactFaction.BEAR;

                case "PMCBOT":
                    return ImpactFaction.Raider;
                case "EXUSEC":
                    return ImpactFaction.Rogue;

                case "SECTANTWARRIOR":
                case "SECTANTONI":
                case "SECTANTPREDVESTNIK":
                case "SECTANTPRIZRAK":
                    return ImpactFaction.Cultist;

                case "FOLLOWERZRYACHIY":
                    return ImpactFaction.Cultist;

                case "FOLLOWERBULLY":
                case "FOLLOWERGLUHARASSAULT":
                case "FOLLOWERGLUHARSCOUT":
                case "FOLLOWERGLUHARSECURITY":
                case "FOLLOWERGLUHARSNIPE":
                case "FOLLOWERKOJANIY":
                case "FOLLOWERSANITAR":
                case "FOLLOWERBOAR":
                case "FOLLOWERBOARCLOSE1":
                case "FOLLOWERBOARCLOSE2":
                case "FOLLOWERKOLONTAYASSAULT":
                case "FOLLOWERKOLONTAYSECURITY":
                case "BOSSBOARSNIPER":
                case "TAGILLAHELPERAGRO":
                    return ImpactFaction.Scav;

                case "ARENAFIGHTEREVENT":
                    return ImpactFaction.Smuggler;
                case "PEACEMAKER":
                    return ImpactFaction.Peacekeeper;
                case "SKIER":
                    return ImpactFaction.Skier;
                case "GIFTER":
                    return ImpactFaction.Santa;
                case "SHOOTERBTR":
                    return ImpactFaction.BTR;
                case "SPIRITSPRING":
                case "SPIRITWINTER":
                    return ImpactFaction.Event;
            }

            if (role.StartsWith("INFECTED"))
                return ImpactFaction.Zombie;

            switch (role)
            {
                case "ASSAULT":
                case "ASSAULTGROUP":
                case "CRAZYASSAULTEVENT":
                case "CURSEDASSAULT":
                case "MARKSMAN":
                    return ImpactFaction.Scav;
            }

            if (roleValue > 200 || role.Contains("CUSTOM"))
                return ImpactFaction.Custom;

            if (side == "USEC")
                return ImpactFaction.USEC;
            if (side == "BEAR")
                return ImpactFaction.BEAR;
            if (side == "SAVAGE" || side == "SCAV")
                return ImpactFaction.Scav;

            return ImpactFaction.Unknown;
        }

        private static string BuildAssetHint(ImpactFaction faction, ImpactBoss boss, string roleName)
        {

            switch (faction)
            {
                case ImpactFaction.BlackDivision: return "blackdivision";
                case ImpactFaction.UNTAR: return "untar";
                case ImpactFaction.RUAF: return "ruaf";
                case ImpactFaction.ISB: return "isb";
                case ImpactFaction.Remnant: return "remnant";
                case ImpactFaction.Raider: return "raider";
                case ImpactFaction.Rogue: return "rogue";
                case ImpactFaction.Cultist: return "cultist";
                case ImpactFaction.Guard: return "guard";
                case ImpactFaction.Smuggler: return "smuggler";
                case ImpactFaction.Peacekeeper: return "peacekeeper";
                case ImpactFaction.Skier: return "skier";
                case ImpactFaction.Zombie: return "infected";
                case ImpactFaction.BTR: return "btr";
                case ImpactFaction.Santa: return "gifter";
                default: return roleName ?? string.Empty;
            }
        }

        private static string NormalizeFactionToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var chars = value.ToCharArray();
            var buffer = new char[chars.Length];
            var count = 0;
            for (var i = 0; i < chars.Length; i++)
            {
                var c = chars[i];
                if (char.IsLetterOrDigit(c))
                    buffer[count++] = char.ToUpperInvariant(c);
            }

            return new string(buffer, 0, count);
        }

        internal static float GetDistanceMeters(object attacker, object victim)
        {
            if (!TryGetPosition(attacker, out var a) || !TryGetPosition(victim, out var b))
                return -1f;

            var distance = Vector3.Distance(a, b);
            return float.IsNaN(distance) || float.IsInfinity(distance) ? -1f : Math.Max(0f, distance);
        }

        private static bool TryGetPosition(object actor, out Vector3 position, int depth = 0)
        {
            position = default;
            if (actor == null || depth > 5)
                return false;

            try
            {
                if (actor is Component component)
                {
                    position = component.transform.position;
                    return true;
                }

                if (actor is GameObject gameObject)
                {
                    position = gameObject.transform.position;
                    return true;
                }

                var direct = ReadMember(actor, "Position");
                if (direct is Vector3 vector)
                {
                    position = vector;
                    return true;
                }

                var transformValue = ReadMember(actor, "Transform");
                if (transformValue is Transform transform)
                {
                    position = transform.position;
                    return true;
                }

                foreach (var memberName in ActorWrapperMembers)
                {
                    var inner = ReadMember(actor, memberName);
                    if (inner != null && !ReferenceEquals(inner, actor) && TryGetPosition(inner, out position, depth + 1))
                        return true;
                }
            }
            catch
            {

            }

            return false;
        }

        private static object ReadMember(object instance, string name)
        {
            if (instance == null || string.IsNullOrEmpty(name))
                return null;

            try
            {
                var type = instance.GetType();
                if (!IntrospectionMemberCache.TryGetValue(type, out var members))
                {
                    members = new Dictionary<string, MemberInfo>(StringComparer.Ordinal);
                    IntrospectionMemberCache[type] = members;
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
            }
            catch
            {

            }

            return null;
        }

        internal static string SafeToString(object value)
        {
            if (value == null)
                return string.Empty;

            if (value is string text)
                return text;

            if (value is Enum || value is IFormattable || value is bool)
                return value.ToString() ?? string.Empty;

            if (value is Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase il2Obj)
            {
                if (il2Obj.Pointer == IntPtr.Zero)
                    return string.Empty;

                if (il2Obj is UnityEngine.Object unityObj)
                    return unityObj != null ? (unityObj.name ?? string.Empty) : string.Empty;

                return string.Empty;
            }

            return value.ToString() ?? string.Empty;
        }

        private static string ReadText(object instance, string name)
        {
            if (instance == null || string.IsNullOrEmpty(name))
                return string.Empty;

            try
            {
                var value = ReadMember(instance, name);
                if (value == null)
                    return string.Empty;

                var text = SafeToString(value);
                return !string.IsNullOrWhiteSpace(text) ? text : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ReadText(object instance, string firstName, string secondName)
        {
            var value = ReadText(instance, firstName);
            return !string.IsNullOrWhiteSpace(value) ? value : ReadText(instance, secondName);
        }

        private static string ReadText(object instance, params string[] names)
        {
            if (instance == null)
                return string.Empty;

            foreach (var name in names)
            {
                try
                {
                    var value = ReadMember(instance, name);
                    if (value != null)
                    {
                        var text = SafeToString(value);
                        if (!string.IsNullOrWhiteSpace(text))
                            return text;
                    }
                }
                catch
                {

                }
            }

            return string.Empty;
        }

        private static string ReadString(object instance, string name)
        {
            if (instance == null || string.IsNullOrEmpty(name))
                return string.Empty;

            try
            {
                var value = ReadMember(instance, name);
                return value is string text && !string.IsNullOrWhiteSpace(text) ? text : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ReadString(object instance, string firstName, string secondName)
        {
            var value = ReadString(instance, firstName);
            return !string.IsNullOrWhiteSpace(value) ? value : ReadString(instance, secondName);
        }

        private static string ReadString(object instance, params string[] names)
        {
            if (instance == null)
                return string.Empty;

            foreach (var name in names)
            {
                try
                {
                    var value = ReadMember(instance, name);
                    if (value is string text && !string.IsNullOrWhiteSpace(text))
                        return text;
                }
                catch
                {

                }
            }

            return string.Empty;
        }
    }
}
