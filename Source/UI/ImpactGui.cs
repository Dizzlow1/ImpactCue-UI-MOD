using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private enum DragTarget
        {
            None,
            StripWeapon, StripName, StripAmmo, StripReserve, StripAmmoType, StripFire,
            StripGrenade, StripGrenadeCount, StripGrenadeName, StripLine, StripFade,
            KillFeed,
            KillFeedKillerIcon,
            KillFeedKillerName,
            KillFeedWeapon,
            KillFeedVictimIcon,
            KillFeedVictimName,
            KillFeedDistance,
            KillFeedHeadshot,
            HitMarker,
            ArmorHitIcon,
            FloatingDamage,
            PlayerStatus,
            PlayerStatusHealthBar,
            PlayerStatusHealthValue,
            PlayerStatusEnergy,
            PlayerStatusHydration,
            PlayerStatusWeight,
            PlayerStatusAmmoCount,
            PlayerStatusAmmoType,
            PlayerStatusFireMode,
            PlayerStatusGrenade,
            PlayerStatusWeaponName,
            PlayerStatusHoldBreath,
            CurrentWeaponHud,
            StaminaHud,
            RaidStats,
            ArmorZonesHud,
            ArmorZonesFront,
            ArmorZonesBack,
            MagazineHud,
            MagazineHudTitle,
            MagazineHudNumbers,
            MagazineHudEquipped,
            MagazineHudLooseAmmo,
            RaidCompass,
            RaidLocationBanner,
            BtrPassengerHud
        }

        private struct VictimHighlightState
        {
            public float AlphaMultiplier;
            public float FlashAmount;
            public float BracketAlpha;
        }

        private static GUIStyle _damageStyle;
        private static GUIStyle _feedNameStyle;
        private static GUIStyle _feedDistanceStyle;
        private static GUIStyle _editorHintStyle;
        private static Font _killFeedFont;
        private static string _appliedKillFeedFontName = string.Empty;
        private static readonly GUIContent MeasureContent = new GUIContent();
        private static float _frameGlobalOpacity = 1f;

        private static DragTarget _dragTarget;
        private static Vector2 _dragLastMouse;
        private static Vector2 _dragStartMouse;
        private static bool _dragMoved;
        private static bool _hudConfigBatchActive;
        private static bool _hudScaleWheelBatchActive;
        private static float _hudScaleWheelLastInputTime;
        private static string _hudClickSearchOverride;
        private const float HudClickDragThreshold = 3f;
        private const float HudScaleWheelSaveDelay = 0.30f;

        internal static void Draw()
        {
            var editing = Plugin.HudPositionEditMode.Value && !StandaloneSettingsWindow.IsOpen;
            if (editing && FinishLayoutRequested()) return;
            BeginHudEditorGuideFrame(editing);

            if (!editing && (_dragTarget != DragTarget.None || _hudConfigBatchActive))
                CancelHudInteraction(true);

            var currentEvent = Event.current;
            FlushHudScaleWheelBatchIfIdle(!editing);
            if (currentEvent != null && !editing && currentEvent.type != EventType.Repaint)
                return;

            var previewing = editing || StandaloneSettingsWindow.Previewing;

            if (!previewing && (!Plugin.ImpactCueEnabled.Value || RaidReadout.Hidden))
            {
                if (_dragTarget != DragTarget.None || _hudConfigBatchActive)
                    CancelHudInteraction(true);
                return;
            }

            if (!previewing && FikaCompatibility.LocalPlayerDeadForHud)
            {
                if (_dragTarget != DragTarget.None || _hudConfigBatchActive)
                    CancelHudInteraction(true);
                return;
            }

            if (!previewing && HudTelemetryRuntime.HudSuppressed)
            {
                if (HudTelemetryRuntime.HudSuppressedByBtr && !HudTelemetryRuntime.HudSuppressedByGameUi)
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.BtrPassenger))
                        DrawBtrPassengerHud(false);

                if (_dragTarget != DragTarget.None || _hudConfigBatchActive)
                    CancelHudInteraction(true);
                return;
            }

            EnsureStyles();
            EnsureKillFeedFont();
            _frameGlobalOpacity = Plugin.GlobalHudOpacity != null ? Mathf.Clamp01(Plugin.GlobalHudOpacity.Value) : 1f;

            var previousDepth = GUI.depth;
            var previousColor = GUI.color;
            var previousBackgroundColor = GUI.backgroundColor;
            var previousContentColor = GUI.contentColor;
            var previousMatrix = GUI.matrix;
            var previousEnabled = GUI.enabled;
            try
            {
                GUI.depth = -1000;
                DrawRaidReadout(editing, previewing);

                using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.RaidLocation))
                    DrawRaidLocationBanner(editing, previewing);
                using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.Crosshair))
                    DrawCrosshair(previewing);

                if (Plugin.EnableHitMarker.Value)
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.HitMarker))
                        DrawHitMarker(editing, previewing);

                if (Plugin.ArmorHitIconEnabled != null && Plugin.ArmorHitIconEnabled.Value)
                {
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.ArmorHitIcon))
                    {
                        if (editing)
                        {
                            ArmorHitIconRenderer.DrawHudEditorPreview();
                            var armorBounds = ArmorHitIconRenderer.GetHudEditorBounds();
                            HandleArmorHitIconDrag(armorBounds);
                            var armorEditorScale = GetScreenScale() *
                                                   (Plugin.GlobalHudScale != null ? Plugin.GlobalHudScale.Value : 1f) *
                                                   (Plugin.ArmorHitIconScale != null ? Plugin.ArmorHitIconScale.Value : 1f);
                            DrawEditOutline(armorBounds, Mathf.Max(0.8f, armorEditorScale));
                            DrawElementLabel(
                                new Vector2(armorBounds.center.x, armorBounds.y - 9f * Mathf.Max(0.8f, armorEditorScale)),
                                "ARMOR HIT",
                                Mathf.Max(0.75f, armorEditorScale));
                        }
                        else
                        {
                            if (previewing) ArmorHitIconRenderer.DrawHudEditorPreview();
                            else ArmorHitIconRenderer.Draw();
                        }
                    }
                }

                if (Plugin.KillEffectEnabled != null && Plugin.KillEffectEnabled.Value)
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.KillEffect))
                        DrawKillEffect(editing, previewing);

                if (Plugin.ShowDamageNumber.Value)
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.FloatingDamage))
                        DrawFloatingDamage(editing, previewing);

                if (Plugin.EnableKillFeed.Value)
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.KillFeed))
                        DrawKillFeed(editing, previewing);

                if (Plugin.PlayerStatusHudEnabled != null && Plugin.PlayerStatusHudEnabled.Value)
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.TacticalHud))
                        DrawPlayerStatusHud(editing, previewing);

                if (Plugin.CurrentWeaponHudEnabled != null && Plugin.CurrentWeaponHudEnabled.Value)
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.CurrentWeapon))
                        DrawCurrentWeaponHud(editing, previewing);

                using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.MagazineHud))
                    DrawMagazineHud(editing, previewing);
                using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.ArmorCondition))
                    DrawArmorZonesHud(editing, previewing);

                if (Plugin.ShouldRenderStaminaHud(editing, previewing))
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.StaminaHud))
                        DrawStaminaHud(editing, previewing);

                if (Plugin.ShouldRenderRaidCompass(editing, previewing))
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.RaidCompass))
                        DrawRaidCompass(editing, previewing);

                if (Plugin.BtrPassengerHudEnabled != null && Plugin.BtrPassengerHudEnabled.Value && previewing)
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.BtrPassenger))
                        DrawBtrPassengerHud(editing, true);

                if (editing)
                {
                    using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.HudEditorOverlays))
                        DrawHudEditorReferenceGuides();
                    DrawEditorHint();
                }
                else
                    _dragTarget = DragTarget.None;
            }
            finally
            {
                GUI.depth = previousDepth;
                GUI.color = previousColor;
                GUI.backgroundColor = previousBackgroundColor;
                GUI.contentColor = previousContentColor;
                GUI.matrix = previousMatrix;
                GUI.enabled = previousEnabled;
            }
        }

        private static Vector2 MeasureText(GUIStyle style, string text)
        {
            MeasureContent.text = text ?? string.Empty;
            return style.CalcSize(MeasureContent);
        }

        private static void EnsureStyles()
        {
            if (_damageStyle != null)
                return;

            _damageStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Overflow
            };

            _feedNameStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip,
                wordWrap = false
            };

            _feedDistanceStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };

            _editorHintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Overflow
            };
        }

        private static void EnsureKillFeedFont()
        {
            var requested = Plugin.KillFeedFontFamily != null
                ? (Plugin.KillFeedFontFamily.Value ?? string.Empty).Trim()
                : string.Empty;
            if (string.Equals(requested, _appliedKillFeedFontName, StringComparison.Ordinal))
                return;

            ReleaseKillFeedFontResources();
            _appliedKillFeedFontName = requested;
            if (string.IsNullOrWhiteSpace(requested) || string.Equals(requested, "Default", StringComparison.OrdinalIgnoreCase))
                return;

            try
            {
                _killFeedFont = Font.CreateDynamicFontFromOSFont(requested, 24);
                if (_killFeedFont != null)
                    _killFeedFont.hideFlags = HideFlags.HideAndDontSave;
            }
            catch (Exception ex)
            {
                _killFeedFont = null;
                Plugin.Debug("Kill Feed font creation failed: " + ex.GetType().Name + ": " + ex.Message);
            }

            _feedNameStyle.font = _killFeedFont;
            _feedDistanceStyle.font = _killFeedFont;
        }

        internal static void ReleaseKillFeedFontResources()
        {
            ClearFeedMeasurements();
            if (_killFeedFont != null)
            {
                try { UnityEngine.Object.Destroy(_killFeedFont); } catch { }
                _killFeedFont = null;
            }
            if (_feedNameStyle != null) _feedNameStyle.font = null;
            if (_feedDistanceStyle != null) _feedDistanceStyle.font = null;
            _appliedKillFeedFontName = string.Empty;
        }
    }
}
