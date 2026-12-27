using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static bool HudLivePanelBlocksPointer(Event e, DragTarget target)
        {
            if (e == null || !StandaloneSettingsWindow.IsPointerOverHudEditorPanel(e.mousePosition))
                return false;

            if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == target)
            {
                CancelHudInteraction(true);
                e.Use();
            }

            return true;
        }

        private static bool HandleHudScaleWheel(Event e, Rect bounds, ConfigEntry<float> scaleEntry, float minimum, float maximum)
        {
            if (e == null || scaleEntry == null || e.type != EventType.ScrollWheel ||
                _dragTarget != DragTarget.None || !bounds.Contains(e.mousePosition))
                return false;

            const float step = 0.06f;
            var next = HudScaleLimits.Clamp(scaleEntry.Value - e.delta.y * step, minimum, maximum);
            if (Math.Abs(next - scaleEntry.Value) > 0.0001f)
            {
                BeginOrTouchHudScaleWheelBatch();
                scaleEntry.Value = next;
            }

            e.Use();
            return true;
        }

        private static void HandleFeedDrag(Rect bounds, float width, float totalHeight, float screenScale)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.KillFeed, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.KillFeed))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.FeedScale, HudScaleLimits.KillFeedOverallMin, HudScaleLimits.KillFeedOverallMax))
                return;
            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                var current = GetFeedBasePosition(width, totalHeight, screenScale);
                Plugin.FeedAnchorX.Value = Mathf.Clamp01((current.x + width) / Math.Max(1f, Screen.width));
                Plugin.FeedAnchorY.Value = Mathf.Clamp01(current.y / Math.Max(1f, Screen.height));
                BeginHudInteraction(DragTarget.KillFeed, e);
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.KillFeed)
            {
                if (!ShouldMoveHud(e))
                    return;
                var current = GetFeedBasePosition(width, totalHeight, screenScale);
                var target = current + GetDragDelta(e);
                target = ApplyCenterSnapToRect(target, width, Math.Max(22f, totalHeight));
                target = ApplySafeAreaSnapToRect(target, width, Math.Max(22f, totalHeight), screenScale);
                target = ClampFeedToBounds(target, width, Math.Max(22f, totalHeight), screenScale);

                Plugin.FeedAnchorX.Value = Mathf.Clamp01((target.x + width) / Math.Max(1f, Screen.width));
                Plugin.FeedAnchorY.Value = Mathf.Clamp01(target.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.KillFeed)
            {
                EndHudInteraction(DragTarget.KillFeed, e);
            }
        }

        private static void HandleFeedElementDrag(Rect bounds, DragTarget target,
            ConfigEntry<float> offsetXEntry, ConfigEntry<float> offsetYEntry, ConfigEntry<float> scaleEntry,
            float baseScale, string settingsSearch,
            float minimumScale = HudScaleLimits.KillFeedElementMin, float maximumScale = HudScaleLimits.KillFeedElementMax)
        {
            var e = Event.current;
            if (e == null || offsetXEntry == null || offsetYEntry == null || scaleEntry == null)
                return;

            TrackHudEditorGuideBounds(target, bounds);
            if (HudLivePanelBlocksPointer(e, target))
                return;

            if (HandleHudScaleWheel(e, bounds, scaleEntry, minimumScale, maximumScale))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(target, e, settingsSearch);
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == target)
            {
                if (!ShouldMoveHud(e))
                    return;

                var delta = GetDragDelta(e) / Math.Max(0.01f, baseScale);
                offsetXEntry.Value = Mathf.Clamp(offsetXEntry.Value + delta.x, -600f, 600f);
                offsetYEntry.Value = Mathf.Clamp(offsetYEntry.Value + delta.y, -200f, 200f);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == target)
            {
                EndHudInteraction(target, e);
            }
        }

        private static void HandleMarkerDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.HitMarker, bounds);
            if (_dragTarget == DragTarget.None &&
                Plugin.ArmorHitIconEnabled != null && Plugin.ArmorHitIconEnabled.Value &&
                ArmorHitIconRenderer.GetHudEditorBounds().Contains(e.mousePosition))
                return;

            if (HudLivePanelBlocksPointer(e, DragTarget.HitMarker))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.MarkerScale, 0.50f, 2.00f))
                return;
            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.HitMarker, e);
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.HitMarker)
            {
                if (!ShouldMoveHud(e))
                    return;
                var current = new Vector2(Plugin.HitMarkerX.Value * Screen.width, Plugin.HitMarkerY.Value * Screen.height);
                var center = current + GetDragDelta(e);
                center = ApplyCenterSnapToPoint(center);
                center.x = Mathf.Clamp(center.x, 0f, Screen.width);
                center.y = Mathf.Clamp(center.y, 0f, Screen.height);
                Plugin.HitMarkerX.Value = Mathf.Clamp01(center.x / Math.Max(1f, Screen.width));
                Plugin.HitMarkerY.Value = Mathf.Clamp01(center.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.HitMarker)
            {
                EndHudInteraction(DragTarget.HitMarker, e);
            }
        }

        private static void HandleArmorHitIconDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null || Plugin.ArmorHitIconOffsetX == null || Plugin.ArmorHitIconOffsetY == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.ArmorHitIcon, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.ArmorHitIcon))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.ArmorHitIconScale, 0.50f, 2.50f))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 &&
                _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.ArmorHitIcon, e);
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.ArmorHitIcon)
            {
                if (!ShouldMoveHud(e))
                    return;

                var screenScale = Mathf.Max(0.01f, GetScreenScale());
                var delta = GetDragDelta(e) / screenScale;
                Plugin.ArmorHitIconOffsetX.Value = Mathf.Clamp(Plugin.ArmorHitIconOffsetX.Value + delta.x, -200f, 200f);
                Plugin.ArmorHitIconOffsetY.Value = Mathf.Clamp(Plugin.ArmorHitIconOffsetY.Value + delta.y, -200f, 200f);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.ArmorHitIcon)
            {
                EndHudInteraction(DragTarget.ArmorHitIcon, e);
            }
        }

        private static void HandleDamageDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.FloatingDamage, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.FloatingDamage))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.DamageScale, 0.55f, 1.80f))
                return;
            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.FloatingDamage, e);
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.FloatingDamage)
            {
                if (!ShouldMoveHud(e))
                    return;
                var current = new Vector2(Plugin.DamageAnchorX.Value * Screen.width, Plugin.DamageAnchorY.Value * Screen.height);
                var center = current + GetDragDelta(e);
                center = ApplyCenterSnapToPoint(center);
                center.x = Mathf.Clamp(center.x, 0f, Screen.width);
                center.y = Mathf.Clamp(center.y, 0f, Screen.height);
                Plugin.DamageAnchorX.Value = Mathf.Clamp01(center.x / Math.Max(1f, Screen.width));
                Plugin.DamageAnchorY.Value = Mathf.Clamp01(center.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.FloatingDamage)
            {
                EndHudInteraction(DragTarget.FloatingDamage, e);
            }
        }

        private static void HandlePlayerStatusDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.PlayerStatus, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.PlayerStatus))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.PlayerStatusHudScale, HudScaleLimits.TacticalOverallMin, HudScaleLimits.TacticalOverallMax))
                return;
            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.PlayerStatus, e, GetPlayerStatusElementSearch(bounds, e.mousePosition));
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.PlayerStatus)
            {
                if (!ShouldMoveHud(e))
                    return;
                var topLeft = new Vector2(Plugin.PlayerStatusHudX.Value * Screen.width, Plugin.PlayerStatusHudY.Value * Screen.height) + GetDragDelta(e);
                topLeft = ApplyCenterSnapToRect(topLeft, bounds.width, bounds.height);
                topLeft.x = Mathf.Clamp(topLeft.x, 0f, Math.Max(0f, Screen.width - bounds.width));
                topLeft.y = Mathf.Clamp(topLeft.y, 0f, Math.Max(0f, Screen.height - bounds.height));
                Plugin.PlayerStatusHudX.Value = Mathf.Clamp01(topLeft.x / Math.Max(1f, Screen.width));
                Plugin.PlayerStatusHudY.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.PlayerStatus)
            {
                EndHudInteraction(DragTarget.PlayerStatus, e);
            }
        }

        private static void HandlePlayerStatusElementDrag(Rect bounds, DragTarget target,
            ConfigEntry<float> xEntry, ConfigEntry<float> yEntry, ConfigEntry<float> scaleEntry, string settingsSearch)
        {
            var e = Event.current;
            if (e == null || xEntry == null || yEntry == null || scaleEntry == null)
                return;

            TrackHudEditorGuideBounds(target, bounds);
            if (HudLivePanelBlocksPointer(e, target))
                return;

            if (HandleHudScaleWheel(e, bounds, scaleEntry, HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(target, e, settingsSearch);
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == target)
            {
                if (!ShouldMoveHud(e))
                    return;

                var topLeft = new Vector2(xEntry.Value * Screen.width, yEntry.Value * Screen.height) + GetDragDelta(e);
                topLeft = ApplyCenterSnapToRect(topLeft, bounds.width, bounds.height);
                topLeft.x = Mathf.Clamp(topLeft.x, 0f, Math.Max(0f, Screen.width - bounds.width));
                topLeft.y = Mathf.Clamp(topLeft.y, 0f, Math.Max(0f, Screen.height - bounds.height));
                xEntry.Value = Mathf.Clamp01(topLeft.x / Math.Max(1f, Screen.width));
                yEntry.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == target)
            {
                EndHudInteraction(target, e);
            }
        }

        private static void HandleCurrentWeaponHudDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.CurrentWeaponHud, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.CurrentWeaponHud))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.CurrentWeaponHudScale, HudScaleLimits.CurrentWeaponMin, HudScaleLimits.CurrentWeaponMax))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.CurrentWeaponHud, e, "13.5");
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.CurrentWeaponHud)
            {
                if (!ShouldMoveHud(e))
                    return;

                var topLeft = new Vector2(
                    Plugin.CurrentWeaponHudX.Value * Screen.width,
                    Plugin.CurrentWeaponHudY.Value * Screen.height) + GetDragDelta(e);
                topLeft = ApplyCenterSnapToRect(topLeft, bounds.width, bounds.height);
                topLeft.x = Mathf.Clamp(topLeft.x, 0f, Math.Max(0f, Screen.width - bounds.width));
                topLeft.y = Mathf.Clamp(topLeft.y, 0f, Math.Max(0f, Screen.height - bounds.height));
                Plugin.CurrentWeaponHudX.Value = Mathf.Clamp01(topLeft.x / Math.Max(1f, Screen.width));
                Plugin.CurrentWeaponHudY.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.CurrentWeaponHud)
            {
                EndHudInteraction(DragTarget.CurrentWeaponHud, e);
            }
        }

        private static void HandleStaminaHudDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.StaminaHud, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.StaminaHud))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.StaminaHudScale, 0.60f, 1.80f))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.StaminaHud, e, "13.7");
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.StaminaHud)
            {
                if (!ShouldMoveHud(e))
                    return;

                var topLeft = new Vector2(
                    Plugin.StaminaHudX.Value * Screen.width,
                    Plugin.StaminaHudY.Value * Screen.height) + GetDragDelta(e);
                topLeft = ApplyCenterSnapToRect(topLeft, bounds.width, bounds.height);
                topLeft.x = Mathf.Clamp(topLeft.x, 0f, Math.Max(0f, Screen.width - bounds.width));
                topLeft.y = Mathf.Clamp(topLeft.y, 0f, Math.Max(0f, Screen.height - bounds.height));
                Plugin.StaminaHudX.Value = Mathf.Clamp01(topLeft.x / Math.Max(1f, Screen.width));
                Plugin.StaminaHudY.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.StaminaHud)
            {
                EndHudInteraction(DragTarget.StaminaHud, e);
            }
        }

        private static void HandleRaidStatsDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.RaidStats, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.RaidStats))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.StatsScale, 0.60f, 1.80f))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.RaidStats, e, "Raid Stats");
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.RaidStats)
            {
                if (!ShouldMoveHud(e))
                    return;

                var topLeft = new Vector2(
                    Plugin.StatsX.Value * Screen.width,
                    Plugin.StatsY.Value * Screen.height) + GetDragDelta(e);
                topLeft = ApplyCenterSnapToRect(topLeft, bounds.width, bounds.height);
                topLeft.x = Mathf.Clamp(topLeft.x, 0f, Math.Max(0f, Screen.width - bounds.width));
                topLeft.y = Mathf.Clamp(topLeft.y, 0f, Math.Max(0f, Screen.height - bounds.height));
                Plugin.StatsX.Value = Mathf.Clamp01(topLeft.x / Math.Max(1f, Screen.width));
                Plugin.StatsY.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.RaidStats)
            {
                EndHudInteraction(DragTarget.RaidStats, e);
            }
        }

        private static void DrawArmorZonesHud(bool editing, bool previewing)
        {
            Rect bounds;
            float scale;
            if (!ArmorZoneHud.Draw(editing, previewing, GetScreenScale(), out bounds, out scale))
            {
                if (_dragTarget == DragTarget.ArmorZonesHud ||
                    _dragTarget == DragTarget.ArmorZonesFront ||
                    _dragTarget == DragTarget.ArmorZonesBack)
                    CancelHudInteraction(true);
                return;
            }
            if (!editing) return;

            bool independent = Plugin.ArmorZonesIndependentLayout != null && Plugin.ArmorZonesIndependentLayout.Value;
            if (!independent)
            {
                DrawEditOutline(bounds, scale);
                DrawElementLabel(new Vector2(bounds.center.x, bounds.y - 9f * scale),
                    LocalizationManager.GetUiText("settings.subcategory.armor_zones", "Armor Condition"), scale);
                HandleArmorZonesHudDrag(bounds);
                return;
            }

            Rect front = ArmorZoneHud.LastFrontBounds;
            Rect back = ArmorZoneHud.LastBackBounds;
            if (front.width > 0f && front.height > 0f)
            {
                DrawEditOutline(front, ArmorZoneHud.LastFrontScale);
                DrawElementLabel(new Vector2(front.center.x, front.y - 9f * ArmorZoneHud.LastFrontScale),
                    LocalizationManager.GetUiText("armor_zones.front", "FRONT"), ArmorZoneHud.LastFrontScale);
                HandleArmorZoneFigureDrag(front, false);
            }
            if (back.width > 0f && back.height > 0f)
            {
                DrawEditOutline(back, ArmorZoneHud.LastBackScale);
                DrawElementLabel(new Vector2(back.center.x, back.y - 9f * ArmorZoneHud.LastBackScale),
                    LocalizationManager.GetUiText("armor_zones.back", "BACK"), ArmorZoneHud.LastBackScale);
                HandleArmorZoneFigureDrag(back, true);
            }
        }

        private static void HandleArmorZonesHudDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.ArmorZonesHud, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.ArmorZonesHud))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.ArmorZonesScale, 0.50f, 3.00f))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.ArmorZonesHud, e, "13.10");
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.ArmorZonesHud)
            {
                if (!ShouldMoveHud(e))
                    return;

                var topLeft = bounds.position + GetDragDelta(e);
                topLeft = ApplyCenterSnapToRect(topLeft, bounds.width, bounds.height);
                topLeft.x = Mathf.Clamp(topLeft.x, 0f, Math.Max(0f, Screen.width - bounds.width));
                topLeft.y = Mathf.Clamp(topLeft.y, 0f, Math.Max(0f, Screen.height - bounds.height));
                Plugin.ArmorZonesX.Value = Mathf.Clamp01(topLeft.x / Math.Max(1f, Screen.width));
                Plugin.ArmorZonesY.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.ArmorZonesHud)
            {
                EndHudInteraction(DragTarget.ArmorZonesHud, e);
            }
        }

        private static void HandleArmorZoneFigureDrag(Rect bounds, bool back)
        {
            var e = Event.current;
            if (e == null)
                return;

            DragTarget target = back ? DragTarget.ArmorZonesBack : DragTarget.ArmorZonesFront;
            var scaleEntry = back ? Plugin.ArmorZonesBackScale : Plugin.ArmorZonesFrontScale;
            TrackHudEditorGuideBounds(target, bounds);
            if (HudLivePanelBlocksPointer(e, target))
                return;
            if (HandleHudScaleWheel(e, bounds, scaleEntry, 0.50f, 3.00f))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(target, e, "13.10");
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == target)
            {
                if (!ShouldMoveHud(e))
                    return;

                var topLeft = bounds.position + GetDragDelta(e);
                topLeft = ApplyCenterSnapToRect(topLeft, bounds.width, bounds.height);
                topLeft.x = Mathf.Clamp(topLeft.x, 0f, Math.Max(0f, Screen.width - bounds.width));
                topLeft.y = Mathf.Clamp(topLeft.y, 0f, Math.Max(0f, Screen.height - bounds.height));
                if (back)
                {
                    Plugin.ArmorZonesBackX.Value = Mathf.Clamp01(topLeft.x / Math.Max(1f, Screen.width));
                    Plugin.ArmorZonesBackY.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                }
                else
                {
                    Plugin.ArmorZonesFrontX.Value = Mathf.Clamp01(topLeft.x / Math.Max(1f, Screen.width));
                    Plugin.ArmorZonesFrontY.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                }
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == target)
            {
                EndHudInteraction(target, e);
            }
        }

        private static void HandleRaidCompassDrag(Rect bounds, float width)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.RaidCompass, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.RaidCompass))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.RaidCompassScale, 0.60f, 1.50f))
                return;
            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.RaidCompass, e);
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.RaidCompass)
            {
                if (!ShouldMoveHud(e))
                    return;

                var visualCenter = bounds.center + GetDragDelta(e);
                visualCenter = ApplyCenterSnapToPoint(visualCenter);
                visualCenter.x = Mathf.Clamp(visualCenter.x, width * 0.5f, Math.Max(width * 0.5f, Screen.width - width * 0.5f));
                visualCenter.y = Mathf.Clamp(visualCenter.y, bounds.height * 0.5f, Math.Max(bounds.height * 0.5f, Screen.height - bounds.height * 0.5f));
                var topY = visualCenter.y - bounds.height * 0.5f;
                Plugin.RaidCompassX.Value = Mathf.Clamp01(visualCenter.x / Math.Max(1f, Screen.width));
                Plugin.RaidCompassY.Value = Mathf.Clamp01(topY / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.RaidCompass)
            {
                EndHudInteraction(DragTarget.RaidCompass, e);
            }
        }

        private static void HandleRaidLocationBannerDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.RaidLocationBanner, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.RaidLocationBanner))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.RaidLocationBannerScale, 0.60f, 1.60f))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.RaidLocationBanner, e, "16.");
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.RaidLocationBanner)
            {
                if (!ShouldMoveHud(e))
                    return;

                var topLeft = bounds.position + GetDragDelta(e);
                topLeft = ApplyCenterSnapToRect(topLeft, bounds.width, bounds.height);
                topLeft.x = Mathf.Clamp(topLeft.x, 0f, Math.Max(0f, Screen.width - bounds.width));
                topLeft.y = Mathf.Clamp(topLeft.y, 0f, Math.Max(0f, Screen.height - bounds.height));

                if (Plugin.RaidLocationBannerX != null)
                    Plugin.RaidLocationBannerX.Value = Mathf.Clamp01((topLeft.x + bounds.width * 0.5f) / Math.Max(1f, Screen.width));
                if (Plugin.RaidLocationBannerY != null)
                    Plugin.RaidLocationBannerY.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.RaidLocationBanner)
            {
                EndHudInteraction(DragTarget.RaidLocationBanner, e);
            }
        }

        private static void HandleBtrPassengerHudDrag(Rect bounds)
        {
            var e = Event.current;
            if (e == null)
                return;

            TrackHudEditorGuideBounds(DragTarget.BtrPassengerHud, bounds);
            if (HudLivePanelBlocksPointer(e, DragTarget.BtrPassengerHud))
                return;
            if (HandleHudScaleWheel(e, bounds, Plugin.BtrPassengerHudScale, 0.60f, 1.60f))
                return;

            if (e.type == EventType.MouseDown && e.button == 0 && _dragTarget == DragTarget.None && bounds.Contains(e.mousePosition))
            {
                BeginHudInteraction(DragTarget.BtrPassengerHud, e, "17.");
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && _dragTarget == DragTarget.BtrPassengerHud)
            {
                if (!ShouldMoveHud(e))
                    return;

                var topLeft = bounds.position + GetDragDelta(e);
                topLeft = ApplyCenterSnapToRect(topLeft, bounds.width, bounds.height);
                topLeft.x = Mathf.Clamp(topLeft.x, 0f, Math.Max(0f, Screen.width - bounds.width));
                topLeft.y = Mathf.Clamp(topLeft.y, 0f, Math.Max(0f, Screen.height - bounds.height));

                if (Plugin.BtrPassengerHudX != null)
                    Plugin.BtrPassengerHudX.Value = Mathf.Clamp01((topLeft.x + bounds.width * 0.5f) / Math.Max(1f, Screen.width));
                if (Plugin.BtrPassengerHudY != null)
                    Plugin.BtrPassengerHudY.Value = Mathf.Clamp01(topLeft.y / Math.Max(1f, Screen.height));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragTarget == DragTarget.BtrPassengerHud)
            {
                EndHudInteraction(DragTarget.BtrPassengerHud, e);
            }
        }

        private static void BeginOrTouchHudScaleWheelBatch()
        {
            if (!_hudScaleWheelBatchActive)
            {
                Plugin.BeginConfigWriteBatch();
                _hudScaleWheelBatchActive = true;
            }

            _hudScaleWheelLastInputTime = Time.unscaledTime;
        }

        private static void FlushHudScaleWheelBatchIfIdle(bool force)
        {
            if (!_hudScaleWheelBatchActive)
                return;

            if (!force && Time.unscaledTime - _hudScaleWheelLastInputTime < HudScaleWheelSaveDelay)
                return;

            _hudScaleWheelBatchActive = false;
            Plugin.EndConfigWriteBatch(true);
        }

        private static void BeginHudInteraction(DragTarget target, Event e, string searchOverride = null)
        {
            _dragTarget = target;
            _dragStartMouse = e.mousePosition;
            _dragLastMouse = e.mousePosition;
            _dragMoved = false;
            _hudClickSearchOverride = searchOverride;
            e.Use();
        }

        private static bool ShouldMoveHud(Event e)
        {
            if (_dragMoved)
                return true;

            var delta = e.mousePosition - _dragStartMouse;
            if (delta.sqrMagnitude < HudClickDragThreshold * HudClickDragThreshold)
            {
                e.Use();
                return false;
            }

            _dragMoved = true;
            if (!_hudConfigBatchActive)
            {
                Plugin.BeginConfigWriteBatch();
                _hudConfigBatchActive = true;
            }

            _dragLastMouse = _dragStartMouse;
            e.Use();
            return true;
        }

        private static void EndHudInteraction(DragTarget target, Event e)
        {
            var wasClick = !_dragMoved;
            var clickSearch = _hudClickSearchOverride;
            _dragTarget = DragTarget.None;
            _dragMoved = false;
            _hudClickSearchOverride = null;
            FinishHudConfigBatch(true);

            if (wasClick && Plugin.HudClickToSettingsEnabled != null && Plugin.HudClickToSettingsEnabled.Value)
            {
                var search = !string.IsNullOrWhiteSpace(clickSearch) ? clickSearch : GetHudSettingsSearch(target);
                if (!string.IsNullOrEmpty(search))
                    Plugin.RequestHudSettingsNavigation(search);
            }

            e.Use();
        }

        private static void FinishHudConfigBatch(bool save)
        {
            if (_hudConfigBatchActive)
            {
                _hudConfigBatchActive = false;
                Plugin.EndConfigWriteBatch(save);
            }
            else if (save)
            {
                Plugin.SaveConfig();
            }
        }

        private static void CancelHudInteraction(bool save)
        {
            _dragTarget = DragTarget.None;
            _dragMoved = false;
            _hudClickSearchOverride = null;
            FinishHudConfigBatch(save);
        }

        private static string GetPlayerStatusElementSearch(Rect bounds, Vector2 mousePosition)
        {
            var scale = bounds.width / 368f;
            if (scale <= 0.001f)
                return null;

            var x = bounds.x;
            var y = bounds.y;

            var grenadeRect = new Rect(x + 308f * scale, y + 19f * scale, 54f * scale, 60f * scale);
            if (grenadeRect.Contains(mousePosition))
                return LocalizedCompactHudSetting("Show Grenade");

            var fireModeRect = new Rect(x + 144f * scale, y + 57f * scale, 34f * scale, 24f * scale);
            if (fireModeRect.Contains(mousePosition))
                return LocalizedCompactHudSetting("Show Fire Mode");

            var ammoRect = new Rect(x + 54f * scale, y + 57f * scale, 248f * scale, 25f * scale);
            if (ammoRect.Contains(mousePosition))
                return LocalizedCompactHudSetting("Show Ammo");

            var weightRect = new Rect(x, y + 21f * scale, 52f * scale, 66f * scale);
            if (weightRect.Contains(mousePosition))
                return LocalizedCompactHudSetting("Show Weight");

            var weaponNameRect = new Rect(x + 54f * scale, y - 2f * scale, 248f * scale, 23f * scale);
            if (weaponNameRect.Contains(mousePosition))
                return LocalizedCompactHudSetting("Show Weapon Name");

            var energyRect = new Rect(x + 54f * scale, y + 32f * scale, 70f * scale, 25f * scale);
            if (energyRect.Contains(mousePosition))
                return LocalizedCompactHudSetting("Show Energy");

            var hydrationRect = new Rect(x + 128f * scale, y + 32f * scale, 70f * scale, 25f * scale);
            if (hydrationRect.Contains(mousePosition))
                return LocalizedCompactHudSetting("Show Hydration");

            var healthRect = new Rect(x + 201f * scale, y + 32f * scale, 101f * scale, 25f * scale);
            if (healthRect.Contains(mousePosition))
                return LocalizedCompactHudSetting("Show Health");

            var healthLineRect = new Rect(x + 54f * scale, y + 22f * scale, 248f * scale, 12f * scale);
            if (healthLineRect.Contains(mousePosition))
                return LocalizedCompactHudSetting("Show Health");

            return null;
        }

        private static string LocalizedCompactHudSetting(string key)
        {
            return LocalizationManager.GetSettingName("13. Compact HUD", key);
        }

        private static string GetHudSettingsSearch(DragTarget target)
        {
            switch (target)
            {
                case DragTarget.KillFeed:
                    return "04.";
                case DragTarget.KillFeedKillerIcon:
                case DragTarget.KillFeedKillerName:
                case DragTarget.KillFeedWeapon:
                case DragTarget.KillFeedVictimIcon:
                case DragTarget.KillFeedVictimName:
                case DragTarget.KillFeedDistance:
                case DragTarget.KillFeedHeadshot:
                    return "05.";
                case DragTarget.HitMarker:
                case DragTarget.ArmorHitIcon:
                    return "02.";
                case DragTarget.FloatingDamage:
                    return "03.";
                case DragTarget.PlayerStatus:
                case DragTarget.PlayerStatusHealthBar:
                case DragTarget.PlayerStatusHealthValue:
                case DragTarget.PlayerStatusEnergy:
                case DragTarget.PlayerStatusHydration:
                case DragTarget.PlayerStatusWeight:
                case DragTarget.PlayerStatusAmmoCount:
                case DragTarget.PlayerStatusAmmoType:
                case DragTarget.PlayerStatusFireMode:
                case DragTarget.PlayerStatusGrenade:
                case DragTarget.PlayerStatusWeaponName:
                case DragTarget.PlayerStatusHoldBreath:
                    return "13.";
                case DragTarget.CurrentWeaponHud:
                    return "13.5";
                case DragTarget.StaminaHud:
                    return "13.7";
                case DragTarget.ArmorZonesHud:
                case DragTarget.ArmorZonesFront:
                case DragTarget.ArmorZonesBack:
                    return "13.10";
                case DragTarget.MagazineHud:
                case DragTarget.MagazineHudTitle:
                case DragTarget.MagazineHudNumbers:
                case DragTarget.MagazineHudEquipped:
                case DragTarget.MagazineHudLooseAmmo:
                    return "13.9";
                case DragTarget.RaidCompass:
                    return "15.";
                case DragTarget.RaidLocationBanner:
                    return "16.";
                case DragTarget.BtrPassengerHud:
                    return "17.";
                default:
                    return null;
            }
        }

        private static Vector2 GetDragDelta(Event e)
        {
            var delta = e.mousePosition - _dragLastMouse;
            _dragLastMouse = e.mousePosition;

            if (e.shift)
                delta *= 0.25f;

            if (e.control)
            {
                if (Math.Abs(delta.x) >= Math.Abs(delta.y))
                    delta.y = 0f;
                else
                    delta.x = 0f;
            }

            return delta;
        }

        private static Vector2 GetFeedBasePosition(float width, float totalHeight, float screenScale)
        {
            var position = GetFeedAnchorOrigin(width, totalHeight, screenScale);
            position.x += Plugin.FeedOffsetX.Value * screenScale;
            position.y += Plugin.FeedOffsetY.Value * screenScale;
            return ClampFeedToBounds(position, width, totalHeight, screenScale);
        }

        private static Vector2 GetFeedAnchorOrigin(float width, float totalHeight, float screenScale)
        {
            GetFeedSafeBounds(screenScale, out var left, out var top, out var right, out var bottom);
            var x = left;
            var y = top;

            switch (Plugin.FeedAnchorPreset.Value)
            {
                case KillFeedAnchorPreset.Custom:
                    x = Plugin.FeedAnchorX.Value * Screen.width - width;
                    y = Plugin.FeedAnchorY.Value * Screen.height;
                    break;
                case KillFeedAnchorPreset.TopCenter:
                    x = (Screen.width - width) * 0.5f;
                    y = top;
                    break;
                case KillFeedAnchorPreset.TopRight:
                    x = right - width;
                    y = top;
                    break;
                case KillFeedAnchorPreset.BottomLeft:
                    x = left;
                    y = bottom - totalHeight;
                    break;
                case KillFeedAnchorPreset.BottomCenter:
                    x = (Screen.width - width) * 0.5f;
                    y = bottom - totalHeight;
                    break;
                case KillFeedAnchorPreset.BottomRight:
                    x = right - width;
                    y = bottom - totalHeight;
                    break;
                default:
                    x = left;
                    y = top;
                    break;
            }

            return new Vector2(x, y);
        }

        private static Vector2 ClampFeedToBounds(Vector2 topLeft, float width, float height, float screenScale)
        {
            GetFeedSafeBounds(screenScale, out var left, out var top, out var right, out var bottom);
            var maxX = Math.Max(left, right - width);
            var maxY = Math.Max(top, bottom - height);
            topLeft.x = Mathf.Clamp(topLeft.x, left, maxX);
            topLeft.y = Mathf.Clamp(topLeft.y, top, maxY);
            return topLeft;
        }

        private static void GetFeedSafeBounds(float screenScale, out float left, out float top, out float right, out float bottom)
        {
            if (Plugin.UseKillFeedSafeArea.Value)
            {
                left = Math.Max(0f, Plugin.SafeMarginLeft.Value * screenScale);
                top = Math.Max(0f, Plugin.SafeMarginTop.Value * screenScale);
                right = Math.Min(Screen.width, Screen.width - Math.Max(0f, Plugin.SafeMarginRight.Value * screenScale));
                bottom = Math.Min(Screen.height, Screen.height - Math.Max(0f, Plugin.SafeMarginBottom.Value * screenScale));
            }
            else
            {
                left = 0f;
                top = 0f;
                right = Screen.width;
                bottom = Screen.height;
            }

            if (right < left) right = left;
            if (bottom < top) bottom = top;
        }

        private static Vector2 ApplySafeAreaSnapToRect(Vector2 topLeft, float width, float height, float screenScale)
        {
            if ((Event.current != null && Event.current.shift) ||
                Plugin.HudSafeAreaSnap == null || !Plugin.HudSafeAreaSnap.Value ||
                !Plugin.UseKillFeedSafeArea.Value)
                return topLeft;

            var snap = GetHudSnapPixels();
            GetFeedSafeBounds(screenScale, out var left, out var top, out var right, out var bottom);
            if (Math.Abs(topLeft.x - left) <= snap)
                topLeft.x = left;
            if (Math.Abs(topLeft.x + width - right) <= snap)
                topLeft.x = right - width;
            if (Math.Abs(topLeft.y - top) <= snap)
                topLeft.y = top;
            if (Math.Abs(topLeft.y + height - bottom) <= snap)
                topLeft.y = bottom - height;
            return topLeft;
        }

        private static Vector2 ApplyCenterSnapToPoint(Vector2 point)
        {
            if ((Event.current != null && Event.current.shift) ||
                Plugin.HudCenterSnap == null || !Plugin.HudCenterSnap.Value)
                return point;

            var snap = GetHudSnapPixels();
            var screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (Math.Abs(point.x - screenCenter.x) <= snap)
                point.x = screenCenter.x;
            if (Math.Abs(point.y - screenCenter.y) <= snap)
                point.y = screenCenter.y;
            return point;
        }

        private static Vector2 ApplyCenterSnapToRect(Vector2 topLeft, float width, float height)
        {
            if ((Event.current != null && Event.current.shift) ||
                Plugin.HudCenterSnap == null || !Plugin.HudCenterSnap.Value)
                return topLeft;

            var snap = GetHudSnapPixels();
            var center = new Vector2(topLeft.x + width * 0.5f, topLeft.y + height * 0.5f);
            var screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (Math.Abs(center.x - screenCenter.x) <= snap)
                topLeft.x = screenCenter.x - width * 0.5f;
            if (Math.Abs(center.y - screenCenter.y) <= snap)
                topLeft.y = screenCenter.y - height * 0.5f;
            return topLeft;
        }

        private static float GetHudSnapPixels()
        {
            return Math.Max(0f, Plugin.HudSnapDistance.Value * GetScreenScale());
        }

        private static float GetScreenScale()
        {
            return Mathf.Clamp(Screen.height / 1080f, 0.70f, 1.60f);
        }

        private static Rect EditorBar()
        {
            var width = Mathf.Min(620f, Screen.width - 28f);
            return new Rect((Screen.width - width) * .5f, Screen.height - 64, width, 46);
        }

        private static bool FinishLayoutRequested()
        {
            if (StandaloneSettingsWindow.IsHudEditorPanelOpen || _dragTarget != DragTarget.None) return false;
            var bar = EditorBar();
            var e = Event.current;
            var done = new Rect(bar.xMax - 125, bar.y + 6, 119, 34);
            var clicked = GUI.Button(done, GUIContent.none, GUIStyle.none);
            var enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (!clicked && !enter) return false;
            if (enter) e.Use();
            CancelHudInteraction(true);
            Plugin.HudPositionEditMode.Value = false;
            Plugin.SaveConfig();
            HudEditInputBlocker.RefreshCursorState();
            return true;
        }

        private static void DrawEditorHint()
        {
            if (Event.current.type != EventType.Repaint || _dragTarget != DragTarget.None ||
                StandaloneSettingsWindow.IsHudEditorPanelOpen) return;
            var bar = EditorBar();
            var done = new Rect(bar.xMax - 125, bar.y + 6, 119, 34);
            var ja = LocalizationManager.ActiveLanguageCode == "ja";
            var full = bar.width >= 555 && Plugin.HudClickToSettingsEnabled.Value;
            var hint = ja
                ? (full ? "ドラッグで移動     ホイールで拡縮     クリックで設定" : "ドラッグで移動     ホイールで拡縮")
                : (full ? "Drag to move     Scroll to resize     Click to edit" : "Drag to move     Scroll to resize");
            _editorHintStyle.fontSize = 14;
            _editorHintStyle.clipping = TextClipping.Clip;
            _editorHintStyle.normal.textColor = Color.white;
            DrawSolid(bar, new Color32(24, 25, 29, 249));
            GUI.Label(new Rect(bar.x + 4, bar.y, bar.width - 134, bar.height), hint, _editorHintStyle);
            DrawSolid(done, done.Contains(Event.current.mousePosition) ? Color.white : new Color32(230, 233, 240, 255));
            _editorHintStyle.normal.textColor = new Color32(20, 21, 24, 255);
            GUI.Label(done, ja ? "完了    Enter" : "Done    Enter", _editorHintStyle);
            _editorHintStyle.normal.textColor = Color.white;
            _editorHintStyle.clipping = TextClipping.Overflow;
        }

        private static void DrawElementLabel(Vector2 center, string text, float scale)
        {
            _editorHintStyle.fontSize = Mathf.RoundToInt(9.5f * scale);
            _editorHintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.58f);
            DrawLabelWithOutlineOnly(new Rect(center.x - 90f * scale, center.y - 9f * scale, 180f * scale, 18f * scale), text, _editorHintStyle);
        }
    }
}
