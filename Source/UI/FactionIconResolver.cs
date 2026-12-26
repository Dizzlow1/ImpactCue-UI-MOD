using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{

    internal static class FactionIconResolver
    {
        private sealed class CacheState
        {
            public Texture2D Icon;
            public float NextScanAt;
            public int ScanAttempts;
            public bool LoggedFailure;
        }

        private const int MaxScanAttemptsPerRaid = 2;

        private static readonly Dictionary<ImpactFaction, CacheState> Cache =
            new Dictionary<ImpactFaction, CacheState>();
        private static readonly ImpactFaction[] DiscoveryOrder =
        {
            ImpactFaction.USEC, ImpactFaction.BEAR, ImpactFaction.Scav
        };
        private static bool _raidDiscoveryActive;
        private static bool _discoveryRequested;
        private static int _globalScanAttempt;
        private static float _nextGlobalScanAt;
        private static bool _loggedGlobalFailure;
        private static int _pendingCandidateMode;
        private static int _pendingCandidateFactionIndex;
        private static int _pendingCandidateIndex;

        private static readonly string[] UsecTokens = { "usec" };
        private static readonly string[] BearTokens = { "bear" };
        private static readonly string[] ScavTokens = { "scav", "savage" };

        private static readonly string[] UsecExactNames =
        {
            "usec", "useclogo", "usecemblem", "usecicon", "usecfaction", "usecsymbol", "usecbadge"
        };

        private static readonly string[] BearExactNames =
        {
            "bear", "bearlogo", "bearemblem", "bearicon", "bearfaction", "bearsymbol", "bearbadge"
        };

        private static readonly string[] ScavExactNames =
        {
            "scav", "scavlogo", "scavemblem", "scavicon", "scavfaction", "scavsymbol", "scavbadge",
            "savage", "savagelogo", "savageemblem", "savageicon"
        };

        private static readonly string[] FactionAssetPenalties =
        {
            "cloth", "clothing", "upper", "lower", "body", "head", "voice", "portrait",
            "profile", "playercard", "avatar", "face", "weapon", "sleeve", "hand", "dogtag",
            "quest", "item", "trader", "background", "banner", "poster", "spawn", "prefab",
            "material", "atlas", "diffuse", "albedo", "normal", "specular", "metallic",
            "roughness", "thumbnail", "preview", "loading", "splash", "map", "helmet",
            "armor", "backpack", "rig", "loot"
        };

        private struct SpriteCandidate
        {
            internal Sprite Sprite;
            internal int Score;
        }

        private struct TextureCandidate
        {
            internal Texture2D Texture;
            internal int Score;
        }

        private static readonly List<SpriteCandidate> UsecSpriteCandidates = new List<SpriteCandidate>(8);
        private static readonly List<SpriteCandidate> BearSpriteCandidates = new List<SpriteCandidate>(8);
        private static readonly List<SpriteCandidate> ScavSpriteCandidates = new List<SpriteCandidate>(8);
        private static readonly List<TextureCandidate> UsecTextureCandidates = new List<TextureCandidate>(8);
        private static readonly List<TextureCandidate> BearTextureCandidates = new List<TextureCandidate>(8);
        private static readonly List<TextureCandidate> ScavTextureCandidates = new List<TextureCandidate>(8);

        private const int CandidatePoolSize = 8;
        private const int MinimumFactionScore = 70;

        private static bool _initialized;

        internal static void Initialize()
        {
            if (_initialized)
                return;

            _initialized = true;
            ClearCache(true);
            Plugin.Debug("Faction icon resolver initialized with strict runtime validation.");
        }

        internal static void BeginRaid(float earliestScanAt)
        {
            Initialize();
            _raidDiscoveryActive = true;
            _discoveryRequested = false;
            _globalScanAttempt = 0;
            _nextGlobalScanAt = earliestScanAt;
            _loggedGlobalFailure = false;
            _pendingCandidateMode = 0;
            _pendingCandidateFactionIndex = 0;
            _pendingCandidateIndex = 0;
            ClearCandidateLists();

            for (var i = 0; i < DiscoveryOrder.Length; i++)
            {
                var faction = DiscoveryOrder[i];
                if (!Cache.TryGetValue(faction, out var state) || state == null)
                {
                    state = new CacheState();
                    Cache[faction] = state;
                }

                if (state.Icon != null)
                    continue;

                state.NextScanAt = earliestScanAt;
                state.ScanAttempts = 0;
                state.LoggedFailure = false;
            }
        }

        internal static void EndRaid()
        {
            _raidDiscoveryActive = false;
            _discoveryRequested = false;
            _pendingCandidateMode = 0;
            _pendingCandidateFactionIndex = 0;
            _pendingCandidateIndex = 0;
            ClearCandidateLists();
        }

        internal static void Shutdown()
        {
            ClearCache(true);
            _initialized = false;
        }

        internal static void UpdateDiscovery()
        {
            if (!_raidDiscoveryActive || DiscoveryOrder.Length == 0)
                return;

            var editing = Plugin.HudPositionEditMode != null && Plugin.HudPositionEditMode.Value;
            if ((Plugin.EnableKillFeed != null && !Plugin.EnableKillFeed.Value) ||
                (Plugin.ShowFactionIcon != null && !Plugin.ShowFactionIcon.Value))
                return;

            if (editing)
                _discoveryRequested = true;
            if (!_discoveryRequested)
                return;

            if (_pendingCandidateMode != 0)
            {
                ProcessOnePendingCandidateFaction();
                return;
            }

            if (!AnyMissingFactionIcon())
                return;

            var now = Time.realtimeSinceStartup;
            if (now < _nextGlobalScanAt || _globalScanAttempt >= MaxScanAttemptsPerRaid)
                return;

            _globalScanAttempt++;
            var scanSprites = (_globalScanAttempt & 1) == 1;

            _nextGlobalScanAt = _globalScanAttempt == 1
                ? now + 0.75f
                : _globalScanAttempt == 2
                    ? now + 5f
                    : _globalScanAttempt == 3
                        ? now + 0.75f
                        : float.PositiveInfinity;

            ScanLoadedFactionMarksBatch(scanSprites);

            for (var i = 0; i < DiscoveryOrder.Length; i++)
            {
                if (!Cache.TryGetValue(DiscoveryOrder[i], out var state) || state == null || state.Icon != null)
                    continue;
                state.ScanAttempts = _globalScanAttempt;
            }

            if (_pendingCandidateMode == 0 && _globalScanAttempt >= MaxScanAttemptsPerRaid && AnyMissingFactionIcon() &&
                Plugin.IsDebugLoggingEnabled && !_loggedGlobalFailure)
            {
                _loggedGlobalFailure = true;
                Plugin.Log?.LogWarning(
                    "ImpactCue: one or more verified faction emblems were not found after shared asset discovery. " +
                    "Missing icons will stay hidden instead of using unrelated textures.");
            }
        }

        private static bool AnyMissingFactionIcon()
        {
            for (var i = 0; i < DiscoveryOrder.Length; i++)
            {
                if (!Cache.TryGetValue(DiscoveryOrder[i], out var state) || state == null || state.Icon == null)
                    return true;
            }
            return false;
        }

        internal static void ClearCache(bool destroyTextures)
        {
            _raidDiscoveryActive = false;
            _discoveryRequested = false;
            _globalScanAttempt = 0;
            _nextGlobalScanAt = 0f;
            _loggedGlobalFailure = false;
            _pendingCandidateMode = 0;
            _pendingCandidateFactionIndex = 0;
            _pendingCandidateIndex = 0;
            ClearCandidateLists();
            foreach (var pair in Cache)
            {
                var icon = pair.Value != null ? pair.Value.Icon : null;
                if (destroyTextures && icon != null)
                {
                    try { UnityEngine.Object.Destroy(icon); }
                    catch { }
                }
            }

            Cache.Clear();
        }

        internal static ImpactFaction ToDisplayFaction(ImpactFaction faction)
        {
            switch (faction)
            {
                case ImpactFaction.USEC:
                    return ImpactFaction.USEC;
                case ImpactFaction.BEAR:
                    return ImpactFaction.BEAR;

                case ImpactFaction.Scav:
                case ImpactFaction.Raider:
                case ImpactFaction.Rogue:
                case ImpactFaction.Cultist:
                case ImpactFaction.Guard:
                case ImpactFaction.Smuggler:
                case ImpactFaction.Zombie:
                case ImpactFaction.Santa:
                    return ImpactFaction.Scav;

                default:
                    return ImpactFaction.Unknown;
            }
        }

        internal static bool CanAttempt(ImpactFaction faction)
        {
            var display = ToDisplayFaction(faction);
            return display == ImpactFaction.USEC || display == ImpactFaction.BEAR || display == ImpactFaction.Scav;
        }

        internal static Texture2D GetFactionIcon(ImpactFaction faction, string assetHint = null)
        {
            Initialize();

            var display = ToDisplayFaction(faction);
            if (!CanAttempt(display))
                return null;

            if (Cache.TryGetValue(display, out var state) && state != null && state.Icon != null)
                return state.Icon;

            _discoveryRequested = true;
            return null;
        }

        internal static string FactionLabel(ImpactFaction faction)
        {
            switch (ToDisplayFaction(faction))
            {
                case ImpactFaction.USEC: return "USEC";
                case ImpactFaction.BEAR: return "BEAR";
                default: return "SCAV";
            }
        }

        private static void ScanLoadedFactionMarksBatch(bool scanSprites)
        {
            if (scanSprites)
            {
                UsecSpriteCandidates.Clear();
                BearSpriteCandidates.Clear();
                ScavSpriteCandidates.Clear();

                try
                {
                    var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
                    for (var i = 0; i < sprites.Length; i++)
                    {
                        var sprite = sprites[i];
                        if (sprite == null || sprite.texture == null)
                            continue;

                        ScoreSpriteForMissingFaction(ImpactFaction.USEC, UsecTokens, UsecExactNames, UsecSpriteCandidates, sprite);
                        ScoreSpriteForMissingFaction(ImpactFaction.BEAR, BearTokens, BearExactNames, BearSpriteCandidates, sprite);
                        ScoreSpriteForMissingFaction(ImpactFaction.Scav, ScavTokens, ScavExactNames, ScavSpriteCandidates, sprite);
                    }
                }
                catch (Exception ex)
                {
                    if (Plugin.IsDebugLoggingEnabled)
                        Plugin.Debug("Shared faction Sprite scan failed: " + ex.GetType().Name + ": " + ex.Message);
                    return;
                }

                _pendingCandidateMode = 1;
                _pendingCandidateFactionIndex = 0;
                _pendingCandidateIndex = 0;
                return;
            }

            UsecTextureCandidates.Clear();
            BearTextureCandidates.Clear();
            ScavTextureCandidates.Clear();

            try
            {
                var textures = Resources.FindObjectsOfTypeAll<Texture2D>();
                for (var i = 0; i < textures.Length; i++)
                {
                    var texture = textures[i];
                    if (texture == null || texture.width < 16 || texture.height < 16)
                        continue;

                    ScoreTextureForMissingFaction(ImpactFaction.USEC, UsecTokens, UsecExactNames, UsecTextureCandidates, texture);
                    ScoreTextureForMissingFaction(ImpactFaction.BEAR, BearTokens, BearExactNames, BearTextureCandidates, texture);
                    ScoreTextureForMissingFaction(ImpactFaction.Scav, ScavTokens, ScavExactNames, ScavTextureCandidates, texture);
                }
            }
            catch (Exception ex)
            {
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Shared faction Texture scan failed: " + ex.GetType().Name + ": " + ex.Message);
                return;
            }

            _pendingCandidateMode = 2;
            _pendingCandidateFactionIndex = 0;
            _pendingCandidateIndex = 0;
        }

        private static void ProcessOnePendingCandidateFaction()
        {
            if (_pendingCandidateMode == 0)
                return;

            while (_pendingCandidateFactionIndex < DiscoveryOrder.Length)
            {
                var faction = DiscoveryOrder[_pendingCandidateFactionIndex];
                if (!IsFactionIconMissing(faction))
                {
                    _pendingCandidateFactionIndex++;
                    _pendingCandidateIndex = 0;
                    continue;
                }

                if (_pendingCandidateMode == 1)
                {
                    var candidates = GetSpriteCandidates(faction);
                    if (candidates != null && _pendingCandidateIndex < candidates.Count)
                    {
                        TryResolveSpriteCandidate(faction, candidates[_pendingCandidateIndex++]);
                        return;
                    }
                }
                else
                {
                    var candidates = GetTextureCandidates(faction);
                    if (candidates != null && _pendingCandidateIndex < candidates.Count)
                    {
                        TryResolveTextureCandidate(faction, candidates[_pendingCandidateIndex++]);
                        return;
                    }
                }

                _pendingCandidateFactionIndex++;
                _pendingCandidateIndex = 0;
            }

            _pendingCandidateMode = 0;
            _pendingCandidateFactionIndex = 0;
            _pendingCandidateIndex = 0;
            ClearCandidateLists();

            if (_globalScanAttempt >= MaxScanAttemptsPerRaid && AnyMissingFactionIcon() &&
                Plugin.IsDebugLoggingEnabled && !_loggedGlobalFailure)
            {
                _loggedGlobalFailure = true;
                Plugin.Log?.LogWarning(
                    "ImpactCue: one or more verified faction emblems were not found after shared asset discovery. " +
                    "Missing icons will stay hidden instead of using unrelated textures.");
            }
        }

        private static List<SpriteCandidate> GetSpriteCandidates(ImpactFaction faction)
        {
            if (faction == ImpactFaction.USEC) return UsecSpriteCandidates;
            if (faction == ImpactFaction.BEAR) return BearSpriteCandidates;
            return ScavSpriteCandidates;
        }

        private static List<TextureCandidate> GetTextureCandidates(ImpactFaction faction)
        {
            if (faction == ImpactFaction.USEC) return UsecTextureCandidates;
            if (faction == ImpactFaction.BEAR) return BearTextureCandidates;
            return ScavTextureCandidates;
        }

        private static void ClearCandidateLists()
        {
            UsecSpriteCandidates.Clear();
            BearSpriteCandidates.Clear();
            ScavSpriteCandidates.Clear();
            UsecTextureCandidates.Clear();
            BearTextureCandidates.Clear();
            ScavTextureCandidates.Clear();
        }

        private static bool IsFactionIconMissing(ImpactFaction faction)
        {
            return !Cache.TryGetValue(faction, out var state) || state == null || state.Icon == null;
        }

        private static void ScoreSpriteForMissingFaction(ImpactFaction faction, string[] tokens, string[] exactNames,
            List<SpriteCandidate> destination, Sprite sprite)
        {
            if (!IsFactionIconMissing(faction))
                return;

            var score = ScoreFactionAsset(tokens, exactNames, sprite.name, sprite.texture.name,
                sprite.rect.width, sprite.rect.height);
            if (score >= MinimumFactionScore)
                InsertSpriteCandidate(destination, sprite, score);
        }

        private static void ScoreTextureForMissingFaction(ImpactFaction faction, string[] tokens, string[] exactNames,
            List<TextureCandidate> destination, Texture2D texture)
        {
            if (!IsFactionIconMissing(faction))
                return;

            var score = ScoreFactionAsset(tokens, exactNames, texture.name, string.Empty,
                texture.width, texture.height);
            if (score >= MinimumFactionScore)
                InsertTextureCandidate(destination, texture, score);
        }

        private static void TryResolveSpriteCandidate(ImpactFaction faction, SpriteCandidate candidate)
        {
            if (!IsFactionIconMissing(faction) || candidate.Sprite == null || candidate.Sprite.texture == null)
                return;

            Texture2D mask = null;
            try
            {
                Rect rect;
                try { rect = candidate.Sprite.textureRect; }
                catch { rect = candidate.Sprite.rect; }
                mask = IconAssetTools.BuildMonochromeMask(candidate.Sprite.texture, rect);
            }
            catch { }

            if (!TryAcceptFactionMask(faction, mask,
                "Sprite '" + candidate.Sprite.name + "' / Texture '" + candidate.Sprite.texture.name + "'",
                candidate.Score, out var accepted))
                return;

            if (!Cache.TryGetValue(faction, out var state) || state == null)
            {
                state = new CacheState();
                Cache[faction] = state;
            }
            state.Icon = accepted;
            state.LoggedFailure = false;
        }

        private static void TryResolveTextureCandidate(ImpactFaction faction, TextureCandidate candidate)
        {
            if (!IsFactionIconMissing(faction) || candidate.Texture == null)
                return;

            Texture2D mask = null;
            try
            {
                mask = IconAssetTools.BuildMonochromeMask(candidate.Texture,
                    new Rect(0f, 0f, candidate.Texture.width, candidate.Texture.height));
            }
            catch { }

            if (!TryAcceptFactionMask(faction, mask, "Texture '" + candidate.Texture.name + "'",
                candidate.Score, out var accepted))
                return;

            if (!Cache.TryGetValue(faction, out var state) || state == null)
            {
                state = new CacheState();
                Cache[faction] = state;
            }
            state.Icon = accepted;
            state.LoggedFailure = false;
        }

        private static bool TryAcceptFactionMask(ImpactFaction faction, Texture2D mask,
            string source, int score, out Texture2D accepted)
        {
            accepted = null;
            if (mask == null)
                return false;

            if (!IsLikelyFactionMask(mask))
            {
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Rejected " + FactionLabel(faction) + " faction candidate " + source +
                                 " after shape audit (score " + score + ").");
                try { UnityEngine.Object.Destroy(mask); } catch { }
                return false;
            }

            mask.name = "ImpactCue_EFT_" + FactionLabel(faction) + "_Mark";
            try { mask.Apply(false, true); } catch { }

            if (Plugin.IsDebugLoggingEnabled)
                Plugin.Debug("Resolved " + FactionLabel(faction) + " faction mark from " + source +
                             " (score " + score + ").");

            accepted = mask;
            return true;
        }

        private static void InsertSpriteCandidate(List<SpriteCandidate> list, Sprite sprite, int score)
        {
            var index = 0;
            while (index < list.Count && list[index].Score >= score)
                index++;

            list.Insert(index, new SpriteCandidate { Sprite = sprite, Score = score });
            if (list.Count > CandidatePoolSize)
                list.RemoveAt(list.Count - 1);
        }

        private static void InsertTextureCandidate(List<TextureCandidate> list, Texture2D texture, int score)
        {
            var index = 0;
            while (index < list.Count && list[index].Score >= score)
                index++;

            list.Insert(index, new TextureCandidate { Texture = texture, Score = score });
            if (list.Count > CandidatePoolSize)
                list.RemoveAt(list.Count - 1);
        }

        private static int ScoreFactionAsset(string[] tokens, string[] exactNames,
            string primaryName, string secondaryName, float width, float height)
        {
            var primary = primaryName ?? string.Empty;
            var secondary = secondaryName ?? string.Empty;

            var containsToken = false;
            for (var i = 0; i < tokens.Length; i++)
            {
                var token = tokens[i];
                if ((!string.IsNullOrEmpty(primary) &&
                     primary.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (!string.IsNullOrEmpty(secondary) &&
                     secondary.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    containsToken = true;
                    break;
                }
            }

            if (!containsToken)
                return int.MinValue;

            var normalizedPrimary = NormalizeAssetName(primary);
            var normalizedSecondary = NormalizeAssetName(secondary);
            var score = 100;

            if (exactNames != null)
            {
                for (var i = 0; i < exactNames.Length; i++)
                {
                    var exact = NormalizeAssetName(exactNames[i]);
                    if (string.IsNullOrEmpty(exact))
                        continue;

                    if (normalizedPrimary == exact || normalizedSecondary == exact)
                    {
                        score += 220;
                        break;
                    }
                }
            }

            if (ContainsEither(primary, secondary, "logo")) score += 110;
            if (ContainsEither(primary, secondary, "emblem")) score += 110;
            if (ContainsEither(primary, secondary, "insignia")) score += 95;
            if (ContainsEither(primary, secondary, "faction")) score += 70;
            if (ContainsEither(primary, secondary, "badge")) score += 65;
            if (ContainsEither(primary, secondary, "symbol")) score += 55;
            if (ContainsEither(primary, secondary, "side")) score += 40;
            if (ContainsEither(primary, secondary, "icon")) score += 35;

            if (ContainsEither(primary, secondary, "patch")) score -= 90;
            if (ContainsEither(primary, secondary, "armband")) score -= 90;

            for (var i = 0; i < FactionAssetPenalties.Length; i++)
            {
                if (ContainsEither(primary, secondary, FactionAssetPenalties[i]))
                    score -= 145;
            }

            if (width < 12f || height < 12f)
                return int.MinValue;

            if (width >= 32f && height >= 32f) score += 8;
            if (width >= 64f && height >= 64f) score += 8;
            if (width >= 128f && height >= 128f) score += 6;

            var min = Math.Max(1f, Math.Min(width, height));
            var max = Math.Max(width, height);
            var aspect = max / min;
            if (aspect <= 1.85f) score += 14;
            else if (aspect > 4.0f) score -= 100;

            return score;
        }

        private static bool ContainsEither(string primary, string secondary, string token)
        {
            return (!string.IsNullOrEmpty(primary) &&
                    primary.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) ||
                   (!string.IsNullOrEmpty(secondary) &&
                    secondary.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string NormalizeAssetName(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            var buffer = new char[value.Length];
            var count = 0;
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                if (char.IsLetterOrDigit(c))
                    buffer[count++] = char.ToLowerInvariant(c);
            }

            return new string(buffer, 0, count);
        }

        private static bool IsLikelyFactionMask(Texture2D texture)
        {
            if (texture == null || texture.width < 8 || texture.height < 8)
                return false;

            var aspect = texture.width / (float)Math.Max(1, texture.height);
            if (aspect < 0.25f || aspect > 4.0f)
                return false;

            try
            {
                var pixels = texture.GetPixels32();
                if (pixels == null || pixels.Length == 0)
                    return false;

                var active = 0;
                var edgeActive = 0;
                var edgeSamples = 0;
                var step = Math.Max(1, pixels.Length / 4096);
                for (var i = 0; i < pixels.Length; i += step)
                {
                    var a = pixels[i].a;
                    if (a > 24)
                        active++;

                    var px = i % texture.width;
                    var py = i / texture.width;
                    if (px <= 1 || py <= 1 || px >= texture.width - 2 || py >= texture.height - 2)
                    {
                        edgeSamples++;
                        if (a > 24)
                            edgeActive++;
                    }
                }

                var sampled = (pixels.Length + step - 1) / step;
                if (sampled <= 0)
                    return false;

                var coverage = active / (float)sampled;
                if (coverage < 0.008f || coverage > 0.86f)
                    return false;

                if (edgeSamples > 0 && edgeActive / (float)edgeSamples > 0.80f && coverage > 0.45f)
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

    }
}
