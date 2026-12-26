using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static readonly List<Rect> DamageOccupiedRects = new List<Rect>(64);

        private static void DrawFloatingDamage(bool editing, bool previewing, bool settingsPreview = false)
        {
            var lifetime = Math.Max(0.20f, Plugin.DamageFloatDuration.Value);
            var entries = CombatRuntime.GetVisibleFloatingDamage(lifetime);
            var hasEntries = !settingsPreview && entries != null && entries.Count > 0;
            if (!previewing && !hasEntries)
                return;

            var screenWidth = Screen.width;
            var screenHeight = Screen.height;
            var scale = Mathf.Clamp(screenHeight / 1080f, 0.70f, 1.60f)
                        * Plugin.DamageScale.Value * Plugin.GlobalHudScale.Value;
            var origin = new Vector2(
                Mathf.Clamp01(Plugin.DamageAnchorX.Value) * screenWidth,
                Mathf.Clamp01(Plugin.DamageAnchorY.Value) * screenHeight);

            _damageStyle.fontSize = Mathf.RoundToInt(12.5f * scale);

            if (previewing)
            {
                var previewColor = WithAlpha(Plugin.DamageColor.Value, 0.95f);
                var previewRect = new Rect(origin.x - 35f * scale, origin.y - 11f * scale, 70f * scale, 22f * scale);
                DrawLabelWithShadow(previewRect, "74", _damageStyle, previewColor, 0.95f, 1.1f * scale);
            }

            if (editing)
            {
                HandleDamageDrag(new Rect(origin.x - 42f * scale, origin.y - 20f * scale, 84f * scale, 40f * scale));
                DrawElementLabel(origin + new Vector2(0f, -28f * scale), "FLOATING DAMAGE", scale);
            }

            if (!Plugin.ShowDamageNumber.Value || !hasEntries)
                return;

            DamageOccupiedRects.Clear();
            var occupied = DamageOccupiedRects;
            var spreadMode = Plugin.DamageSpreadMode.Value;
            var preventOverlap = Plugin.PreventDamageOverlap.Value && spreadMode != DamageSpreadPattern.None;
            var now = Plugin.HudTime;
            var fadeOutEnabled = Plugin.DamageFadeOut.Value;
            var floatRise = Plugin.DamageFloatRise.Value * scale;
            var showDecimal = Plugin.DamageShowDecimal.Value;
            var damageColor = Plugin.DamageColor.Value;
            var headshotDamageColor = Plugin.HeadshotDamageColor.Value;
            var separation = Math.Max(0f, Plugin.DamageMinimumSeparation.Value) * scale;
            var maximumOffset = Math.Max(8f * scale, Plugin.DamageMaximumOffset.Value * scale);
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var age = now - entry.Started;
                if (age < 0f || age > lifetime || entry.Damage <= 0.01f)
                    continue;

                var t = Mathf.Clamp01(age / lifetime);
                var ease = 1f - Mathf.Pow(1f - t, 2.25f);
                var alpha = fadeOutEnabled ? Mathf.Clamp01((1f - t) * 1.35f) : 1f;

                var x = origin.x;
                switch (spreadMode)
                {
                    case DamageSpreadPattern.Smart:
                        x += entry.HorizontalOffset * scale + entry.HorizontalDrift * ease * scale;
                        break;
                    case DamageSpreadPattern.Alternating:
                    {
                        var direction = (entry.Sequence & 1) == 0 ? -1f : 1f;
                        var lane = 6f + (entry.Sequence % 3) * 5f;
                        x += direction * lane * scale;
                        break;
                    }
                }

                var y = origin.y - floatRise * ease;
                if (entry.CachedDisplayText == null || entry.CachedShowDecimal != showDecimal)
                {
                    entry.CachedShowDecimal = showDecimal;
                    entry.CachedDisplayText = showDecimal ? entry.Damage.ToString("0.0") : Math.Round(entry.Damage).ToString("0");
                    entry.CachedMeasureFontSize = -1;
                }
                var textValue = entry.CachedDisplayText;
                var baseColor = entry.Kind == ImpactKind.Head ? headshotDamageColor : damageColor;
                var color = WithAlpha(baseColor, alpha);

                var drawCenter = new Vector2(x, y);
                if (preventOverlap)
                {
                    if (entry.CachedMeasureFontSize != _damageStyle.fontSize)
                    {
                        var measured = MeasureText(_damageStyle, textValue);
                        entry.CachedMeasureFontSize = _damageStyle.fontSize;
                        entry.CachedTextWidth = measured.x;
                        entry.CachedTextHeight = measured.y;
                    }
                    var collisionWidth = Mathf.Clamp(entry.CachedTextWidth + 10f * scale, 26f * scale, 76f * scale);
                    var collisionHeight = Math.Max(18f * scale, entry.CachedTextHeight + 3f * scale);
                    var collisionRect = new Rect(x - collisionWidth * 0.5f, y - collisionHeight * 0.5f, collisionWidth, collisionHeight);
                    collisionRect = ResolveDamageCollision(collisionRect, occupied, entry.Sequence, scale, spreadMode, separation, maximumOffset);
                    occupied.Add(collisionRect);
                    drawCenter = collisionRect.center;
                }

                var drawRect = new Rect(drawCenter.x - 35f * scale, drawCenter.y - 10f * scale,
                    70f * scale, 22f * scale);

                DrawLabelWithShadow(drawRect, textValue, _damageStyle, color, alpha, 1.1f * scale);
            }
        }

        private static Rect ResolveDamageCollision(Rect desired, List<Rect> occupied, int sequence, float scale,
            DamageSpreadPattern mode, float padding, float maxOffset)
        {
            if (!OverlapsAny(desired, occupied, padding))
                return desired;

            var stepX = Math.Max(10f * scale, desired.width * 0.72f + padding);
            var stepY = Math.Max(8f * scale, desired.height * 0.72f + padding);

            if (mode == DamageSpreadPattern.Vertical)
            {
                for (var i = 1; i <= 16; i++)
                {
                    var offsetY = -Math.Min(maxOffset, stepY * i);
                    var candidate = new Rect(desired.x, desired.y + offsetY, desired.width, desired.height);
                    if (!OverlapsAny(candidate, occupied, padding))
                        return candidate;
                    if (Math.Abs(offsetY) >= maxOffset - 0.5f)
                        break;
                }
                return new Rect(desired.x, desired.y - maxOffset, desired.width, desired.height);
            }

            if (mode == DamageSpreadPattern.Alternating)
            {
                for (var i = 1; i <= 16; i++)
                {
                    var direction = ((sequence + i) & 1) == 0 ? 1f : -1f;
                    var dx = direction * Math.Min(maxOffset, stepX * (0.65f + i * 0.38f));
                    var dy = -Math.Min(maxOffset * 0.55f, stepY * ((i - 1) / 2f));
                    var magnitude = Mathf.Sqrt(dx * dx + dy * dy);
                    if (magnitude > maxOffset)
                    {
                        var ratio = maxOffset / Math.Max(0.001f, magnitude);
                        dx *= ratio;
                        dy *= ratio;
                    }

                    var candidate = new Rect(desired.x + dx, desired.y + dy, desired.width, desired.height);
                    if (!OverlapsAny(candidate, occupied, padding))
                        return candidate;
                }

                return new Rect(desired.x, desired.y - maxOffset, desired.width, desired.height);
            }

            var directionSign = (sequence & 1) == 0 ? 1f : -1f;
            Rect smartCandidate;
            if (TryDamageCandidate(desired, occupied, padding, maxOffset, directionSign * stepX, -stepY * 0.25f, out smartCandidate)) return smartCandidate;
            if (TryDamageCandidate(desired, occupied, padding, maxOffset, -directionSign * stepX, -stepY * 0.25f, out smartCandidate)) return smartCandidate;
            if (TryDamageCandidate(desired, occupied, padding, maxOffset, directionSign * stepX * 1.30f, -stepY * 0.85f, out smartCandidate)) return smartCandidate;
            if (TryDamageCandidate(desired, occupied, padding, maxOffset, -directionSign * stepX * 1.30f, -stepY * 0.85f, out smartCandidate)) return smartCandidate;
            if (TryDamageCandidate(desired, occupied, padding, maxOffset, 0f, -stepY * 1.45f, out smartCandidate)) return smartCandidate;
            if (TryDamageCandidate(desired, occupied, padding, maxOffset, directionSign * stepX * 1.70f, -stepY * 1.35f, out smartCandidate)) return smartCandidate;
            if (TryDamageCandidate(desired, occupied, padding, maxOffset, -directionSign * stepX * 1.70f, -stepY * 1.35f, out smartCandidate)) return smartCandidate;
            if (TryDamageCandidate(desired, occupied, padding, maxOffset, 0f, -stepY * 2.10f, out smartCandidate)) return smartCandidate;

            var fallbackStep = Math.Max(6f * scale, desired.height + padding);
            for (var i = 1; i <= 16; i++)
            {
                var offsetY = -Math.Min(maxOffset, fallbackStep * i);
                var candidate = new Rect(desired.x, desired.y + offsetY, desired.width, desired.height);
                if (!OverlapsAny(candidate, occupied, padding))
                    return candidate;
                if (Math.Abs(offsetY) >= maxOffset - 0.5f)
                    break;
            }

            return new Rect(desired.x, desired.y - maxOffset, desired.width, desired.height);
        }

        private static bool TryDamageCandidate(Rect desired, List<Rect> occupied, float padding, float maxOffset,
            float offsetX, float offsetY, out Rect candidate)
        {
            var magnitude = Mathf.Sqrt(offsetX * offsetX + offsetY * offsetY);
            if (magnitude > maxOffset)
            {
                var ratio = maxOffset / Math.Max(0.001f, magnitude);
                offsetX *= ratio;
                offsetY *= ratio;
            }

            candidate = new Rect(desired.x + offsetX, desired.y + offsetY, desired.width, desired.height);
            return !OverlapsAny(candidate, occupied, padding);
        }

        private static bool OverlapsAny(Rect rect, List<Rect> occupied, float padding)
        {
            var halfPadding = padding * 0.5f;
            var expanded = new Rect(rect.x - halfPadding, rect.y - halfPadding,
                rect.width + padding, rect.height + padding);

            for (var i = 0; i < occupied.Count; i++)
            {
                var other = occupied[i];
                var expandedOther = new Rect(other.x - halfPadding, other.y - halfPadding,
                    other.width + padding, other.height + padding);
                if (expanded.Overlaps(expandedOther))
                    return true;
            }

            return false;
        }

    }
}
