using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static GUIStyle _hudHeadingStyle;
        private static float _classicOpenedAt, _hudPageSince;
        private static string _animatedTab;
        private static SettingsMajorCategoryId _animatedCategory;

        private static float MotionProgress(float since, float duration)
        {
            return Plugin.UiReduceMotion?.Value == true ? 1f : MenuMotion.Ease((Time.unscaledTime - since) / duration);
        }

        private static void DrawPageTransition(Rect content)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_animatedTab != _selectedCategory || _animatedCategory != _selectedMajorCategory)
            {
                _animatedTab = _selectedCategory;
                _animatedCategory = _selectedMajorCategory;
                _hudPageSince = Time.unscaledTime;
            }
            float remaining = 1f - MotionProgress(_hudPageSince, .17f);
            if (remaining > 0f)
                DrawRoundedFillApprox(content, new Color(.043f, .051f, .063f, .68f * remaining), 10f);
        }

        private static float GetAnimatedButtonValue(
            Dictionary<string, float> values,
            string key,
            float target,
            float speed)
        {
            if (Plugin.UiReduceMotion?.Value == true || string.IsNullOrEmpty(key))
                return target;

            var currentEvent = Event.current;
            if (currentEvent != null && currentEvent.type != EventType.Repaint)
                return target;

            float value;
            if (!values.TryGetValue(key, out value))
                value = target;

            var delta = Mathf.Clamp(Time.unscaledDeltaTime, 0.008f, 0.05f);
            value = Mathf.MoveTowards(value, target, speed * delta);
            values[key] = value;
            return value;
        }

        private static string GetCachedAnimationKey(
            Dictionary<string, string> cache,
            string prefix,
            string key)
        {
            key = key ?? string.Empty;
            if (cache.TryGetValue(key, out var cached))
                return cached;

            cached = (prefix ?? string.Empty) + key;
            cache[key] = cached;
            return cached;
        }

        private static string GetEntryAnimationKey(
            Dictionary<ConfigEntryBase, string> cache,
            ConfigEntryBase entry,
            string prefix)
        {
            if (entry == null)
                return (prefix ?? string.Empty) + "unknown";

            if (cache.TryGetValue(entry, out var cached))
                return cached;

            cached = (prefix ?? string.Empty) + GetNumericEditKey(entry);
            cache[entry] = cached;
            return cached;
        }
    }
}
