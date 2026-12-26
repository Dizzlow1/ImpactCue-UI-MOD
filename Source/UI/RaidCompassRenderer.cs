using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private struct VisibleCompassMarker
        {
            internal CompassMarkerRecord Marker;
            internal float Delta;
            internal float DistanceSquared;
            internal int Priority;
        }

        private static GUIStyle _compassHeadingStyle;
        private static GUIStyle _compassHeadingValueStyle;
        private static GUIStyle _compassMarkerStyle;
        private static GUIStyle _compassDistanceStyle;
        private static readonly List<VisibleCompassMarker> VisibleCompassMarkers = new List<VisibleCompassMarker>(32);
        private static readonly Comparison<VisibleCompassMarker> VisibleCompassMarkerComparison = CompareVisibleCompassMarkers;
        private static readonly float[,] ArcLaneMarkerX = new float[3, 16];
        private static readonly int[] ArcLaneMarkerCounts = new int[3];
        private static readonly string[] ArcHeadingLabels =
        {
            "000", "045", "090", "135", "180", "225", "270", "315"
        };
        private static readonly string[] FocusRailHeadingLabels =
        {
            "000", "015", "030", "045", "060", "075", "090", "105",
            "120", "135", "150", "165", "180", "195", "210", "225",
            "240", "255", "270", "285", "300", "315", "330", "345"
        };
        private static readonly string[] FocusRailStackLabels =
        {
            string.Empty, string.Empty, "×2", "×3", "×4", "×5", "×6", "×7", "×8",
            "×9", "×10", "×11", "×12", "×13", "×14", "×15", "×16+"
        };
        private static readonly bool[] FocusRailAssigned = new bool[128];
        private static readonly CompassMarkerRecord[] FocusRailSecondaryMarkers = new CompassMarkerRecord[128];
        private static readonly CompassMarkerRecord PreviewExtractMarker = new CompassMarkerRecord { Kind = CompassMarkerKind.Extract, Eligible = true };
        private static readonly CompassMarkerRecord PreviewTransitMarker = new CompassMarkerRecord { Kind = CompassMarkerKind.Transit, Eligible = true };
        private static readonly CompassMarkerRecord PreviewQuestMarker = new CompassMarkerRecord { Kind = CompassMarkerKind.Quest, Eligible = true };
        private static readonly CompassMarkerRecord PreviewAirdropMarker = new CompassMarkerRecord { Kind = CompassMarkerKind.Airdrop, Eligible = true };
        private static readonly CompassMarkerRecord PreviewBtrMarker = new CompassMarkerRecord { Kind = CompassMarkerKind.Btr, Eligible = true };
        private static readonly CompassMarkerRecord PreviewTrainMarker = new CompassMarkerRecord { Kind = CompassMarkerKind.Train, Eligible = true };
        private static CompassMarkerRecord _cachedFocusRailLeftEdgeMarker;
        private static CompassMarkerRecord _cachedFocusRailRightEdgeMarker;
        private static Texture2D _compassArcTexture;
        private static int _lastCompassProjectionFrame = -1;
        private static int _cachedHeadingInt = int.MinValue;
        private static string _cachedHeadingText = "000";
        private static float _displayHeading;
        private static float _lastHeadingRenderTime;
        private static bool _displayHeadingInitialized;
        private static bool _autoFlipInfoAbove;
        private static bool _autoFlipInitialized;
        private static CompassVisualStyle _autoFlipStyle;
        private static int _autoFlipScreenHeight = -1;
        private static string _markerLabelLanguage = string.Empty;
        private static string _markerExtractLabel = "EXTRACT";
        private static string _markerTransitLabel = "TRANSIT";
        private static string _markerQuestLabel = "QUEST";
        private static string _markerAirdropLabel = "AIRDROP";
        private static string _markerBtrLabel = "BTR";
        private static string _markerTrainLabel = "TRAIN";

        private static void DrawRaidCompass(bool editing, bool previewing, bool settingsPreview = false)
        {
            if (!previewing && !HudTelemetryRuntime.CanRenderTacticalHudNow)
                return;

            var data = HudTelemetryRuntime.Snapshot;
            if (!previewing && !data.Valid)
                return;

            var usePreviewData = previewing &&
                                 (settingsPreview || !HudTelemetryRuntime.CanRenderTacticalHudNow || !data.Valid);

            EnsureCompassStyles();
            var scale = GetScreenScale() * Mathf.Max(0.1f, Plugin.GlobalHudScale.Value) * Mathf.Max(0.1f, Plugin.RaidCompassScale.Value);
            var opacity = Mathf.Clamp01(Plugin.RaidCompassOpacity.Value);
            var width = Mathf.Clamp(Plugin.CompassWidth.Value, 360f, 1200f) * scale;
            width = Mathf.Min(width, Screen.width - 20f * scale);
            var visualStyle = Plugin.CompassStyle != null ? Plugin.CompassStyle.Value : CompassVisualStyle.Classic;
            var height = (visualStyle == CompassVisualStyle.Arc ? 230f : visualStyle == CompassVisualStyle.FocusRail ? 188f : 128f) * scale;
            if (_autoFlipScreenHeight != Screen.height || (_autoFlipInitialized && _autoFlipStyle != visualStyle))
            {
                _autoFlipInitialized = false;
                _autoFlipScreenHeight = Screen.height;
            }
            _autoFlipStyle = visualStyle;
            var centerX = Mathf.Clamp01(Plugin.RaidCompassX.Value) * Screen.width;
            var requestedTop = Mathf.Clamp01(Plugin.RaidCompassY.Value) * Screen.height;
            var top = Mathf.Clamp(requestedTop, 0f, Math.Max(0f, Screen.height - height));
            var left = Mathf.Clamp(centerX - width * 0.5f, 0f, Math.Max(0f, Screen.width - width));
            centerX = left + width * 0.5f;
            var bounds = new Rect(left, top, width, height);
            var infoAbove = ShouldPlaceCompassInfoAbove(top, height);
            var heading = usePreviewData ? 35f : GetSmoothedCompassHeading(data.Heading);
            var span = Mathf.Clamp(Plugin.CompassFieldOfView.Value, 90f, 270f);
            var baseColor = WithAlpha(Plugin.CompassColor.Value, opacity);
            var faint = WithAlpha(Plugin.CompassColor.Value, opacity * 0.34f);

            RefreshHeadingText(heading);

            RefreshVisibleCompassMarkers(previewing, data, heading, span, settingsPreview);
            if (visualStyle == CompassVisualStyle.Arc)
                DrawArcCompassVisual(previewing, data, scale, opacity, left, top, width, height, centerX, heading, span, baseColor, faint, infoAbove);
            else if (visualStyle == CompassVisualStyle.FocusRail)
                DrawFocusRailCompassVisual(previewing, data, scale, opacity, left, top, width, height, centerX, heading, span, baseColor, faint, infoAbove);
            else
                DrawClassicCompassVisual(previewing, data, scale, opacity, left, top, width, height, centerX, heading, span, baseColor, faint, infoAbove);

            if (editing)
            {
                DrawEditOutline(bounds, scale);
                HandleRaidCompassDrag(bounds, width);
                DrawElementLabel(new Vector2(bounds.center.x, bounds.yMax + 9f * scale), "RAID COMPASS", scale);
            }
        }

        private static void EnsureCompassStyles()
        {
            if (_compassHeadingStyle != null)
                return;
            _compassHeadingStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            _compassHeadingValueStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            _compassMarkerStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Clip };
            _compassDistanceStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Normal, clipping = TextClipping.Overflow };
        }

        private static void DrawClassicCompassVisual(bool previewing, HudTelemetrySnapshot data, float scale, float opacity, float left, float top, float width, float height, float centerX, float heading, float span, Color baseColor, Color faint, bool infoAbove)
        {
            var infoDirection = infoAbove ? -1f : 1f;
            var lineY = infoAbove ? top + height - 25f * scale : top + 25f * scale;
            DrawSolid(new Rect(left, lineY, width, Mathf.Max(1f, 1f * scale)), faint);

            var firstTick = Mathf.Floor((heading - span * 0.5f) / 15f) * 15f;
            var lastTick = heading + span * 0.5f;
            _compassHeadingStyle.fontSize = Mathf.RoundToInt(11f * scale);
            for (var angle = firstTick; angle <= lastTick + 0.01f; angle += 15f)
            {
                var delta = Mathf.DeltaAngle(heading, Mathf.Repeat(angle, 360f));
                if (Mathf.Abs(delta) > span * 0.5f + 0.1f)
                    continue;

                var px = centerX + (delta / span) * width;
                var normalizedAngle = Mathf.RoundToInt(Mathf.Repeat(angle, 360f));
                var major = normalizedAngle % 45 == 0;
                var tickH = (major ? 9f : 5f) * scale;
                var tickY = infoAbove ? lineY : lineY - tickH;
                DrawSolid(new Rect(px - 0.5f * scale, tickY, Mathf.Max(1f, scale), tickH), major ? baseColor : faint);

                if (major)
                {
                    var label = CardinalLabel(normalizedAngle);
                    if (!string.IsNullOrEmpty(label))
                    {
                        _compassHeadingStyle.normal.textColor = baseColor;
                        var labelY = infoAbove ? lineY + 4f * scale : lineY - 22f * scale;
                        DrawLabelWithOutlineOnly(new Rect(px - 28f * scale, labelY, 56f * scale, 18f * scale), label, _compassHeadingStyle);
                    }
                }
            }

            if (infoAbove)
                DrawTriangleUp(new Vector2(centerX, lineY + 7f * scale), 7f * scale, baseColor);
            else
                DrawTriangleDown(new Vector2(centerX, lineY - 7f * scale), 7f * scale, baseColor);

            _compassHeadingValueStyle.fontSize = Mathf.RoundToInt(9f * scale);
            _compassHeadingValueStyle.normal.textColor = baseColor;
            var headingTextY = infoAbove ? lineY + 10f * scale : lineY - 26f * scale;
            DrawLabelWithOutlineOnly(new Rect(centerX - 24f * scale, headingTextY, 48f * scale, 16f * scale), _cachedHeadingText, _compassHeadingValueStyle);

            var max = previewing ? VisibleCompassMarkers.Count : Mathf.Min(Plugin.CompassMaxMarkers.Value, VisibleCompassMarkers.Count);
            var focusedIndex = FindFocusedVisibleMarkerIndex(4f, VisibleCompassMarkers.Count);
            _compassMarkerStyle.fontSize = Mathf.RoundToInt(9f * scale);
            _compassDistanceStyle.fontSize = Mathf.RoundToInt(8f * scale);

            var drawn = 0;
            if (focusedIndex >= 0 && max > 0)
            {
                DrawClassicVisibleMarker(VisibleCompassMarkers[focusedIndex], drawn % 2, true, data.IsScav, scale, opacity, centerX, width, span, lineY, infoDirection, infoAbove);
                drawn++;
            }

            for (var i = 0; i < VisibleCompassMarkers.Count && drawn < max; i++)
            {
                if (i == focusedIndex)
                    continue;
                DrawClassicVisibleMarker(VisibleCompassMarkers[i], drawn % 2, false, data.IsScav, scale, opacity, centerX, width, span, lineY, infoDirection, infoAbove);
                drawn++;
            }
        }

        private static void DrawClassicVisibleMarker(VisibleCompassMarker visible, int lane, bool focused, bool scav, float scale, float opacity, float centerX, float width, float span, float lineY, float infoDirection, bool infoAbove)
        {
            var marker = visible.Marker;
            if (marker == null)
                return;

            var markerX = centerX + (visible.Delta / span) * width;
            UpdateMarkerDistanceText(marker, visible.DistanceSquared);
            var markerOffset = (19f + lane * 28f) * scale;
            var markerY = lineY + infoDirection * markerOffset;
            var color = MarkerColor(marker, opacity, scav);
            if (focused)
                DrawConfiguredFocusFrame(new Vector2(markerX, markerY), 15f * scale, color, Mathf.Max(1f, 1.25f * scale));
            DrawCompassMarkerIcon(marker, new Vector2(markerX, markerY), focused ? 1.05f * scale : scale, color, scav);
            DrawCompassMarkerText(marker, markerX, markerY, scale, opacity, color, infoAbove);
        }

        private static void DrawFocusRailCompassVisual(bool previewing, HudTelemetrySnapshot data, float scale, float opacity, float left, float top, float width, float height, float centerX, float heading, float span, Color baseColor, Color faint, bool infoAbove)
        {
            var configuredLength = Plugin.CompassFocusRailLength != null
                ? Mathf.Clamp(Plugin.CompassFocusRailLength.Value, 360f, 1100f) * scale
                : 700f * scale;
            var railWidth = Mathf.Min(width, configuredLength);
            var railLeft = centerX - railWidth * 0.5f;
            var railRight = centerX + railWidth * 0.5f;
            var lineY = infoAbove ? top + height - 42f * scale : top + 42f * scale;

            DrawSolid(new Rect(railLeft, lineY, railWidth, Mathf.Max(1f, 1f * scale)), faint);

            _compassHeadingStyle.fontSize = Mathf.RoundToInt(8f * scale);
            _compassHeadingValueStyle.fontSize = Mathf.RoundToInt(10f * scale);
            _compassHeadingValueStyle.normal.textColor = baseColor;
            var headingValueY = infoAbove ? lineY + 22f * scale : lineY - 41f * scale;
            DrawLabelWithOutlineOnly(new Rect(centerX - 28f * scale, headingValueY, 56f * scale, 15f * scale), _cachedHeadingText, _compassHeadingValueStyle);

            var firstTick = Mathf.Floor((heading - span * 0.5f) / 15f) * 15f;
            var lastTick = heading + span * 0.5f;
            for (var angle = firstTick; angle <= lastTick + 0.01f; angle += 15f)
            {
                var wrapped = Mathf.Repeat(angle, 360f);
                var delta = Mathf.DeltaAngle(heading, wrapped);
                if (Mathf.Abs(delta) > span * 0.5f + 0.1f)
                    continue;

                var x = centerX + (delta / span) * railWidth;
                var normalizedAngle = Mathf.RoundToInt(wrapped);
                if (normalizedAngle == 360)
                    normalizedAngle = 0;
                var major = normalizedAngle % 30 == 0;
                var cardinal = normalizedAngle % 90 == 0;
                var tickHeight = (major ? 7f : 4f) * scale;
                var tickY = infoAbove ? lineY : lineY - tickHeight;
                DrawSolid(new Rect(x - 0.5f * scale, tickY, Mathf.Max(1f, scale), tickHeight), major ? baseColor : faint);

                var nearCenterHeading = Mathf.Abs(x - centerX) < 58f * scale;
                if (major && !nearCenterHeading)
                {
                    _compassHeadingStyle.normal.textColor = WithAlpha(Color.white, opacity * 0.76f);
                    var headingIndex = ((normalizedAngle / 15) % FocusRailHeadingLabels.Length + FocusRailHeadingLabels.Length) % FocusRailHeadingLabels.Length;
                    var majorLabelY = infoAbove ? lineY + 6f * scale : lineY - 24f * scale;
                    DrawLabelWithOutlineOnly(new Rect(x - 24f * scale, majorLabelY, 48f * scale, 14f * scale), FocusRailHeadingLabels[headingIndex], _compassHeadingStyle);
                }

                if (cardinal && !nearCenterHeading)
                {
                    var cardinalLabel = CardinalLabel(normalizedAngle);
                    if (!string.IsNullOrEmpty(cardinalLabel))
                    {
                        _compassHeadingStyle.normal.textColor = baseColor;
                        var cardinalY = infoAbove ? lineY + 22f * scale : lineY - 39f * scale;
                        DrawLabelWithOutlineOnly(new Rect(x - 22f * scale, cardinalY, 44f * scale, 14f * scale), cardinalLabel, _compassHeadingStyle);
                    }
                }
            }

            DrawConfiguredFocusFrame(new Vector2(centerX, lineY), 7.0f * scale, baseColor, Mathf.Max(1f, 1.05f * scale));

            var visibleCount = Mathf.Min(VisibleCompassMarkers.Count, FocusRailAssigned.Length);
            for (var i = 0; i < visibleCount; i++)
            {
                FocusRailAssigned[i] = false;
                FocusRailSecondaryMarkers[i] = null;
            }

            var focusAngle = Plugin.CompassFocusRailFocusAngle != null
                ? Mathf.Clamp(Plugin.CompassFocusRailFocusAngle.Value, 1f, 12f)
                : 4f;
            var markerSpacing = Plugin.CompassFocusRailMarkerSpacing != null
                ? Mathf.Clamp(Plugin.CompassFocusRailMarkerSpacing.Value, 24f, 100f) * scale
                : 46f * scale;
            var stackEnabled = Plugin.CompassFocusRailStackNearbyMarkers == null || Plugin.CompassFocusRailStackNearbyMarkers.Value;
            var maxMarkers = previewing ? visibleCount : Mathf.Min(Plugin.CompassMaxMarkers.Value, visibleCount);

            var focusedIndex = -1;
            var focusedAbsDelta = float.MaxValue;
            for (var i = 0; i < visibleCount; i++)
            {
                var absDelta = Mathf.Abs(VisibleCompassMarkers[i].Delta);
                if (absDelta <= focusAngle && absDelta < focusedAbsDelta)
                {
                    focusedAbsDelta = absDelta;
                    focusedIndex = i;
                }
            }

            if (previewing && focusedIndex < 0)
            {
                for (var i = 0; i < visibleCount; i++)
                {
                    var absDelta = Mathf.Abs(VisibleCompassMarkers[i].Delta);
                    if (absDelta < focusedAbsDelta)
                    {
                        focusedAbsDelta = absDelta;
                        focusedIndex = i;
                    }
                }
            }

            var drawnGroups = 0;
            if (focusedIndex >= 0 && maxMarkers > 0)
            {
                var stackCount = AssignFocusRailGroup(focusedIndex, visibleCount, centerX, railWidth, span, markerSpacing, stackEnabled);
                DrawFocusRailMarker(VisibleCompassMarkers[focusedIndex], focusedIndex, true, stackCount, data.IsScav, scale, opacity, top, centerX, railWidth, span, lineY, infoAbove);
                drawnGroups++;
            }

            for (var i = 0; i < visibleCount && drawnGroups < maxMarkers; i++)
            {
                if (FocusRailAssigned[i])
                    continue;
                var stackCount = AssignFocusRailGroup(i, visibleCount, centerX, railWidth, span, markerSpacing, stackEnabled);
                DrawFocusRailMarker(VisibleCompassMarkers[i], i, false, stackCount, data.IsScav, scale, opacity, top, centerX, railWidth, span, lineY, infoAbove);
                drawnGroups++;
            }

            if (Plugin.CompassFocusRailShowEdgeIndicators == null || Plugin.CompassFocusRailShowEdgeIndicators.Value)
                DrawFocusRailEdgeIndicators(previewing, data, heading, span, scale, opacity, railLeft, railRight, lineY, infoAbove);

            if (focusedIndex >= 0)
                DrawFocusRailDetail(VisibleCompassMarkers[focusedIndex], data, scale, opacity, top, centerX, lineY, infoAbove);
        }

        private static int AssignFocusRailGroup(int primaryIndex, int visibleCount, float centerX, float railWidth, float span, float spacing, bool stackEnabled)
        {
            if (primaryIndex < 0 || primaryIndex >= visibleCount)
                return 0;

            FocusRailAssigned[primaryIndex] = true;
            FocusRailSecondaryMarkers[primaryIndex] = null;
            if (!stackEnabled)
                return 1;

            var primaryX = centerX + (VisibleCompassMarkers[primaryIndex].Delta / span) * railWidth;
            var count = 1;
            for (var i = 0; i < visibleCount; i++)
            {
                if (i == primaryIndex || FocusRailAssigned[i])
                    continue;
                var markerX = centerX + (VisibleCompassMarkers[i].Delta / span) * railWidth;
                if (Mathf.Abs(markerX - primaryX) > spacing)
                    continue;
                FocusRailAssigned[i] = true;
                count++;

                var groupedMarker = VisibleCompassMarkers[i].Marker;
                if (groupedMarker != null && FocusRailSecondaryMarkers[primaryIndex] == null)
                    FocusRailSecondaryMarkers[primaryIndex] = groupedMarker;
            }
            return count;
        }

        private static void DrawFocusRailMarker(VisibleCompassMarker visible, int groupIndex, bool focused, int stackCount, bool scav, float scale, float opacity, float top, float centerX, float railWidth, float span, float lineY, bool infoAbove)
        {
            var marker = visible.Marker;
            if (marker == null)
                return;

            UpdateMarkerDistanceText(marker, visible.DistanceSquared);
            var markerX = centerX + (visible.Delta / span) * railWidth;
            var markerY = lineY + (infoAbove ? -30f : 30f) * scale;
            var color = MarkerColor(marker, opacity, scav);

            if (focused)
            {
                DrawConfiguredFocusFrame(new Vector2(markerX, markerY), 15f * scale, color, Mathf.Max(1f, 1.35f * scale));
            }

            DrawCompassMarkerIcon(marker, new Vector2(markerX, markerY), focused ? 0.92f * scale : 0.80f * scale, color, scav);

            if (stackCount > 1)
            {
                var stackIndex = Mathf.Clamp(stackCount, 2, FocusRailStackLabels.Length - 1);
                _compassDistanceStyle.fontSize = Mathf.RoundToInt(8f * scale);
                _compassDistanceStyle.normal.textColor = WithAlpha(Color.white, opacity * 0.88f);
                DrawLabelWithOutlineOnly(new Rect(markerX + 11f * scale, markerY - 20f * scale, 28f * scale, 14f * scale), FocusRailStackLabels[stackIndex], _compassDistanceStyle);

                if (groupIndex >= 0 && groupIndex < FocusRailSecondaryMarkers.Length && FocusRailSecondaryMarkers[groupIndex] != null)
                {
                    var secondaryMarker = FocusRailSecondaryMarkers[groupIndex];
                    var secondaryColor = MarkerColor(secondaryMarker, opacity * 0.96f, scav);
                    DrawCompassMarkerIcon(secondaryMarker, new Vector2(markerX + 42f * scale, markerY - 13f * scale), 0.42f * scale, secondaryColor, scav);
                }
            }

            var showDistance = Plugin.CompassShowDistances.Value &&
                               (Plugin.CompassFocusRailShowDistance == null || Plugin.CompassFocusRailShowDistance.Value);
            if (showDistance)
            {
                _compassDistanceStyle.fontSize = Mathf.RoundToInt(8f * scale);
                _compassDistanceStyle.normal.textColor = WithAlpha(color, opacity * 0.88f);
                var distanceY = markerY + (infoAbove ? -27f : 13f) * scale;
                DrawLabelWithOutlineOnly(new Rect(markerX - 34f * scale, distanceY, 68f * scale, 14f * scale), marker.CachedDistanceText, _compassDistanceStyle);
            }
        }

        private static void DrawFocusRailDetail(VisibleCompassMarker visible, HudTelemetrySnapshot data, float scale, float opacity, float top, float centerX, float lineY, bool infoAbove)
        {
            var marker = visible.Marker;
            if (marker == null)
                return;

            var color = MarkerColor(marker, opacity, data.IsScav);
            var typeLabel = MarkerTypeLabel(marker.Kind);
            var hasActualName = !string.IsNullOrWhiteSpace(marker.Name) && !IsGenericMarkerName(marker.Kind, marker.Name, typeLabel);
            var showName = Plugin.CompassShowMarkerNames.Value &&
                           (Plugin.CompassFocusRailShowFocusName == null || Plugin.CompassFocusRailShowFocusName.Value);
            var nameSource = showName && hasActualName ? marker.Name : typeLabel;
            var name = GetCachedMarkerName(marker, nameSource, 38);

            var typeY = lineY + (infoAbove ? -66f : 66f) * scale;
            var nameY = lineY + (infoAbove ? -86f : 82f) * scale;
            var infoY = lineY + (infoAbove ? (showName ? -110f : -86f) : (showName ? 106f : 88f)) * scale;

            _compassMarkerStyle.fontSize = Mathf.RoundToInt(8f * scale);
            _compassMarkerStyle.normal.textColor = WithAlpha(color, opacity * 0.88f);
            DrawLabelWithOutlineOnly(new Rect(centerX - 90f * scale, typeY, 180f * scale, 15f * scale), typeLabel, _compassMarkerStyle);

            if (showName)
            {
                var originalFontSize = _compassMarkerStyle.fontSize;
                _compassMarkerStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(10f * scale * GetMarkerNameScale(marker.Kind)));
                _compassMarkerStyle.normal.textColor = WithAlpha(Color.white, opacity * 0.96f);
                try
                {
                    DrawLabelWithOutlineOnly(new Rect(centerX - 190f * scale, nameY, 380f * scale, 20f * scale), name, _compassMarkerStyle);
                }
                finally
                {
                    _compassMarkerStyle.fontSize = originalFontSize;
                }
            }

            var showDistance = Plugin.CompassShowDistances.Value &&
                               (Plugin.CompassFocusRailShowDistance == null || Plugin.CompassFocusRailShowDistance.Value);
            var showVertical = Plugin.CompassFocusRailShowVerticalDelta != null &&
                               Plugin.CompassFocusRailShowVerticalDelta.Value && data.Valid;

            var verticalText = showVertical
                ? GetCachedMarkerVerticalText(marker, data.PlayerPosition.y)
                : string.Empty;

            if (showDistance)
                UpdateMarkerDistanceText(marker, visible.DistanceSquared);

            _compassDistanceStyle.fontSize = Mathf.RoundToInt(9f * scale);
            _compassDistanceStyle.normal.textColor = WithAlpha(Color.white, opacity * 0.84f);

            if (showDistance && !string.IsNullOrEmpty(verticalText))
            {
                DrawLabelWithOutlineOnly(new Rect(centerX - 82f * scale, infoY, 72f * scale, 15f * scale), marker.CachedDistanceText, _compassDistanceStyle);
                _compassDistanceStyle.fontSize = Mathf.RoundToInt(8f * scale);
                _compassDistanceStyle.normal.textColor = WithAlpha(Color.white, opacity * 0.70f);
                DrawLabelWithOutlineOnly(new Rect(centerX + 10f * scale, infoY, 72f * scale, 15f * scale), verticalText, _compassDistanceStyle);
            }
            else if (showDistance)
            {
                DrawLabelWithOutlineOnly(new Rect(centerX - 50f * scale, infoY, 100f * scale, 15f * scale), marker.CachedDistanceText, _compassDistanceStyle);
            }
            else if (!string.IsNullOrEmpty(verticalText))
            {
                _compassDistanceStyle.fontSize = Mathf.RoundToInt(8f * scale);
                _compassDistanceStyle.normal.textColor = WithAlpha(Color.white, opacity * 0.70f);
                DrawLabelWithOutlineOnly(new Rect(centerX - 50f * scale, infoY, 100f * scale, 15f * scale), verticalText, _compassDistanceStyle);
            }
        }

        private static void DrawFocusRailEdgeIndicators(bool previewing, HudTelemetrySnapshot data, float heading, float span, float scale, float opacity, float railLeft, float railRight, float lineY, bool infoAbove)
        {
            if (previewing)
                return;

            CompassMarkerRecord leftMarker;
            CompassMarkerRecord rightMarker;
            FindFocusRailEdgeMarkers(data, heading, span, out leftMarker, out rightMarker);

            var indicatorY = lineY + (infoAbove ? -30f : 30f) * scale;
            if (leftMarker != null)
                DrawFocusRailEdgeIndicator(leftMarker, true, data.IsScav, scale, opacity, railLeft, indicatorY);
            if (rightMarker != null)
                DrawFocusRailEdgeIndicator(rightMarker, false, data.IsScav, scale, opacity, railRight, indicatorY);
        }

        private static void FindFocusRailEdgeMarkers(HudTelemetrySnapshot data, float heading, float span, out CompassMarkerRecord leftMarker, out CompassMarkerRecord rightMarker)
        {
            leftMarker = _cachedFocusRailLeftEdgeMarker;
            rightMarker = _cachedFocusRailRightEdgeMarker;
        }

        private static void DrawFocusRailEdgeIndicator(CompassMarkerRecord marker, bool leftSide, bool scav, float scale, float opacity, float railEdgeX, float lineY)
        {
            var color = MarkerColor(marker, opacity, scav);
            var chevronX = railEdgeX + (leftSide ? 7f : -7f) * scale;
            var iconX = railEdgeX + (leftSide ? 20f : -20f) * scale;
            var half = 5f * scale;
            var a = new Vector2(chevronX + (leftSide ? half : -half), lineY - half);
            var b = new Vector2(chevronX + (leftSide ? -half : half), lineY);
            var c = new Vector2(chevronX + (leftSide ? half : -half), lineY + half);
            DrawLineSegment(a, b, Mathf.Max(1f, 1.2f * scale), color);
            DrawLineSegment(b, c, Mathf.Max(1f, 1.2f * scale), color);
            DrawCompassMarkerIcon(marker, new Vector2(iconX, lineY), 0.60f * scale, color, scav);
        }

        private static void DrawArcCompassVisual(bool previewing, HudTelemetrySnapshot data, float scale, float opacity, float left, float top, float width, float height, float centerX, float heading, float span, Color baseColor, Color faint, bool infoAbove)
        {

            var arcTop = infoAbove ? top + height - 96f * scale : top;
            var arcCenter = new Vector2(centerX, arcTop + 70f * scale);
            var radiusX = width * 0.47f;
            var radiusY = 31f * scale;
            const float arcStart = 205f;
            const float arcEnd = 335f;

            DrawSmoothArcTexture(left, arcTop, width, scale, baseColor);

            var firstTick = Mathf.Floor((heading - span * 0.5f) / 15f) * 15f;
            var lastTick = heading + span * 0.5f;
            _compassHeadingStyle.fontSize = Mathf.RoundToInt(9f * scale);
            _compassHeadingValueStyle.fontSize = Mathf.RoundToInt(10f * scale);

            _compassHeadingValueStyle.normal.textColor = baseColor;
            DrawLabelWithOutlineOnly(
                new Rect(centerX - 30f * scale, arcTop + 4f * scale, 60f * scale, 16f * scale),
                _cachedHeadingText,
                _compassHeadingValueStyle);

            var centerArcPoint = ArcPoint(arcCenter, radiusX, radiusY, 270f);
            DrawConfiguredFocusFrame(
                new Vector2(centerX, centerArcPoint.y - 8f * scale),
                6.5f * scale,
                baseColor,
                Mathf.Max(1f, 1.05f * scale));

            for (var angle = firstTick; angle <= lastTick + 0.01f; angle += 15f)
            {
                var wrapped = Mathf.Repeat(angle, 360f);
                var delta = Mathf.DeltaAngle(heading, wrapped);
                if (Mathf.Abs(delta) > span * 0.5f + 0.1f)
                    continue;

                var normalized = Mathf.InverseLerp(-span * 0.5f, span * 0.5f, delta);
                var arcDeg = Mathf.Lerp(arcStart, arcEnd, normalized);
                var normalizedAngle = Mathf.RoundToInt(wrapped);
                if (normalizedAngle == 360)
                    normalizedAngle = 0;

                var major45 = normalizedAngle % 45 == 0;
                var cardinal90 = normalizedAngle % 90 == 0;
                var tickLen = (major45 ? 8f : 4f) * scale;
                DrawArcTick(
                    arcCenter,
                    radiusX,
                    radiusY,
                    arcDeg,
                    tickLen,
                    major45 ? baseColor : faint,
                    Mathf.Max(1f, (major45 ? 1.1f : 0.9f) * scale));

                if (!major45)
                    continue;

                var arcPoint = ArcPoint(arcCenter, radiusX, radiusY, arcDeg);
                if (Mathf.Abs(delta) > 7.5f)
                {
                    _compassHeadingValueStyle.normal.textColor = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * 0.84f);
                    DrawLabelWithOutlineOnly(
                        new Rect(arcPoint.x - 21f * scale, arcPoint.y - 2f * scale, 42f * scale, 15f * scale),
                        ArcHeadingLabels[(normalizedAngle / 45) & 7],
                        _compassHeadingValueStyle);
                }

                if (cardinal90)
                {
                    var cardinal = CardinalLabel(normalizedAngle);
                    if (!string.IsNullOrEmpty(cardinal))
                    {
                        _compassHeadingStyle.normal.textColor = baseColor;
                        DrawLabelWithOutlineOnly(
                            new Rect(arcPoint.x - 18f * scale, arcPoint.y - 22f * scale, 36f * scale, 16f * scale),
                            cardinal,
                            _compassHeadingStyle);
                    }
                }
            }

            var max = previewing ? Mathf.Min(VisibleCompassMarkers.Count, 16) : Mathf.Min(Plugin.CompassMaxMarkers.Value, 16);
            _compassMarkerStyle.fontSize = Mathf.RoundToInt(8f * scale);
            _compassDistanceStyle.fontSize = Mathf.RoundToInt(8f * scale);

            ArcLaneMarkerCounts[0] = 0;
            ArcLaneMarkerCounts[1] = 0;
            ArcLaneMarkerCounts[2] = 0;

            var focusedIndex = -1;
            var focusedAbsDelta = Plugin.CompassArcFocusAngle != null
                ? Mathf.Clamp(Plugin.CompassArcFocusAngle.Value, 1f, 12f)
                : 4f;
            for (var i = 0; i < VisibleCompassMarkers.Count; i++)
            {
                var absDelta = Mathf.Abs(VisibleCompassMarkers[i].Delta);
                if (absDelta <= focusedAbsDelta)
                {
                    focusedAbsDelta = absDelta;
                    focusedIndex = i;
                }
            }

            var drawnMarkers = 0;
            if (focusedIndex >= 0 && max > 0)
            {
                if (DrawArcVisibleMarker(
                        VisibleCompassMarkers[focusedIndex],
                        true,
                        data.IsScav,
                        scale,
                        opacity,
                        arcTop,
                        span,
                        arcCenter,
                        radiusX,
                        radiusY,
                        arcStart,
                        arcEnd,
                        infoAbove))
                    drawnMarkers++;
            }

            for (var i = 0; i < VisibleCompassMarkers.Count && drawnMarkers < max; i++)
            {
                if (i == focusedIndex)
                    continue;

                if (DrawArcVisibleMarker(
                        VisibleCompassMarkers[i],
                        false,
                        data.IsScav,
                        scale,
                        opacity,
                        arcTop,
                        span,
                        arcCenter,
                        radiusX,
                        radiusY,
                        arcStart,
                        arcEnd,
                        infoAbove))
                    drawnMarkers++;
            }

            if (focusedIndex >= 0 && Plugin.CompassShowMarkerNames.Value)
            {
                var focusedMarker = VisibleCompassMarkers[focusedIndex].Marker;
                var focusedType = MarkerTypeLabel(focusedMarker.Kind);
                var focusedNameSource = !string.IsNullOrWhiteSpace(focusedMarker.Name) &&
                                        !IsGenericMarkerName(focusedMarker.Kind, focusedMarker.Name, focusedType)
                    ? focusedMarker.Name
                    : focusedType;
                var focusedName = GetCachedMarkerName(focusedMarker, focusedNameSource, 32);

                _compassMarkerStyle.normal.textColor = WithAlpha(Color.white, opacity * 0.94f);
                var originalMarkerFontSize = _compassMarkerStyle.fontSize;
                _compassMarkerStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(originalMarkerFontSize * GetMarkerNameScale(focusedMarker.Kind)));
                try
                {
                    DrawLabelWithOutlineOnly(
                        new Rect(centerX - 170f * scale, infoAbove ? arcTop - 88f * scale : top + 172f * scale, 340f * scale, 22f * scale),
                        focusedName,
                        _compassMarkerStyle);
                }
                finally
                {
                    _compassMarkerStyle.fontSize = originalMarkerFontSize;
                }
            }
        }

        private static bool DrawArcVisibleMarker(VisibleCompassMarker visible, bool focused, bool scav, float scale, float opacity, float arcTop, float span, Vector2 arcCenter, float radiusX, float radiusY, float arcStart, float arcEnd, bool infoAbove)
        {
            var marker = visible.Marker;
            if (marker == null)
                return false;

            UpdateMarkerDistanceText(marker, visible.DistanceSquared);
            var normalized = Mathf.InverseLerp(-span * 0.5f, span * 0.5f, visible.Delta);
            var arcDeg = Mathf.Lerp(arcStart, arcEnd, normalized);
            var arcPoint = ArcPoint(arcCenter, radiusX, radiusY, arcDeg);
            var lane = FindAvailableArcMarkerLane(arcPoint.x, scale, focused);
            if (lane < 0)
                return false;

            RememberArcMarkerLane(lane, arcPoint.x);
            var laneSpacing = Plugin.CompassArcLaneSpacing != null
                ? Mathf.Clamp(Plugin.CompassArcLaneSpacing.Value, 28f, 64f)
                : 42f;
            var markerCenter = new Vector2(
                arcPoint.x,
                infoAbove
                    ? arcTop - (18f + lane * laneSpacing) * scale
                    : arcTop + (78f + lane * laneSpacing) * scale);
            var color = MarkerColor(marker, opacity, scav);
            DrawCompassMarkerCard(marker, markerCenter, scale, opacity, color, focused, scav, infoAbove);
            return true;
        }

        private static int FindAvailableArcMarkerLane(float markerX, float scale, bool focused)
        {
            var baseSpacing = Plugin.CompassArcMarkerSpacing != null
                ? Mathf.Clamp(Plugin.CompassArcMarkerSpacing.Value, 28f, 80f)
                : 44f;
            var spacing = (focused ? Mathf.Max(baseSpacing, baseSpacing + 8f) : baseSpacing) * scale;
            for (var lane = 0; lane < 3; lane++)
            {
                var count = ArcLaneMarkerCounts[lane];
                var blocked = false;
                for (var i = 0; i < count; i++)
                {
                    if (Mathf.Abs(ArcLaneMarkerX[lane, i] - markerX) < spacing)
                    {
                        blocked = true;
                        break;
                    }
                }

                if (!blocked)
                    return lane;
            }

            return -1;
        }

        private static void RememberArcMarkerLane(int lane, float markerX)
        {
            if (lane < 0 || lane >= 3)
                return;
            var count = ArcLaneMarkerCounts[lane];
            if (count >= 16)
                return;
            ArcLaneMarkerX[lane, count] = markerX;
            ArcLaneMarkerCounts[lane] = count + 1;
        }

        private static string GetCachedMarkerVerticalText(CompassMarkerRecord marker, float playerY)
        {
            if (marker == null)
                return string.Empty;

            var deltaY = marker.Position.y - playerY;
            var direction = Mathf.Abs(deltaY) >= 1.5f ? (deltaY > 0f ? 1 : -1) : 0;
            var meters = direction == 0 ? 0 : Mathf.RoundToInt(Mathf.Abs(deltaY));
            if (marker.CachedVerticalDirection != direction || marker.CachedVerticalMeters != meters)
            {
                marker.CachedVerticalDirection = direction;
                marker.CachedVerticalMeters = meters;
                marker.CachedVerticalText = direction == 0
                    ? string.Empty
                    : HudNumericTextCache.Vertical(meters, direction);
            }

            return marker.CachedVerticalText;
        }

        private static string GetCachedMarkerName(CompassMarkerRecord marker, string source, int maxLength)
        {
            if (marker == null)
                return source ?? string.Empty;

            source = source ?? string.Empty;
            if (maxLength == 38)
            {
                if (!string.Equals(marker.CachedName38Source, source, StringComparison.Ordinal))
                {
                    marker.CachedName38Source = source;
                    marker.CachedName38Text = source.Length > 38 ? source.Substring(0, 37) + "…" : source;
                }
                return marker.CachedName38Text;
            }

            if (maxLength == 32)
            {
                if (!string.Equals(marker.CachedName32Source, source, StringComparison.Ordinal))
                {
                    marker.CachedName32Source = source;
                    marker.CachedName32Text = source.Length > 32 ? source.Substring(0, 31) + "…" : source;
                }
                return marker.CachedName32Text;
            }

            return source.Length > maxLength && maxLength > 1
                ? source.Substring(0, maxLength - 1) + "…"
                : source;
        }

        private static void UpdateMarkerDistanceText(CompassMarkerRecord marker, float distanceSquared)
        {
            var distanceMeters = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f, distanceSquared)));
            if (marker.CachedDistanceMeters != distanceMeters)
            {
                marker.CachedDistanceMeters = distanceMeters;
                marker.CachedDistanceText = HudNumericTextCache.Meters(distanceMeters);
            }
        }

        private static float GetMarkerNameScale(CompassMarkerKind kind)
        {
            switch (kind)
            {
                case CompassMarkerKind.Extract:
                    return Plugin.CompassExtractMarkerNameSize != null
                        ? Mathf.Clamp(Plugin.CompassExtractMarkerNameSize.Value, 0.60f, 2.00f)
                        : 1.00f;
                case CompassMarkerKind.Transit:
                    return Plugin.CompassTransitMarkerNameSize != null
                        ? Mathf.Clamp(Plugin.CompassTransitMarkerNameSize.Value, 0.60f, 2.00f)
                        : 1.00f;
                case CompassMarkerKind.Quest:
                    return Plugin.CompassQuestMarkerNameSize != null
                        ? Mathf.Clamp(Plugin.CompassQuestMarkerNameSize.Value, 0.60f, 2.00f)
                        : 1.00f;
                default:
                    return 1.00f;
            }
        }

        private static void DrawCompassMarkerText(CompassMarkerRecord marker, float markerX, float markerY, float scale, float opacity, Color color, bool infoAbove)
        {
            var typeLabel = MarkerTypeLabel(marker.Kind);
            var hasActualName = !string.IsNullOrWhiteSpace(marker.Name) && !IsGenericMarkerName(marker.Kind, marker.Name, typeLabel);
            var showActualName = Plugin.CompassShowMarkerNames.Value;
            var label = showActualName && hasActualName ? marker.Name : typeLabel;
            _compassMarkerStyle.normal.textColor = color;
            var originalMarkerFontSize = _compassMarkerStyle.fontSize;
            _compassMarkerStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(originalMarkerFontSize * GetMarkerNameScale(marker.Kind)));
            try
            {
                var labelY = markerY + (infoAbove ? -31f : 11f) * scale;
                DrawLabelWithOutlineOnly(new Rect(markerX - 110f * scale, labelY, 220f * scale, 20f * scale), label, _compassMarkerStyle);
            }
            finally
            {
                _compassMarkerStyle.fontSize = originalMarkerFontSize;
            }
            if (Plugin.CompassShowDistances.Value)
            {
                _compassDistanceStyle.normal.textColor = WithAlpha(Color.white, opacity * 0.80f);
                var distanceY = markerY + (infoAbove ? -45f : 24f) * scale;
                DrawLabelWithOutlineOnly(new Rect(markerX - 58f * scale, distanceY, 116f * scale, 15f * scale), marker.CachedDistanceText, _compassDistanceStyle);
            }
        }

        private static void DrawCompassMarkerCard(CompassMarkerRecord marker, Vector2 markerCenter, float scale, float opacity, Color color, bool focused, bool scav, bool infoAbove)
        {
            var tileSize = (focused ? 32f : 28f) * scale;
            var tile = new Rect(
                markerCenter.x - tileSize * 0.5f,
                markerCenter.y - tileSize * 0.5f,
                tileSize,
                tileSize);

            DrawSolid(tile, WithAlpha(Color.black, opacity * (focused ? 0.32f : 0.24f)));
            if (focused)
                DrawConfiguredFocusFrame(markerCenter, tileSize * 0.56f, WithAlpha(color, opacity), Mathf.Max(1f, 1.45f * scale));
            else
                DrawOutlineRect(tile, Mathf.Max(1f, 1.0f * scale), WithAlpha(color, opacity));

            var iconInset = (focused ? 6f : 4.5f) * scale;
            var iconRect = new Rect(
                tile.x + iconInset,
                tile.y + iconInset,
                Mathf.Max(1f, tile.width - iconInset * 2f),
                Mathf.Max(1f, tile.height - iconInset * 2f));
            DrawCompassMarkerIcon(marker, iconRect.center, iconRect.width / 18f, color, scav);

            if (Plugin.CompassShowDistances.Value)
            {
                _compassDistanceStyle.normal.textColor = new Color(color.r, color.g, color.b, color.a * 0.96f);
                DrawLabelWithOutlineOnly(
                    new Rect(markerCenter.x - 30f * scale, infoAbove ? tile.yMin - 15f * scale : tile.yMax + 2f * scale, 60f * scale, 13f * scale),
                    marker.CachedDistanceText,
                    _compassDistanceStyle);
            }
        }

        private static void DrawSmoothArcTexture(float left, float top, float width, float scale, Color baseColor)
        {
            EnsureCompassArcTexture();
            if (_compassArcTexture == null)
                return;

            var rect = new Rect(left, top, width, 96f * scale);
            var previous = GUI.color;
            try
            {
                GUI.color = new Color(0f, 0f, 0f, baseColor.a * 0.22f);
                GUI.DrawTexture(new Rect(rect.x, rect.y + 1f * scale, rect.width, rect.height), _compassArcTexture, ScaleMode.StretchToFill, true);
                GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * 0.90f);
                GUI.DrawTexture(rect, _compassArcTexture, ScaleMode.StretchToFill, true);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        internal static void ReleaseRaidCompassResources()
        {
            if (_compassArcTexture == null)
                return;

            try { UnityEngine.Object.Destroy(_compassArcTexture); } catch { }
            _compassArcTexture = null;
        }

        private static void EnsureCompassArcTexture()
        {
            if (_compassArcTexture != null)
                return;

            const int textureWidth = 1024;
            const int textureHeight = 96;
            const float centerX = textureWidth * 0.5f;
            const float centerY = 70f;
            const float radiusX = textureWidth * 0.47f;
            const float radiusY = 31f;
            const float startDeg = 205f;
            const float endDeg = 335f;
            const int samples = 1536;
            const float brushRadius = 1.35f;

            var pixels = new Color32[textureWidth * textureHeight];
            for (var sample = 0; sample <= samples; sample++)
            {
                var t = sample / (float)samples;
                var degrees = Mathf.Lerp(startDeg, endDeg, t);
                var radians = degrees * Mathf.Deg2Rad;
                var x = centerX + Mathf.Cos(radians) * radiusX;

                var screenY = centerY + Mathf.Sin(radians) * radiusY;
                var y = (textureHeight - 1f) - screenY;
                var minX = Mathf.Max(0, Mathf.FloorToInt(x - 2f));
                var maxX = Mathf.Min(textureWidth - 1, Mathf.CeilToInt(x + 2f));
                var minY = Mathf.Max(0, Mathf.FloorToInt(y - 2f));
                var maxY = Mathf.Min(textureHeight - 1, Mathf.CeilToInt(y + 2f));

                for (var py = minY; py <= maxY; py++)
                {
                    for (var px = minX; px <= maxX; px++)
                    {
                        var dx = (px + 0.5f) - x;
                        var dy = (py + 0.5f) - y;
                        var distance = Mathf.Sqrt(dx * dx + dy * dy);
                        var alpha = Mathf.Clamp01(brushRadius + 0.85f - distance);
                        if (alpha <= 0f)
                            continue;

                        var index = py * textureWidth + px;
                        var alphaByte = (byte)Mathf.RoundToInt(alpha * 255f);
                        if (alphaByte > pixels[index].a)
                            pixels[index] = new Color32(255, 255, 255, alphaByte);
                    }
                }
            }

            _compassArcTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false)
            {
                name = "ImpactCue_CompassArcAA",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            _compassArcTexture.SetPixels32(pixels);
            _compassArcTexture.Apply(false, true);
        }

        private static Vector2 ArcPoint(Vector2 center, float radiusX, float radiusY, float degrees)
        {
            var rad = degrees * Mathf.Deg2Rad;
            return new Vector2(center.x + Mathf.Cos(rad) * radiusX, center.y + Mathf.Sin(rad) * radiusY);
        }

        private static void DrawArcTick(Vector2 center, float radiusX, float radiusY, float degrees, float tickLength, Color color, float thickness)
        {
            var outer = ArcPoint(center, radiusX, radiusY, degrees);
            var inner = ArcPoint(center, Mathf.Max(1f, radiusX - tickLength), Mathf.Max(1f, radiusY - tickLength * 0.7f), degrees);
            DrawLineSegment(inner, outer, thickness, color);
        }

        private static bool ShouldPlaceCompassInfoAbove(float top, float height)
        {
            if (Plugin.CompassAutoFlipVerticalLayout != null && Plugin.CompassAutoFlipVerticalLayout.Value)
            {
                var normalizedCenterY = (top + height * 0.5f) / Mathf.Max(1f, Screen.height);
                if (!_autoFlipInitialized)
                {
                    _autoFlipInfoAbove = normalizedCenterY >= 0.55f;
                    _autoFlipInitialized = true;
                }
                else if (_autoFlipInfoAbove)
                {

                    if (normalizedCenterY <= 0.52f)
                        _autoFlipInfoAbove = false;
                }
                else if (normalizedCenterY >= 0.58f)
                {

                    _autoFlipInfoAbove = true;
                }

                return _autoFlipInfoAbove;
            }

            _autoFlipInitialized = false;
            return Plugin.CompassManualInfoSide != null &&
                   Plugin.CompassManualInfoSide.Value == CompassInfoSide.Above;
        }

        private static int FindFocusedVisibleMarkerIndex(float maxAngle, int maxCount)
        {
            var count = Mathf.Min(Mathf.Max(0, maxCount), VisibleCompassMarkers.Count);
            var bestIndex = -1;
            var bestDelta = Mathf.Max(0.1f, maxAngle);
            for (var i = 0; i < count; i++)
            {
                var delta = Mathf.Abs(VisibleCompassMarkers[i].Delta);
                if (delta <= bestDelta)
                {
                    bestDelta = delta;
                    bestIndex = i;
                }
            }
            return bestIndex;
        }

        private static void DrawConfiguredFocusFrame(Vector2 center, float size, Color color, float thickness)
        {
            var style = Plugin.CompassFocusFrameStyleSetting != null
                ? Plugin.CompassFocusFrameStyleSetting.Value
                : CompassFocusFrameStyle.Bracket;
            switch (style)
            {
                case CompassFocusFrameStyle.None:
                    return;
                case CompassFocusFrameStyle.Diamond:
                    DrawDiamond(center, size, color, thickness);
                    return;
                default:
                    DrawFocusBrackets(center, size, Mathf.Max(2f, size * 0.42f), color, thickness);
                    return;
            }
        }

        private static void DrawFocusBrackets(Vector2 center, float halfSize, float armLength, Color color, float thickness)
        {
            halfSize = Mathf.Max(3f, halfSize);
            armLength = Mathf.Clamp(armLength, 2f, halfSize);
            thickness = Mathf.Max(1f, thickness);

            var left = center.x - halfSize;
            var right = center.x + halfSize;
            var top = center.y - halfSize;
            var bottom = center.y + halfSize;
            var halfThickness = thickness * 0.5f;

            DrawSolid(new Rect(left, top - halfThickness, armLength, thickness), color);
            DrawSolid(new Rect(left - halfThickness, top, thickness, armLength), color);

            DrawSolid(new Rect(right - armLength, top - halfThickness, armLength, thickness), color);
            DrawSolid(new Rect(right - halfThickness, top, thickness, armLength), color);

            DrawSolid(new Rect(left, bottom - halfThickness, armLength, thickness), color);
            DrawSolid(new Rect(left - halfThickness, bottom - armLength, thickness, armLength), color);

            DrawSolid(new Rect(right - armLength, bottom - halfThickness, armLength, thickness), color);
            DrawSolid(new Rect(right - halfThickness, bottom - armLength, thickness, armLength), color);
        }

        private static void DrawDiamond(Vector2 center, float size, Color color, float thickness)
        {
            var top = new Vector2(center.x, center.y - size);
            var right = new Vector2(center.x + size, center.y);
            var bottom = new Vector2(center.x, center.y + size);
            var left = new Vector2(center.x - size, center.y);
            DrawLineSegment(top, right, thickness, color);
            DrawLineSegment(right, bottom, thickness, color);
            DrawLineSegment(bottom, left, thickness, color);
            DrawLineSegment(left, top, thickness, color);
        }

        private static void DrawLineSegment(Vector2 a, Vector2 b, float thickness, Color color)
        {
            var delta = b - a;
            var length = delta.magnitude;
            if (length <= 0.01f)
                return;
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            DrawRotatedBar((a + b) * 0.5f, length, Mathf.Max(1f, thickness), angle, color);
        }

        private static float GetSmoothedCompassHeading(float target)
        {
            target = Mathf.Repeat(target, 360f);
            var now = Time.realtimeSinceStartup;

            if (!_displayHeadingInitialized || now - _lastHeadingRenderTime > 0.25f)
            {
                _displayHeading = target;
                _lastHeadingRenderTime = now;
                _displayHeadingInitialized = true;
                return _displayHeading;
            }

            var dt = Mathf.Clamp(now - _lastHeadingRenderTime, 0f, 0.05f);
            _lastHeadingRenderTime = now;

            var alpha = 1f - Mathf.Exp(-120f * dt);
            _displayHeading = Mathf.LerpAngle(_displayHeading, target, alpha);
            return Mathf.Repeat(_displayHeading, 360f);
        }

        private static void RefreshHeadingText(float heading)
        {
            var headingInt = Mathf.RoundToInt(Mathf.Repeat(heading, 360f));
            if (headingInt == 360)
                headingInt = 0;
            if (_cachedHeadingInt == headingInt)
                return;
            _cachedHeadingInt = headingInt;
            _cachedHeadingText = HudNumericTextCache.Heading(headingInt);
        }

        private static void RefreshVisibleCompassMarkers(bool previewing, HudTelemetrySnapshot data, float heading, float span, bool settingsPreview = false)
        {
            var frame = Time.frameCount;
            if (!previewing && frame == _lastCompassProjectionFrame)
                return;
            _lastCompassProjectionFrame = frame;
            VisibleCompassMarkers.Clear();
            _cachedFocusRailLeftEdgeMarker = null;
            _cachedFocusRailRightEdgeMarker = null;

            if (previewing)
            {
                if (!settingsPreview || Plugin.CompassShowExtracts == null || Plugin.CompassShowExtracts.Value)
                    AddPreviewMarker(PreviewExtractMarker, -38f, 412f);
                if (!settingsPreview || Plugin.CompassShowTransits == null || Plugin.CompassShowTransits.Value)
                    AddPreviewMarker(PreviewTransitMarker, -23f, 268f);
                if (!settingsPreview || Plugin.CompassShowQuests == null || Plugin.CompassShowQuests.Value)
                    AddPreviewMarker(PreviewQuestMarker, -8f, 617f);
                if (!settingsPreview || Plugin.CompassShowAirdrops == null || Plugin.CompassShowAirdrops.Value)
                    AddPreviewMarker(PreviewAirdropMarker, 8f, 355f);
                if (!settingsPreview || Plugin.CompassShowBtr == null || Plugin.CompassShowBtr.Value)
                    AddPreviewMarker(PreviewBtrMarker, 23f, 184f);
                if (!settingsPreview || Plugin.CompassShowTrain == null || Plugin.CompassShowTrain.Value)
                    AddPreviewMarker(PreviewTrainMarker, 38f, 526f);
                if (VisibleCompassMarkers.Count > 1)
                    VisibleCompassMarkers.Sort(VisibleCompassMarkerComparison);
                return;
            }

            var showExtracts = Plugin.CompassShowExtracts.Value;
            var showTransits = Plugin.CompassShowTransits.Value;
            var showQuests = Plugin.CompassShowQuests.Value;
            var showAirdrops = Plugin.CompassShowAirdrops == null || Plugin.CompassShowAirdrops.Value;
            var showBtr = Plugin.CompassShowBtr == null || Plugin.CompassShowBtr.Value;
            var showTrain = Plugin.CompassShowTrain == null || Plugin.CompassShowTrain.Value;
            var halfSpan = span * 0.5f;
            var leftEdgeDistance = float.MaxValue;
            var rightEdgeDistance = float.MaxValue;
            var leftDistanceSquared = float.MaxValue;
            var rightDistanceSquared = float.MaxValue;

            var markers = HudTelemetryRuntime.CompassMarkers;
            for (var i = 0; i < markers.Count; i++)
            {
                var marker = markers[i];
                if (marker == null || !MarkerKindEnabled(marker.Kind, showExtracts, showTransits, showQuests, showAirdrops, showBtr, showTrain))
                    continue;

                var to = marker.Position - data.PlayerPosition;
                to.y = 0f;
                var distanceSquared = to.sqrMagnitude;
                if (distanceSquared < 0.0001f)
                    continue;

                var bearing = HudTelemetryRuntime.WorldYawToCompassHeading(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                var delta = Mathf.DeltaAngle(heading, bearing);

                if (delta < -halfSpan)
                {
                    var edgeDistance = -(delta + halfSpan);
                    if (edgeDistance < leftEdgeDistance || (Mathf.Approximately(edgeDistance, leftEdgeDistance) && distanceSquared < leftDistanceSquared))
                    {
                        leftEdgeDistance = edgeDistance;
                        leftDistanceSquared = distanceSquared;
                        _cachedFocusRailLeftEdgeMarker = marker;
                    }
                    continue;
                }

                if (delta > halfSpan)
                {
                    var edgeDistance = delta - halfSpan;
                    if (edgeDistance < rightEdgeDistance || (Mathf.Approximately(edgeDistance, rightEdgeDistance) && distanceSquared < rightDistanceSquared))
                    {
                        rightEdgeDistance = edgeDistance;
                        rightDistanceSquared = distanceSquared;
                        _cachedFocusRailRightEdgeMarker = marker;
                    }
                    continue;
                }

                VisibleCompassMarkers.Add(new VisibleCompassMarker
                {
                    Marker = marker,
                    Delta = delta,
                    DistanceSquared = distanceSquared,
                    Priority = MarkerPriority(marker.Kind)
                });
            }

            if (VisibleCompassMarkers.Count > 1)
                VisibleCompassMarkers.Sort(VisibleCompassMarkerComparison);
        }

        private static int CompareVisibleCompassMarkers(VisibleCompassMarker a, VisibleCompassMarker b)
        {
            var priorityCompare = a.Priority.CompareTo(b.Priority);
            return priorityCompare != 0 ? priorityCompare : a.DistanceSquared.CompareTo(b.DistanceSquared);
        }

        private static int MarkerPriority(CompassMarkerKind kind)
        {
            switch (kind)
            {
                case CompassMarkerKind.Airdrop:
                case CompassMarkerKind.Btr:
                    return 0;
                case CompassMarkerKind.Quest:
                    return 1;
                case CompassMarkerKind.Transit:
                case CompassMarkerKind.Train:
                    return 2;
                default:
                    return 3;
            }
        }

        private static void AddPreviewMarker(CompassMarkerRecord marker, float delta, float distance)
        {
            if (marker == null)
                return;

            marker.Name = MarkerTypeLabel(marker.Kind);
            var distanceMeters = Mathf.RoundToInt(distance);
            if (marker.CachedDistanceMeters != distanceMeters)
            {
                marker.CachedDistanceMeters = distanceMeters;
                marker.CachedDistanceText = HudNumericTextCache.Meters(distanceMeters);
            }
            VisibleCompassMarkers.Add(new VisibleCompassMarker
            {
                Marker = marker,
                Delta = delta,
                DistanceSquared = distance * distance,
                Priority = MarkerPriority(marker.Kind)
            });
        }

        private static bool MarkerKindEnabled(CompassMarkerKind kind, bool showExtracts, bool showTransits, bool showQuests, bool showAirdrops, bool showBtr, bool showTrain)
        {
            switch (kind)
            {
                case CompassMarkerKind.Extract: return showExtracts;
                case CompassMarkerKind.Transit: return showTransits;
                case CompassMarkerKind.Quest: return showQuests;
                case CompassMarkerKind.Airdrop: return showAirdrops;
                case CompassMarkerKind.Btr: return showBtr;
                case CompassMarkerKind.Train: return showTrain;
                default: return false;
            }
        }

        private static bool IsGenericMarkerName(CompassMarkerKind kind, string name, string localizedTypeLabel)
        {
            if (string.IsNullOrWhiteSpace(name))
                return true;

            if (!string.IsNullOrWhiteSpace(localizedTypeLabel) &&
                string.Equals(name, localizedTypeLabel, StringComparison.OrdinalIgnoreCase))
                return true;

            var fallback = MarkerTypeLabel(kind);

            if (kind == CompassMarkerKind.Transit &&
                (string.Equals(name, "TRANSITION", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(name, "トランジット", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(name, "遷移", StringComparison.OrdinalIgnoreCase)))
                return true;

            return string.Equals(name, fallback, StringComparison.OrdinalIgnoreCase);
        }

        private static string MarkerTypeLabel(CompassMarkerKind kind)
        {
            EnsureMarkerTypeLabels();
            switch (kind)
            {
                case CompassMarkerKind.Extract: return _markerExtractLabel;
                case CompassMarkerKind.Transit: return _markerTransitLabel;
                case CompassMarkerKind.Quest: return _markerQuestLabel;
                case CompassMarkerKind.Airdrop: return _markerAirdropLabel;
                case CompassMarkerKind.Btr: return _markerBtrLabel;
                case CompassMarkerKind.Train: return _markerTrainLabel;
                default: return string.Empty;
            }
        }

        private static void EnsureMarkerTypeLabels()
        {
            var language = LocalizationManager.ActiveLanguageCode ?? "en";
            if (string.Equals(_markerLabelLanguage, language, StringComparison.Ordinal))
                return;

            _markerLabelLanguage = language;
            _markerExtractLabel = LocalizationManager.GetUiText("marker.extract", "EXTRACT");
            _markerTransitLabel = LocalizationManager.GetUiText("marker.transit", "TRANSIT");
            _markerQuestLabel = LocalizationManager.GetUiText("marker.quest", "QUEST");
            _markerAirdropLabel = LocalizationManager.GetUiText("marker.airdrop", "AIRDROP");
            _markerBtrLabel = LocalizationManager.GetUiText("marker.btr", "BTR");
            _markerTrainLabel = LocalizationManager.GetUiText("marker.train", "TRAIN");
        }

        private static Color MarkerColor(CompassMarkerRecord marker, float opacity, bool scav)
        {
            if (marker == null)
                return WithAlpha(Color.white, opacity);
            if (marker.Kind == CompassMarkerKind.Airdrop)
                return new Color(0.95f, 0.10f, 0.08f, opacity);
            if (marker.Kind == CompassMarkerKind.Btr)
                return marker.State == CompassMarkerState.Hostile
                    ? new Color(0.95f, 0.10f, 0.08f, opacity)
                    : new Color(0.16f, 0.86f, 0.30f, opacity);
            if (marker.Kind == CompassMarkerKind.Train)
            {

                var arrived = marker.State == CompassMarkerState.Open;
                return arrived
                    ? new Color(0.16f, 0.86f, 0.30f, opacity)
                    : new Color(0.95f, 0.10f, 0.08f, opacity);
            }
            return MarkerColor(marker.Kind, opacity, scav);
        }

        private static Color MarkerColor(CompassMarkerKind kind, float opacity, bool scav)
        {
            switch (kind)
            {
                case CompassMarkerKind.Extract: return scav ? new Color(0.96f, 0.62f, 0.05f, opacity) : WithAlpha(Plugin.CompassExtractColor.Value, opacity);
                case CompassMarkerKind.Transit: return WithAlpha(Plugin.CompassTransitColor.Value, opacity);
                case CompassMarkerKind.Airdrop: return new Color(0.95f, 0.10f, 0.08f, opacity);
                case CompassMarkerKind.Btr: return new Color(0.16f, 0.86f, 0.30f, opacity);
                case CompassMarkerKind.Train: return new Color(0.95f, 0.10f, 0.08f, opacity);
                default: return WithAlpha(Plugin.CompassQuestColor.Value, opacity);
            }
        }

        private static string CardinalLabel(int angle)
        {
            switch ((angle % 360 + 360) % 360)
            {
                case 0: return "N";
                case 45: return "NE";
                case 90: return "E";
                case 135: return "SE";
                case 180: return "S";
                case 225: return "SW";
                case 270: return "W";
                case 315: return "NW";
                default: return string.Empty;
            }
        }

        private static void DrawTriangleUp(Vector2 bottomCenter, float size, Color color)
        {
            for (var row = 0; row < 5; row++)
            {
                var w = size * (1f - row / 5f);
                DrawSolid(new Rect(bottomCenter.x - w * 0.5f, bottomCenter.y - row * size * 0.14f, w, Mathf.Max(1f, size * 0.14f)), color);
            }
        }

        private static void DrawTriangleDown(Vector2 topCenter, float size, Color color)
        {
            for (var row = 0; row < 5; row++)
            {
                var w = size * (1f - row / 5f);
                DrawSolid(new Rect(topCenter.x - w * 0.5f, topCenter.y + row * size * 0.14f, w, Mathf.Max(1f, size * 0.14f)), color);
            }
        }

        private static void DrawCompassMarkerIcon(CompassMarkerRecord marker, Vector2 center, float scale, Color color, bool scav)
        {
            if (marker == null)
                return;
            DrawCompassMarkerIcon(marker.Kind, center, scale, color, scav);
            if (marker.Kind == CompassMarkerKind.Extract)
            {
                var size = 20f * scale;
                var rect = new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
                DrawExtractStatusBadge(rect, marker.State, color.a);
            }
        }

        private static void DrawCompassMarkerIcon(CompassMarkerKind kind, Vector2 center, float scale, Color color, bool scav)
        {
            var size = (kind == CompassMarkerKind.Extract ? 20f : 18f) * scale;
            var rect = new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
            switch (kind)
            {
                case CompassMarkerKind.Extract:
                    DrawExtractIcon(rect, color, scav);
                    break;
                case CompassMarkerKind.Transit:
                    DrawTransitIcon(rect, color);
                    break;
                case CompassMarkerKind.Airdrop:
                    DrawAirdropIcon(rect, color);
                    break;
                case CompassMarkerKind.Btr:
                    DrawBtrIcon(rect, color);
                    break;
                case CompassMarkerKind.Train:
                    DrawTrainIcon(rect, color);
                    break;
                default:
                    DrawQuestIcon(rect, color);
                    break;
            }
        }
    }
}
