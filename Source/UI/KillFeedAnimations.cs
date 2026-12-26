using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static readonly string[] FeedAsciiCharacterCache = new string[128];
        private static readonly Dictionary<char, string> FeedUnicodeCharacterCache = new Dictionary<char, string>();
        private static readonly Dictionary<string, string[]> FeedVisibleTextCache = new Dictionary<string, string[]>(StringComparer.Ordinal);

        private readonly struct FeedScrambleCacheKey : IEquatable<FeedScrambleCacheKey>
        {
            internal readonly string Text;
            internal readonly int Salt;

            internal FeedScrambleCacheKey(string text, int salt)
            {
                Text = text;
                Salt = salt;
            }

            public bool Equals(FeedScrambleCacheKey other)
            {
                return Salt == other.Salt && string.Equals(Text, other.Text, StringComparison.Ordinal);
            }

            public override bool Equals(object obj)
            {
                return obj is FeedScrambleCacheKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((Text != null ? Text.GetHashCode() : 0) * 397) ^ Salt;
                }
            }
        }

        private sealed class FeedScrambleCacheEntry
        {
            internal readonly char[] Buffer;
            internal int Frame = int.MinValue;
            internal int ResolvedCount = -1;
            internal string Result;

            internal FeedScrambleCacheEntry(string text)
            {
                Buffer = text.ToCharArray();
            }
        }

        private static readonly Dictionary<FeedScrambleCacheKey, FeedScrambleCacheEntry> FeedScrambleCache =
            new Dictionary<FeedScrambleCacheKey, FeedScrambleCacheEntry>();
        private static readonly float[] FeedNameAsciiWidthCache = new float[128];
        private static readonly float[] FeedDistanceAsciiWidthCache = new float[128];
        private static Font _feedNameWidthCacheFont;
        private static Font _feedDistanceWidthCacheFont;
        private static int _feedNameWidthCacheFontSize = -1;
        private static int _feedDistanceWidthCacheFontSize = -1;
        private const int MaxFeedVisibleTextCacheEntries = 256;
        private const int MaxFeedUnicodeCharacterCacheEntries = 256;
        private const int MaxFeedScrambleCacheEntries = 128;

        private static string GetFeedCharacterText(char value)
        {
            var code = (int)value;
            if (code >= 0 && code < FeedAsciiCharacterCache.Length)
            {
                var cached = FeedAsciiCharacterCache[code];
                if (cached == null)
                {
                    cached = value.ToString();
                    FeedAsciiCharacterCache[code] = cached;
                }
                return cached;
            }

            if (FeedUnicodeCharacterCache.TryGetValue(value, out var unicodeCached))
                return unicodeCached;

            if (FeedUnicodeCharacterCache.Count >= MaxFeedUnicodeCharacterCacheEntries)
                FeedUnicodeCharacterCache.Clear();

            unicodeCached = value.ToString();
            FeedUnicodeCharacterCache[value] = unicodeCached;
            return unicodeCached;
        }
        private static VictimHighlightState GetVictimHighlight(float age)
        {
            var state = new VictimHighlightState
            {
                AlphaMultiplier = 1f,
                FlashAmount = 0f,
                BracketAlpha = 0f
            };

            if (Plugin.VictimHighlight.Value == VictimHighlightStyle.None)
                return state;

            var speed = Mathf.Clamp(Plugin.FeedAnimationSpeed.Value, 0.50f, 2.00f);
            var scaledAge = age * speed;
            const float start = 0.12f;
            var duration = Math.Max(0.05f, Plugin.VictimHighlightDuration.Value);
            if (scaledAge < start || scaledAge >= start + duration)
                return state;

            var phase = Mathf.Clamp01((scaledAge - start) / duration);
            var strength = Mathf.Clamp01(Plugin.VictimPulseStrength.Value);

            switch (Plugin.VictimHighlight.Value)
            {
                case VictimHighlightStyle.Pulse:
                    state.AlphaMultiplier = GetVictimPulse(scaledAge, start, duration);
                    break;

                case VictimHighlightStyle.Flash:
                    state.FlashAmount = strength * (1f - Smooth01(phase));
                    break;

                case VictimHighlightStyle.Flicker:
                {
                    var step = Mathf.FloorToInt((scaledAge - start) * Mathf.Clamp(Plugin.VictimFlickerSpeed.Value, 4f, 30f));
                    var lit = ((step * 37 + 11) % 7) >= 3;
                    state.AlphaMultiplier = lit ? 1f : Mathf.Clamp01(1f - strength * 0.94f);
                    break;
                }

                case VictimHighlightStyle.BracketBlink:
                {
                    var count = Mathf.Clamp(Plugin.VictimPulseCount.Value, 1, 6);
                    var oscillation = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * count));
                    state.BracketAlpha = Mathf.Clamp01(strength * Mathf.Pow(oscillation, 0.28f));
                    break;
                }
            }

            return state;
        }

        private static float GetVictimPulse(float age, float pulseStart, float pulseDuration)
        {
            var strength = Mathf.Clamp01(Plugin.VictimPulseStrength.Value);
            if (strength <= 0.001f || age < pulseStart || age >= pulseStart + pulseDuration)
                return 1f;

            var phase = Mathf.Clamp01((age - pulseStart) / pulseDuration);
            var count = Mathf.Clamp(Plugin.VictimPulseCount.Value, 1, 6);
            var oscillation = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * count));
            var strobe = Mathf.Pow(oscillation, 0.28f);
            var effectiveStrength = Mathf.Clamp01(strength * 1.80f);
            var envelope = 1f - 0.10f * phase;
            return Mathf.Clamp01(1f - effectiveStrength * envelope * strobe);
        }

        private enum FeedCharacterMotionMode
        {
            Typewriter,
            SlideType,
            MechanicalTick,
            KeyboardBurst,
            ProjectileType,
            DirectionalSplit,
            CharacterCascade
        }

        private static bool IsKillFeedTextAnimationPreset(KillFeedAnimationPreset preset)
        {
            switch (preset)
            {
                case KillFeedAnimationPreset.Typewriter:
                case KillFeedAnimationPreset.PulseKeys:
                case KillFeedAnimationPreset.WordRelay:
                case KillFeedAnimationPreset.CaretTrack:
                case KillFeedAnimationPreset.QuickRewrite:
                case KillFeedAnimationPreset.SlideType:
                case KillFeedAnimationPreset.DigitalScan:
                case KillFeedAnimationPreset.SegmentPop:
                case KillFeedAnimationPreset.MechanicalTick:
                case KillFeedAnimationPreset.KeyboardBurst:
                case KillFeedAnimationPreset.ProjectileType:
                case KillFeedAnimationPreset.ScrambleResolve:
                case KillFeedAnimationPreset.DirectionalSplit:
                case KillFeedAnimationPreset.CharacterCascade:
                case KillFeedAnimationPreset.ImpactStamp:
                    return true;
                default:
                    return false;
            }
        }

        private static float GetFeedTextAnimationLocalAge(float age, int segmentIndex)
        {
            var speed = Plugin.FeedAnimationSpeed != null
                ? Mathf.Clamp(Plugin.FeedAnimationSpeed.Value, 0.50f, 2.00f)
                : 1f;
            var stagger = Plugin.FeedTextElementStagger != null
                ? Mathf.Clamp(Plugin.FeedTextElementStagger.Value, 0f, 0.20f)
                : 0.055f;
            return age * speed - Math.Max(0, segmentIndex) * stagger;
        }

        private static float GetFeedTextCharacterInterval()
        {
            return Plugin.FeedTextCharacterInterval != null
                ? Mathf.Clamp(Plugin.FeedTextCharacterInterval.Value, 0.008f, 0.080f)
                : 0.024f;
        }

        private static float GetFeedTextCharacterInterval(string text)
        {
            var baseInterval = GetFeedTextCharacterInterval();
            var length = string.IsNullOrEmpty(text) ? 0 : text.Length;
            if (length <= 8)
                return baseInterval;

            const float maxRevealWindow = 0.34f;
            var dynamicInterval = maxRevealWindow / Math.Max(1, length - 1);
            return Mathf.Clamp(Math.Min(baseInterval, dynamicInterval), 0.008f, baseInterval);
        }

        private static float GetFeedTextSlideDistance(float scale)
        {
            var distance = Plugin.FeedTextSlideDistance != null
                ? Mathf.Clamp(Plugin.FeedTextSlideDistance.Value, 0f, 140f)
                : 34f;
            return distance * scale;
        }

        private static int GetRevealedCharacterCount(string text, float localAge, float interval)
        {
            if (string.IsNullOrEmpty(text) || localAge < 0f)
                return 0;
            if (interval <= 0.0001f)
                return text.Length;
            return Mathf.Clamp(Mathf.FloorToInt(localAge / interval) + 1, 0, text.Length);
        }

        private static string GetVisibleText(string text, int count)
        {
            if (string.IsNullOrEmpty(text) || count <= 0)
                return string.Empty;
            if (count >= text.Length)
                return text;

            if (!FeedVisibleTextCache.TryGetValue(text, out var prefixes))
            {
                if (FeedVisibleTextCache.Count >= MaxFeedVisibleTextCacheEntries)
                    FeedVisibleTextCache.Clear();

                prefixes = new string[text.Length + 1];
                prefixes[0] = string.Empty;
                prefixes[text.Length] = text;
                FeedVisibleTextCache[text] = prefixes;
            }

            var cached = prefixes[count];
            if (cached == null)
            {
                cached = text.Substring(0, count);
                prefixes[count] = cached;
            }
            return cached;
        }

        private static float GetFeedCharacterWidth(GUIStyle style, string character, char value)
        {
            var code = (int)value;
            if (code < 0 || code >= 128)
                return Math.Max(1f, MeasureText(style, character).x);

            if (ReferenceEquals(style, _feedNameStyle))
            {
                if (!ReferenceEquals(_feedNameWidthCacheFont, style.font) || _feedNameWidthCacheFontSize != style.fontSize)
                {
                    _feedNameWidthCacheFont = style.font;
                    _feedNameWidthCacheFontSize = style.fontSize;
                    Array.Clear(FeedNameAsciiWidthCache, 0, FeedNameAsciiWidthCache.Length);
                }

                var width = FeedNameAsciiWidthCache[code];
                if (width <= 0f)
                {
                    width = Math.Max(1f, MeasureText(style, character).x);
                    FeedNameAsciiWidthCache[code] = width;
                }
                return width;
            }

            if (ReferenceEquals(style, _feedDistanceStyle))
            {
                if (!ReferenceEquals(_feedDistanceWidthCacheFont, style.font) || _feedDistanceWidthCacheFontSize != style.fontSize)
                {
                    _feedDistanceWidthCacheFont = style.font;
                    _feedDistanceWidthCacheFontSize = style.fontSize;
                    Array.Clear(FeedDistanceAsciiWidthCache, 0, FeedDistanceAsciiWidthCache.Length);
                }

                var width = FeedDistanceAsciiWidthCache[code];
                if (width <= 0f)
                {
                    width = Math.Max(1f, MeasureText(style, character).x);
                    FeedDistanceAsciiWidthCache[code] = width;
                }
                return width;
            }

            return Math.Max(1f, MeasureText(style, character).x);
        }

        private static float GetFeedTextBaseX(Rect rect, string text, GUIStyle style)
        {
            var width = MeasureText(style, text).x;
            switch (style.alignment)
            {
                case TextAnchor.UpperRight:
                case TextAnchor.MiddleRight:
                case TextAnchor.LowerRight:
                    return rect.xMax - width;
                case TextAnchor.UpperCenter:
                case TextAnchor.MiddleCenter:
                case TextAnchor.LowerCenter:
                    return rect.center.x - width * 0.5f;
                default:
                    return rect.x;
            }
        }

        private static float GetDirectionalSign(int segmentIndex)
        {
            return segmentIndex >= 2 ? 1f : -1f;
        }

        private static float DrawFeedPerCharacterMotion(Rect rect, string text, GUIStyle style, Color color,
            float alpha, float shadowDistance, float localAge, float interval, int segmentIndex, float scale,
            FeedCharacterMotionMode mode)
        {
            if (string.IsNullOrEmpty(text) || localAge < 0f)
                return 0f;

            float settleDuration;
            switch (mode)
            {
                case FeedCharacterMotionMode.ProjectileType: settleDuration = 0.095f; break;
                case FeedCharacterMotionMode.DirectionalSplit: settleDuration = 0.105f; break;
                case FeedCharacterMotionMode.CharacterCascade: settleDuration = 0.095f; break;
                case FeedCharacterMotionMode.MechanicalTick: settleDuration = 0.070f; break;
                case FeedCharacterMotionMode.KeyboardBurst: settleDuration = 0.060f; break;
                default: settleDuration = 0.080f; break;
            }

            var lastIndex = Math.Max(0, text.Length - 1);
            var lastStart = mode == FeedCharacterMotionMode.KeyboardBurst
                ? (lastIndex / 3) * Math.Max(interval * 2.35f, 0.030f) + (lastIndex % 3) * Math.Max(0.004f, interval * 0.42f)
                : lastIndex * interval;
            if (localAge >= lastStart + settleDuration)
            {
                DrawLabelWithShadow(rect, text, style, color, alpha, shadowDistance);
                return 1f;
            }

            var baseX = GetFeedTextBaseX(rect, text, style);
            var cursorX = 0f;
            var revealed = 0;
            var slideDistance = GetFeedTextSlideDistance(scale);
            var originalAlignment = style.alignment;
            style.alignment = TextAnchor.MiddleLeft;
            var keyboardBurst = Math.Max(interval * 2.35f, 0.030f);
            var keyboardSubStep = Math.Max(0.004f, interval * 0.42f);
            var directionalSign = GetDirectionalSign(segmentIndex);
            var duration = settleDuration;

            try
            {
                for (var i = 0; i < text.Length; i++)
                {
                    var characterValue = text[i];
                    var character = GetFeedCharacterText(characterValue);
                    var charWidth = GetFeedCharacterWidth(style, character, characterValue);

                    float startTime;
                    if (mode == FeedCharacterMotionMode.KeyboardBurst)
                    {
                        startTime = (i / 3) * keyboardBurst + (i % 3) * keyboardSubStep;
                    }
                    else
                    {
                        startTime = i * interval;
                    }

                var charAge = localAge - startTime;
                if (charAge < 0f)
                {
                    cursorX += charWidth;
                    continue;
                }

                revealed++;

                var progress = Mathf.Clamp01(charAge / duration);
                var eased = EaseOutCubic(progress);
                var charAlpha = Smooth01(Mathf.Clamp01(progress * 1.35f));
                var offsetX = 0f;
                var offsetY = 0f;
                var charScale = 1f;

                switch (mode)
                {
                    case FeedCharacterMotionMode.Typewriter:
                        offsetX = Mathf.Lerp(-4.0f * scale, 0f, eased);
                        offsetY = Mathf.Lerp(1.2f * scale, 0f, eased);
                        break;

                    case FeedCharacterMotionMode.SlideType:
                        offsetX = Mathf.Lerp(-Math.Min(slideDistance * 0.48f, 18f * scale), 0f, eased);
                        break;

                    case FeedCharacterMotionMode.MechanicalTick:
                        offsetY = Mathf.Lerp(-3.0f * scale, 0f, Mathf.Clamp01(EaseOutBack(progress)));
                        charScale = Mathf.Lerp(1.055f, 1f, eased);
                        break;

                    case FeedCharacterMotionMode.KeyboardBurst:
                    {
                        offsetX = Mathf.Lerp(-7f * scale, 0f, eased);
                        var tick = Mathf.FloorToInt(Math.Max(0f, charAge) / 0.012f);
                        var seed = (i * 31 + tick * 17 + segmentIndex * 13) % 7;
                        var jitterEnvelope = 1f - Smooth01(progress);
                        offsetX += (seed - 3) * 0.26f * scale * jitterEnvelope;
                        offsetY = (((seed * 3 + i) % 5) - 2) * 0.16f * scale * jitterEnvelope;
                        charScale = Mathf.Lerp(1.045f, 1f, eased);
                        break;
                    }

                    case FeedCharacterMotionMode.ProjectileType:
                        offsetX = Mathf.Lerp(-slideDistance, 0f, eased);
                        charScale = Mathf.Lerp(1.10f, 1f, Mathf.Clamp01(EaseOutBack(progress)));
                        break;

                    case FeedCharacterMotionMode.DirectionalSplit:
                        offsetX = Mathf.Lerp(directionalSign * slideDistance * 0.72f, 0f, eased);
                        charScale = Mathf.Lerp(1.045f, 1f, eased);
                        break;

                    case FeedCharacterMotionMode.CharacterCascade:
                    {
                        var wave = 0.80f + 0.20f * Mathf.Sin(i * 0.85f);
                        offsetY = Mathf.Lerp(-8f * scale * wave, 0f, eased);
                        offsetX = Mathf.Lerp(-2.0f * scale, 0f, eased);
                        charScale = Mathf.Lerp(1.04f, 1f, eased);
                        break;
                    }
                }

                if (!char.IsWhiteSpace(text[i]))
                {
                    var charRect = new Rect(baseX + cursorX + offsetX, rect.y + offsetY,
                        charWidth + 3f * scale, rect.height);
                    var previousMatrix = GUI.matrix;
                    try
                    {
                        if (Math.Abs(charScale - 1f) > 0.001f)
                        {
                            GUIUtility.ScaleAroundPivot(new Vector2(charScale, charScale),
                                new Vector2(charRect.center.x, charRect.center.y));
                        }
                        DrawLabelWithShadow(charRect, character, style, color, alpha * charAlpha, shadowDistance);
                    }
                    finally
                    {
                        GUI.matrix = previousMatrix;
                    }
                }

                    cursorX += charWidth;
                }
            }
            finally
            {
                style.alignment = originalAlignment;
            }

            return text.Length > 0 ? Mathf.Clamp01(revealed / (float)text.Length) : 1f;
        }

        private static float GetNaturalKeyDelay(string text, int index, float baseInterval, int salt)
        {
            if (string.IsNullOrEmpty(text) || index < 0 || index >= text.Length)
                return baseInterval;

            var character = text[index];
            var hash = Math.Abs((index + 1) * 73 + character * 17 + salt * 31);
            var jitter = 0.78f + (hash % 43) / 100f;
            if (char.IsWhiteSpace(character))
                jitter *= 0.58f;
            else if (character == '.' || character == ',' || character == ':' || character == ';' || character == '!' || character == '?')
                jitter *= 1.32f;

            return Mathf.Clamp(baseInterval * jitter, 0.006f, 0.090f);
        }

        private static int GetNaturalRevealedCharacterCount(string text, float localAge, float baseInterval, int salt)
        {
            if (string.IsNullOrEmpty(text) || localAge < 0f)
                return 0;

            var elapsed = 0f;
            var count = 0;
            for (var i = 0; i < text.Length; i++)
            {
                if (localAge + 0.0001f < elapsed)
                    break;

                count = i + 1;
                elapsed += GetNaturalKeyDelay(text, i, baseInterval, salt);
            }

            return Mathf.Clamp(count, 0, text.Length);
        }

        private static int GetWordRelayVisibleCount(string text, float localAge, float baseInterval)
        {
            if (string.IsNullOrEmpty(text) || localAge < 0f)
                return 0;

            var wordCount = 0;
            var insideWord = false;
            for (var i = 0; i < text.Length; i++)
            {
                if (!char.IsWhiteSpace(text[i]))
                {
                    if (!insideWord)
                    {
                        wordCount++;
                        insideWord = true;
                    }
                }
                else
                {
                    insideWord = false;
                }
            }

            var step = Mathf.Clamp(Math.Max(0.045f, baseInterval * 2.35f), 0.045f, 0.100f);
            if (wordCount <= 1)
            {
                var chunks = Mathf.Clamp(Mathf.CeilToInt(text.Length / 4f), 1, 4);
                var stage = Mathf.Clamp(Mathf.FloorToInt(localAge / step) + 1, 0, chunks);
                if (stage >= chunks)
                    return text.Length;
                return Mathf.Clamp(Mathf.CeilToInt(text.Length * (stage / (float)chunks)), 0, text.Length);
            }

            var targetWord = Mathf.Clamp(Mathf.FloorToInt(localAge / step) + 1, 0, wordCount);
            if (targetWord >= wordCount)
                return text.Length;

            var seenWords = 0;
            insideWord = false;
            for (var i = 0; i < text.Length; i++)
            {
                if (!char.IsWhiteSpace(text[i]))
                {
                    if (!insideWord)
                    {
                        seenWords++;
                        insideWord = true;
                    }
                }
                else if (insideWord)
                {
                    insideWord = false;
                    if (seenWords >= targetWord)
                        return i + 1;
                }
            }

            return text.Length;
        }

        private static int GetQuickRewriteVisibleCount(string text, float localAge, float baseInterval)
        {
            if (string.IsNullOrEmpty(text) || localAge < 0f)
                return 0;
            if (text.Length <= 2)
                return GetRevealedCharacterCount(text, localAge, baseInterval);

            var pivot = Mathf.Clamp(Mathf.CeilToInt(text.Length * 0.62f), 2, text.Length - 1);
            var eraseCount = Mathf.Clamp(Math.Min(2, pivot - 1), 1, 2);
            var initialInterval = Mathf.Clamp(baseInterval * 0.72f, 0.006f, 0.040f);
            var initialDuration = Math.Max(0f, (pivot - 1) * initialInterval);
            if (localAge <= initialDuration)
                return Mathf.Clamp(Mathf.FloorToInt(localAge / initialInterval) + 1, 0, pivot);

            const float pause = 0.026f;
            if (localAge < initialDuration + pause)
                return pivot;

            var deleteInterval = Mathf.Clamp(baseInterval * 0.48f, 0.008f, 0.025f);
            var deleteAge = localAge - initialDuration - pause;
            var deleteDuration = eraseCount * deleteInterval;
            if (deleteAge < deleteDuration)
            {
                var removed = Mathf.Clamp(Mathf.FloorToInt(deleteAge / deleteInterval) + 1, 0, eraseCount);
                return Mathf.Clamp(pivot - removed, 0, text.Length);
            }

            var restartCount = pivot - eraseCount;
            var retypeInterval = Mathf.Clamp(baseInterval * 0.58f, 0.006f, 0.030f);
            var retypeAge = deleteAge - deleteDuration;
            var added = Mathf.FloorToInt(retypeAge / retypeInterval) + 1;
            return Mathf.Clamp(restartCount + added, 0, text.Length);
        }

        private static void DrawFeedCaret(Rect rect, string fullText, string visibleText, GUIStyle style, Color color,
            float alpha, float shadowDistance, float localAge, float scale, bool forceVisible)
        {
            if (string.IsNullOrEmpty(fullText))
                return;

            var blinkVisible = forceVisible || ((Mathf.FloorToInt(localAge / 0.115f) & 1) == 0);
            if (!blinkVisible)
                return;

            var baseX = GetFeedTextBaseX(rect, fullText, style);
            var visibleWidth = string.IsNullOrEmpty(visibleText) ? 0f : MeasureText(style, visibleText).x;
            var cursorHeight = Math.Max(6f * scale, rect.height * 0.48f);
            var cursorWidth = Math.Max(1f, scale);
            var cursorX = baseX + visibleWidth + 1.5f * scale;
            var cursorY = rect.center.y - cursorHeight * 0.5f;
            DrawSolid(new Rect(cursorX, cursorY, cursorWidth, cursorHeight), WithAlpha(color, alpha));
        }

        private static char GetScrambleCharacter(char original, int index, int frame, int salt)
        {
            if (char.IsWhiteSpace(original) || !char.IsLetterOrDigit(original))
                return original;

            const string pool = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789#%+-";
            var value = Math.Abs(index * 37 + frame * 17 + salt * 13 + original * 7);
            return pool[value % pool.Length];
        }

        private static string BuildScrambledText(string text, int resolvedCount, int frame, int salt)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            if (resolvedCount >= text.Length)
                return text;

            var key = new FeedScrambleCacheKey(text, salt);
            if (!FeedScrambleCache.TryGetValue(key, out var cache))
            {
                if (FeedScrambleCache.Count >= MaxFeedScrambleCacheEntries)
                    FeedScrambleCache.Clear();

                cache = new FeedScrambleCacheEntry(text);
                FeedScrambleCache[key] = cache;
            }

            resolvedCount = Mathf.Clamp(resolvedCount, 0, text.Length);
            if (cache.Frame == frame && cache.ResolvedCount == resolvedCount && cache.Result != null)
                return cache.Result;

            for (var i = 0; i < cache.Buffer.Length; i++)
            {
                var original = text[i];
                cache.Buffer[i] = i < resolvedCount
                    ? original
                    : GetScrambleCharacter(original, i, frame, salt);
            }

            cache.Frame = frame;
            cache.ResolvedCount = resolvedCount;
            cache.Result = new string(cache.Buffer);
            return cache.Result;
        }

        private static float DrawFeedAnimatedText(Rect rect, string text, GUIStyle style, Color color,
            float alpha, float shadowDistance, float age, int segmentIndex, float scale, bool disableAnimation)
        {
            if (string.IsNullOrEmpty(text))
                return 1f;

            var preset = Plugin.FeedAnimationPreset != null
                ? Plugin.FeedAnimationPreset.Value
                : KillFeedAnimationPreset.Clean;

            if (disableAnimation || !IsKillFeedTextAnimationPreset(preset))
            {
                DrawLabelWithShadow(rect, text, style, color, alpha, shadowDistance);
                return 1f;
            }

            var localAge = GetFeedTextAnimationLocalAge(age, segmentIndex);
            if (localAge < 0f)
                return 0f;

            var interval = GetFeedTextCharacterInterval(text);

            switch (preset)
            {
                case KillFeedAnimationPreset.Typewriter:
                    return DrawFeedPerCharacterMotion(rect, text, style, color, alpha, shadowDistance,
                        localAge, interval, segmentIndex, scale, FeedCharacterMotionMode.Typewriter);

                case KillFeedAnimationPreset.PulseKeys:
                {
                    var count = GetNaturalRevealedCharacterCount(text, localAge, interval, segmentIndex + text.Length);
                    var visible = GetVisibleText(text, count);
                    if (!string.IsNullOrEmpty(visible))
                        DrawLabelWithShadow(rect, visible, style, color, alpha, shadowDistance);
                    return text.Length > 0 ? count / (float)text.Length : 1f;
                }

                case KillFeedAnimationPreset.WordRelay:
                {
                    var count = GetWordRelayVisibleCount(text, localAge, interval);
                    var visible = GetVisibleText(text, count);
                    if (!string.IsNullOrEmpty(visible))
                        DrawLabelWithShadow(rect, visible, style, color, alpha, shadowDistance);
                    return text.Length > 0 ? count / (float)text.Length : 1f;
                }

                case KillFeedAnimationPreset.CaretTrack:
                {
                    var count = GetRevealedCharacterCount(text, localAge, interval);
                    var visible = GetVisibleText(text, count);
                    if (!string.IsNullOrEmpty(visible))
                        DrawLabelWithShadow(rect, visible, style, color, alpha, shadowDistance);

                    var revealEnd = Math.Max(0f, (text.Length - 1) * interval);
                    var caretLinger = 0.16f;
                    if (localAge <= revealEnd + caretLinger)
                        DrawFeedCaret(rect, text, visible, style, color, alpha, shadowDistance, localAge, scale, count < text.Length);

                    return text.Length > 0 ? count / (float)text.Length : 1f;
                }

                case KillFeedAnimationPreset.QuickRewrite:
                {
                    var count = GetQuickRewriteVisibleCount(text, localAge, interval);
                    var visible = GetVisibleText(text, count);
                    if (!string.IsNullOrEmpty(visible))
                        DrawLabelWithShadow(rect, visible, style, color, alpha, shadowDistance);
                    return text.Length > 0 ? count / (float)text.Length : 1f;
                }

                case KillFeedAnimationPreset.SlideType:
                    return DrawFeedPerCharacterMotion(rect, text, style, color, alpha, shadowDistance,
                        localAge, interval, segmentIndex, scale, FeedCharacterMotionMode.SlideType);

                case KillFeedAnimationPreset.DigitalScan:
                {
                    var duration = Math.Max(0.14f, Math.Min(0.34f, text.Length * interval * 0.72f));
                    var progress = Smooth01(Mathf.Clamp01(localAge / duration));
                    var count = Mathf.Clamp(Mathf.CeilToInt(text.Length * progress), 0, text.Length);
                    var visible = GetVisibleText(text, count);

                    var ghostColor = WithAlpha(color, alpha * 0.10f);
                    DrawLabelWithShadow(rect, text, style, ghostColor, alpha * 0.10f, shadowDistance * 0.5f);
                    if (!string.IsNullOrEmpty(visible))
                        DrawLabelWithShadow(rect, visible, style, color, alpha, shadowDistance);

                    if (count > 0 && count < text.Length)
                    {
                        var baseX = GetFeedTextBaseX(rect, text, style);
                        var cursorX = baseX + MeasureText(style, visible).x + 1.5f * scale;
                        var cursorHeight = Math.Max(5f * scale, rect.height * 0.42f);
                        var cursorY = rect.center.y - cursorHeight * 0.5f;
                        var pulse = 0.42f + 0.58f * Mathf.Abs(Mathf.Sin(localAge * 30f));
                        DrawSolid(new Rect(cursorX, cursorY, Math.Max(1f, scale), cursorHeight),
                            WithAlpha(color, alpha * pulse));
                    }

                    return progress;
                }

                case KillFeedAnimationPreset.SegmentPop:
                {
                    var progress = Mathf.Clamp01(localAge / 0.145f);
                    var eased = EaseOutBack(progress);
                    var localScale = Mathf.Lerp(1.10f, 1f, Mathf.Clamp01(eased));
                    var offsetY = Mathf.Lerp(4.0f * scale, 0f, EaseOutCubic(progress));
                    var animatedRect = new Rect(rect.x, rect.y + offsetY, rect.width, rect.height);

                    var previousMatrix = GUI.matrix;
                    try
                    {
                        GUIUtility.ScaleAroundPivot(new Vector2(localScale, localScale), animatedRect.center);
                        DrawLabelWithShadow(animatedRect, text, style, color,
                            alpha * Smooth01(progress), shadowDistance);
                    }
                    finally
                    {
                        GUI.matrix = previousMatrix;
                    }

                    return Smooth01(progress);
                }

                case KillFeedAnimationPreset.MechanicalTick:
                    return DrawFeedPerCharacterMotion(rect, text, style, color, alpha, shadowDistance,
                        localAge, interval, segmentIndex, scale, FeedCharacterMotionMode.MechanicalTick);

                case KillFeedAnimationPreset.KeyboardBurst:
                    return DrawFeedPerCharacterMotion(rect, text, style, color, alpha, shadowDistance,
                        localAge, interval, segmentIndex, scale, FeedCharacterMotionMode.KeyboardBurst);

                case KillFeedAnimationPreset.ProjectileType:
                    return DrawFeedPerCharacterMotion(rect, text, style, color, alpha, shadowDistance,
                        localAge, interval, segmentIndex, scale, FeedCharacterMotionMode.ProjectileType);

                case KillFeedAnimationPreset.DirectionalSplit:
                    return DrawFeedPerCharacterMotion(rect, text, style, color, alpha, shadowDistance,
                        localAge, interval, segmentIndex, scale, FeedCharacterMotionMode.DirectionalSplit);

                case KillFeedAnimationPreset.CharacterCascade:
                    return DrawFeedPerCharacterMotion(rect, text, style, color, alpha, shadowDistance,
                        localAge, interval, segmentIndex, scale, FeedCharacterMotionMode.CharacterCascade);

                case KillFeedAnimationPreset.ScrambleResolve:
                {
                    var count = GetRevealedCharacterCount(text, localAge, interval);
                    var frame = Mathf.FloorToInt(localAge * 28f);
                    var scrambled = BuildScrambledText(text, count, frame, segmentIndex + text.Length);
                    var intro = Smooth01(Mathf.Clamp01(localAge / 0.055f));
                    DrawLabelWithShadow(rect, scrambled, style, color, alpha * intro, shadowDistance);
                    return text.Length > 0 ? count / (float)text.Length : 1f;
                }

                case KillFeedAnimationPreset.ImpactStamp:
                {
                    var progress = Mathf.Clamp01(localAge / 0.115f);
                    var localScale = Mathf.Lerp(1.13f, 1f, Mathf.Clamp01(EaseOutBack(progress)));
                    var offsetY = Mathf.Lerp(-2.4f * scale, 0f, EaseOutCubic(progress));
                    var animatedRect = new Rect(rect.x, rect.y + offsetY, rect.width, rect.height);
                    var previousMatrix = GUI.matrix;
                    try
                    {
                        GUIUtility.ScaleAroundPivot(new Vector2(localScale, localScale), animatedRect.center);
                        DrawLabelWithShadow(animatedRect, text, style, color,
                            alpha * Smooth01(Mathf.Clamp01(localAge / 0.045f)), shadowDistance);
                    }
                    finally
                    {
                        GUI.matrix = previousMatrix;
                    }
                    return Smooth01(progress);
                }

                default:
                    DrawLabelWithShadow(rect, text, style, color, alpha, shadowDistance);
                    return 1f;
            }
        }

        private static void GetFeedAuxElementAnimation(float age, int segmentIndex, float scale,
            out float alphaMultiplier, out float offsetX, out float offsetY, out float scaleMultiplier)
        {
            alphaMultiplier = 1f;
            offsetX = 0f;
            offsetY = 0f;
            scaleMultiplier = 1f;

            var preset = Plugin.FeedAnimationPreset != null
                ? Plugin.FeedAnimationPreset.Value
                : KillFeedAnimationPreset.Clean;

            if (!IsKillFeedTextAnimationPreset(preset))
                return;

            var localAge = GetFeedTextAnimationLocalAge(age, segmentIndex);
            if (localAge < 0f)
            {
                alphaMultiplier = 0f;
                return;
            }

            switch (preset)
            {
                case KillFeedAnimationPreset.SegmentPop:
                case KillFeedAnimationPreset.ImpactStamp:
                {
                    var progress = Mathf.Clamp01(localAge / 0.15f);
                    alphaMultiplier = Smooth01(progress);
                    scaleMultiplier = Mathf.Lerp(1.14f, 1f, Mathf.Clamp01(EaseOutBack(progress)));
                    offsetY = Mathf.Lerp(3.5f * scale, 0f, EaseOutCubic(progress));
                    return;
                }

                case KillFeedAnimationPreset.SlideType:
                {
                    var progress = Mathf.Clamp01(localAge / 0.18f);
                    alphaMultiplier = Smooth01(Mathf.Clamp01(localAge / 0.055f));
                    offsetX = Mathf.Lerp(-GetFeedTextSlideDistance(scale) * 0.55f, 0f, EaseOutCubic(progress));
                    return;
                }

                case KillFeedAnimationPreset.KeyboardBurst:
                {
                    var progress = Mathf.Clamp01(localAge / 0.14f);
                    alphaMultiplier = Smooth01(Mathf.Clamp01(localAge / 0.045f));
                    offsetX = Mathf.Lerp(-GetFeedTextSlideDistance(scale) * 0.45f, 0f, EaseOutCubic(progress));
                    scaleMultiplier = Mathf.Lerp(1.06f, 1f, EaseOutCubic(progress));
                    return;
                }

                case KillFeedAnimationPreset.ProjectileType:
                {
                    var progress = Mathf.Clamp01(localAge / 0.095f);
                    alphaMultiplier = Smooth01(progress);
                    offsetX = Mathf.Lerp(-GetFeedTextSlideDistance(scale), 0f, EaseOutCubic(progress));
                    scaleMultiplier = Mathf.Lerp(1.10f, 1f, EaseOutCubic(progress));
                    return;
                }

                case KillFeedAnimationPreset.DirectionalSplit:
                {
                    var progress = Mathf.Clamp01(localAge / 0.105f);
                    alphaMultiplier = Smooth01(progress);
                    offsetX = Mathf.Lerp(GetDirectionalSign(segmentIndex) * GetFeedTextSlideDistance(scale) * 0.72f,
                        0f, EaseOutCubic(progress));
                    return;
                }

                case KillFeedAnimationPreset.CharacterCascade:
                {
                    var progress = Mathf.Clamp01(localAge / 0.10f);
                    alphaMultiplier = Smooth01(progress);
                    offsetY = Mathf.Lerp(-7f * scale, 0f, EaseOutCubic(progress));
                    scaleMultiplier = Mathf.Lerp(1.04f, 1f, EaseOutCubic(progress));
                    return;
                }

                default:
                    alphaMultiplier = Smooth01(Mathf.Clamp01(localAge / 0.05f));
                    return;
            }
        }

        private static float EaseOutBack(float value)
        {
            value = Mathf.Clamp01(value);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            var x = value - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private static float EaseOutCubic(float value)
        {
            value = Mathf.Clamp01(value);
            var inverse = 1f - value;
            return 1f - inverse * inverse * inverse;
        }

    }
}
