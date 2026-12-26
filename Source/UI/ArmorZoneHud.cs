using System;
using System.Collections.Generic;
using System.IO;
using EFT;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    // Read-only armor HUD. No independent plugin, patches, TMP or Canvas.
    internal static class ArmorZoneHud
    {
        private static readonly ArmorDurabilityCounter.ZoneSummary[] Zones =
            new ArmorDurabilityCounter.ZoneSummary[ArmorDurabilityCounter.ZoneCount];
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        // Display only armor areas that exist in EFT. The native 19-zone reader is retained internally,
        // then collapsed into the simpler FRONT/BACK armor diagram here.
        private static readonly string[] RequiredTextures = {
            "armor_base_front.png", "armor_base_back.png",
            "armor_zone_helmet_front.png", "armor_zone_helmet_back.png",
            "armor_zone_throat.png", "armor_zone_back_neck.png",
            "armor_zone_thorax.png", "armor_zone_stomach.png", "armor_zone_back.png",
            "armor_zone_side_left.png", "armor_zone_side_right.png",
            "armor_zone_shoulder_left.png", "armor_zone_shoulder_right.png",
            "armor_zone_groin.png", "armor_zone_buttocks.png"
        };
        private static readonly Color[] ZoneColors = new Color[ArmorDurabilityCounter.ZoneCount];
        private static readonly Color Healthy = new Color(0.35f, 0.78f, 0.36f);
        private static readonly Color Worn = new Color(0.91f, 0.79f, 0.24f);
        private static readonly Color Damaged = new Color(0.88f, 0.29f, 0.23f);
        private static Texture2D _frontBaseTexture;
        private static Texture2D _backBaseTexture;
        private static bool _imagesMissing;
        private static string _language;
        private static readonly GUIContent FrontLabel = new GUIContent();
        private static readonly GUIContent BackLabel = new GUIContent();
        private static readonly GUIContent MissingLabel = new GUIContent();
        private static readonly GUIContent DisabledLabel = new GUIContent();
        private static readonly GUIContent WaitingLabel = new GUIContent();
        private static readonly GUIContent PreviewLabel = new GUIContent();
        private static readonly GUIContent PartialLabel = new GUIContent();
        private static bool _incomplete;
        private static Player _player;
        private static float _nextPoll, _nextError;
        private static bool _valid;
        private static bool _reportedNativeRead;
        private static GUIStyle _label;

        internal static void LoadTextures()
        {
            _imagesMissing = false;
            for (int i = 0; i < RequiredTextures.Length; i++)
            {
                string name = RequiredTextures[i];
                Load(name);
                _imagesMissing |= !Textures.TryGetValue(name, out Texture2D texture) || texture == null;
            }
            Textures.TryGetValue("armor_base_front.png", out _frontBaseTexture);
            Textures.TryGetValue("armor_base_back.png", out _backBaseTexture);
        }

        private static void Load(string name)
        {
            if (Textures.ContainsKey(name)) return;
            Texture2D texture = null;
            try
            {
                using (Stream stream = typeof(ArmorZoneHud).Assembly.GetManifestResourceStream("ImpactCue.ArmorZones." + name))
                {
                    if (stream == null) throw new FileNotFoundException(name);
                    using (var bytes = new MemoryStream())
                    {
                        stream.CopyTo(bytes);
                        texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        if (!ImageConversion.LoadImage(texture, (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)bytes.ToArray(), true)) throw new InvalidDataException(name);
                    }
                }
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                Textures.Add(name, texture);
            }
            catch (Exception error)
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                Textures.Add(name, null);
                Plugin.Log?.LogWarning("Armor Condition image unavailable: " + error.Message);
            }
        }

        internal static void Update()
        {
            if (Plugin.ArmorZonesEnabled == null || !Plugin.ArmorZonesEnabled.Value ||
                !Plugin.ImpactCueEnabled.Value || HudTelemetryRuntime.HudSuppressed ||
                !HudTelemetryRuntime.CanRenderTacticalHudNow)
            {
                Clear();
                return;
            }
            Player player = HudTelemetryRuntime.ArmorHudPlayer;
            if (player == null) { Clear(); return; }
            float now = Time.unscaledTime;
            if (!ReferenceEquals(_player, player)) { Clear(); _player = player; }
            if (now < _nextPoll) return;
            _nextPoll = now + 0.2f;
            try
            {
                ArmorDurabilityCounter.FillSummary(player, Zones);
                _valid = player.Inventory?.Equipment != null;
                _incomplete = ArmorDurabilityCounter.Incomplete;
                if (_valid && !_reportedNativeRead)
                {
                    _reportedNativeRead = true;
                    Plugin.Log?.LogInfo("Armor Condition native reader: armorAssembly=" + typeof(EFT.InventoryLogic.ArmorComponent).Assembly.GetName().Name +
                        ", components=" + ArmorDurabilityCounter.ReadComponents + ", unmapped=" + ArmorDurabilityCounter.UnmappedEntries +
                        ", invalid=" + ArmorDurabilityCounter.InvalidComponents);
                }
                if (_incomplete && now >= _nextError)
                {
                    _nextError = now + 10f;
                    Plugin.Log?.LogWarning("Armor Condition partial: components=" + ArmorDurabilityCounter.ReadComponents +
                        ", unmapped=" + ArmorDurabilityCounter.UnmappedEntries + ", invalid=" + ArmorDurabilityCounter.InvalidComponents);
                }
                if (_valid)
                    for (int i = 0; i < Zones.Length; i++)
                    {
                        float ratio = Zones[i].Normalized;
                        ZoneColors[i] = ColorForRatio(ratio);
                    }
                else _nextPoll = now + 1f;
            }
            catch (Exception error)
            {
                _valid = false;
                _nextPoll = now + 1f; // Back off repeated API failures; normal reads stay at 5 Hz.
                Array.Clear(Zones, 0, Zones.Length);
                if (now >= _nextError)
                {
                    _nextError = now + 10f;
                    Plugin.Log?.LogWarning("Armor Condition refresh failed: " + error.GetType().Name + ": " + error.Message);
                }
            }
            finally { ArmorDurabilityCounter.ReleaseScratch(); }
        }

        private static void Clear()
        {
            if (ReferenceEquals(_player, null) && !_valid && _nextPoll == 0f) return;
            Array.Clear(Zones, 0, Zones.Length);
            _player = null;
            _valid = false;
            _incomplete = false;
            _nextPoll = 0f;
            ArmorDurabilityCounter.ReleaseScratch();
        }

        internal static Rect LastFrontBounds { get; private set; }
        internal static Rect LastBackBounds { get; private set; }
        internal static float LastFrontScale { get; private set; } = 1f;
        internal static float LastBackScale { get; private set; } = 1f;

        internal static bool Draw(bool editing, float screenScale, out Rect bounds, out float scale)
        {
            bounds = default;
            scale = 1f;
            LastFrontBounds = default;
            LastBackBounds = default;
            LastFrontScale = 1f;
            LastBackScale = 1f;
            if (Event.current == null ||
                Plugin.ArmorZonesEnabled == null || (!editing && !Plugin.ArmorZonesEnabled.Value) ||
                !Plugin.ImpactCueEnabled.Value) return false;
            if (!editing && (HudTelemetryRuntime.HudSuppressed || !HudTelemetryRuntime.CanRenderTacticalHudNow))
                return false;

            bool showFront = Plugin.ArmorZonesFront == null || Plugin.ArmorZonesFront.Value;
            bool showBack = Plugin.ArmorZonesBack != null && Plugin.ArmorZonesBack.Value;
            bool independent = Plugin.ArmorZonesIndependentLayout != null && Plugin.ArmorZonesIndependentLayout.Value;
            bool showLabels = Plugin.ArmorZonesShowLabels == null || Plugin.ArmorZonesShowLabels.Value;
            bool showStatus = Plugin.ArmorZonesShowStatusText == null || Plugin.ArmorZonesShowStatusText.Value;
            float labelHeight = showLabels ? 20f : 0f;

            if (independent)
            {
                float frontScale = screenScale * Plugin.GlobalHudScale.Value * Plugin.ArmorZonesFrontScale.Value;
                float backScale = screenScale * Plugin.GlobalHudScale.Value * Plugin.ArmorZonesBackScale.Value;
                LastFrontScale = frontScale;
                LastBackScale = backScale;

                bool untouchedDefaultPair =
                    showFront && showBack &&
                    Mathf.Approximately(Plugin.ArmorZonesFrontX.Value, 0.04f) &&
                    Mathf.Approximately(Plugin.ArmorZonesFrontY.Value, 0.55f) &&
                    Mathf.Approximately(Plugin.ArmorZonesBackX.Value, 0.085f) &&
                    Mathf.Approximately(Plugin.ArmorZonesBackY.Value, 0.55f);

                if (showFront)
                    LastFrontBounds = MakeFigureBounds(Plugin.ArmorZonesFrontX.Value, Plugin.ArmorZonesFrontY.Value, frontScale, labelHeight);
                if (showBack)
                {
                    if (untouchedDefaultPair)
                    {
                        float backX = LastFrontBounds.xMax + 10f * Mathf.Max(frontScale, backScale);
                        LastBackBounds = MakeFigureBoundsPixels(backX, Plugin.ArmorZonesBackY.Value, backScale, labelHeight);
                    }
                    else
                    {
                        LastBackBounds = MakeFigureBounds(Plugin.ArmorZonesBackX.Value, Plugin.ArmorZonesBackY.Value, backScale, labelHeight);
                    }
                }

                if (!showFront && !showBack)
                    return false;

                bounds = UnionVisibleBounds(showFront, LastFrontBounds, showBack, LastBackBounds);
                scale = Mathf.Max(showFront ? frontScale : 0f, showBack ? backScale : 0f);
                if (Event.current.type != EventType.Repaint) return true;

                EnsureLabelStyle();
                RefreshLabels();
                Color previous = GUI.color;
                try
                {
                    if (showFront)
                    {
                        float alpha = Plugin.GlobalHudOpacity.Value * Plugin.ArmorZonesFrontOpacity.Value;
                        DrawFigure(new Rect(LastFrontBounds.x, LastFrontBounds.y, LastFrontBounds.width, 140f * frontScale), false, alpha, frontScale, true, showLabels);
                    }
                    if (showBack)
                    {
                        float alpha = Plugin.GlobalHudOpacity.Value * Plugin.ArmorZonesBackOpacity.Value;
                        DrawFigure(new Rect(LastBackBounds.x, LastBackBounds.y, LastBackBounds.width, 140f * backScale), true, alpha, backScale, true, showLabels);
                    }
                    DrawStatus(bounds, editing, showStatus, Plugin.GlobalHudOpacity.Value);
                }
                finally { GUI.color = previous; }
                return true;
            }

            scale = screenScale * Plugin.GlobalHudScale.Value * Plugin.ArmorZonesScale.Value;
            float width = 70f * scale, height = 140f * scale, gap = 10f * scale;
            int figureCount = (showFront ? 1 : 0) + (showBack ? 1 : 0);
            if (figureCount == 0) return false;
            float total = figureCount == 2 ? width * 2f + gap : width;
            float x = Mathf.Clamp(Plugin.ArmorZonesX.Value * Screen.width, 0f, Mathf.Max(0f, Screen.width - total));
            float y = Mathf.Clamp(Plugin.ArmorZonesY.Value * Screen.height, 0f, Mathf.Max(0f, Screen.height - height - labelHeight * scale - 20f * scale));
            float cursorX = x;
            if (showFront)
            {
                LastFrontBounds = new Rect(cursorX, y, width, height + labelHeight * scale);
                LastFrontScale = scale;
                cursorX += width + gap;
            }
            if (showBack)
            {
                LastBackBounds = new Rect(cursorX, y, width, height + labelHeight * scale);
                LastBackScale = scale;
            }
            bounds = new Rect(x, y, total, height + labelHeight * scale);
            if (Event.current.type != EventType.Repaint) return true;

            EnsureLabelStyle();
            RefreshLabels();
            Color oldColor = GUI.color;
            try
            {
                float alpha = Plugin.GlobalHudOpacity.Value * Plugin.ArmorZonesOpacity.Value;
                if (showFront)
                    DrawFigure(new Rect(LastFrontBounds.x, LastFrontBounds.y, width, height), false, alpha, scale, true, showLabels);
                if (showBack)
                    DrawFigure(new Rect(LastBackBounds.x, LastBackBounds.y, width, height), true, alpha, scale, true, showLabels);
                DrawStatus(bounds, editing, showStatus, alpha);
            }
            finally { GUI.color = oldColor; }
            return true;
        }

        private static Rect MakeFigureBounds(float normalizedX, float normalizedY, float scale, float labelHeight)
        {
            float width = 70f * scale;
            float height = 140f * scale;
            float x = Mathf.Clamp(normalizedX * Screen.width, 0f, Mathf.Max(0f, Screen.width - width));
            float y = Mathf.Clamp(normalizedY * Screen.height, 0f, Mathf.Max(0f, Screen.height - height - labelHeight * scale));
            return new Rect(x, y, width, height + labelHeight * scale);
        }

        private static Rect MakeFigureBoundsPixels(float pixelX, float normalizedY, float scale, float labelHeight)
        {
            float width = 70f * scale;
            float height = 140f * scale;
            float x = Mathf.Clamp(pixelX, 0f, Mathf.Max(0f, Screen.width - width));
            float y = Mathf.Clamp(normalizedY * Screen.height, 0f, Mathf.Max(0f, Screen.height - height - labelHeight * scale));
            return new Rect(x, y, width, height + labelHeight * scale);
        }

        private static Rect UnionVisibleBounds(bool showFront, Rect front, bool showBack, Rect back)
        {
            if (showFront && !showBack) return front;
            if (showBack && !showFront) return back;
            float xMin = Mathf.Min(front.xMin, back.xMin);
            float yMin = Mathf.Min(front.yMin, back.yMin);
            float xMax = Mathf.Max(front.xMax, back.xMax);
            float yMax = Mathf.Max(front.yMax, back.yMax);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static void EnsureLabelStyle()
        {
            if (_label == null) _label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            _label.normal.textColor = Color.white;
        }

        private static void DrawStatus(Rect bounds, bool editing, bool showStatus, float alpha)
        {
            if (!showStatus) return;
            GUIContent status = _imagesMissing ? MissingLabel
                : !Plugin.ArmorZonesEnabled.Value ? DisabledLabel : !_valid ? (editing ? PreviewLabel : WaitingLabel) : _incomplete ? PartialLabel : null;
            if (status == null) return;
            float statusScale = Mathf.Max(0.5f, Mathf.Max(LastFrontScale, LastBackScale));
            int fontSize = Mathf.Max(8, Mathf.RoundToInt(11f * statusScale));
            if (_label.fontSize != fontSize) _label.fontSize = fontSize;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            ImpactGui.DrawLabelWithOutlineOnly(new Rect(bounds.x, bounds.yMax, bounds.width, 20f * statusScale), status, _label);
        }

        private static void DrawFigure(Rect rect, bool back, float alpha, float scale, bool showData = true, bool showLabel = true)
        {
            Layer(rect, back ? _backBaseTexture : _frontBaseTexture, new Color(1f, 1f, 1f, alpha));

            if (showData && _valid)
            {
                if (!back)
                {
                    // Front view is mirrored on screen: screen-left is the player's anatomical right.
                    DrawSingleZone(rect, "armor_zone_helmet_front.png", FineArmorZone.Head, alpha);
                    DrawSingleZone(rect, "armor_zone_throat.png", FineArmorZone.Throat, alpha);
                    DrawSingleZone(rect, "armor_zone_thorax.png", FineArmorZone.ThoraxFront, alpha);
                    DrawSingleZone(rect, "armor_zone_stomach.png", FineArmorZone.StomachFront, alpha);
                    DrawSingleZone(rect, "armor_zone_groin.png", FineArmorZone.PelvisFront, alpha);
                    DrawSingleZone(rect, "armor_zone_side_left.png", FineArmorZone.RightSide, alpha);
                    DrawSingleZone(rect, "armor_zone_side_right.png", FineArmorZone.LeftSide, alpha);
                    DrawSingleZone(rect, "armor_zone_shoulder_left.png", FineArmorZone.RightUpperArm, alpha);
                    DrawSingleZone(rect, "armor_zone_shoulder_right.png", FineArmorZone.LeftUpperArm, alpha);
                }
                else
                {
                    // Rear view keeps anatomical left/right aligned with screen left/right.
                    DrawSingleZone(rect, "armor_zone_helmet_back.png", FineArmorZone.Head, alpha);
                    DrawSingleZone(rect, "armor_zone_back_neck.png", FineArmorZone.ThroatBack, alpha);
                    DrawCombinedZone(rect, "armor_zone_back.png", FineArmorZone.ThoraxBack, FineArmorZone.StomachBack, alpha);
                    DrawSingleZone(rect, "armor_zone_buttocks.png", FineArmorZone.PelvisBack, alpha);
                    DrawSingleZone(rect, "armor_zone_side_left.png", FineArmorZone.LeftSide, alpha);
                    DrawSingleZone(rect, "armor_zone_side_right.png", FineArmorZone.RightSide, alpha);
                    DrawSingleZone(rect, "armor_zone_shoulder_left.png", FineArmorZone.LeftUpperArm, alpha);
                    DrawSingleZone(rect, "armor_zone_shoulder_right.png", FineArmorZone.RightUpperArm, alpha);
                }
            }

            if (showLabel)
            {
                int fontSize = Mathf.Max(8, Mathf.RoundToInt(11f * scale));
                if (_label.fontSize != fontSize) _label.fontSize = fontSize;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                ImpactGui.DrawLabelWithOutlineOnly(new Rect(rect.x, rect.yMax, rect.width, 20f * scale),
                    back ? BackLabel : FrontLabel, _label);
            }
        }

        private static void DrawSingleZone(Rect rect, string textureName, FineArmorZone zone, float alpha)
        {
            int index = (int)zone;
            if (!Zones[index].HasArmor || !Textures.TryGetValue(textureName, out Texture2D texture) || texture == null)
                return;
            Color color = ZoneColors[index];
            color.a *= alpha;
            Layer(rect, texture, color);
        }

        private static void DrawCombinedZone(Rect rect, string textureName, FineArmorZone first, FineArmorZone second, float alpha)
        {
            ArmorDurabilityCounter.ZoneSummary combined = default;
            ArmorDurabilityCounter.ZoneSummary a = Zones[(int)first];
            ArmorDurabilityCounter.ZoneSummary b = Zones[(int)second];
            if (a.HasArmor) combined.Add(a.CurrentDurability, a.MaxDurability);
            if (b.HasArmor) combined.Add(b.CurrentDurability, b.MaxDurability);
            if (!combined.HasArmor || !Textures.TryGetValue(textureName, out Texture2D texture) || texture == null)
                return;
            Color color = ColorForRatio(combined.Normalized);
            color.a *= alpha;
            Layer(rect, texture, color);
        }

        private static Color ColorForRatio(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            var healthy = Plugin.ArmorZonesHealthyColor != null ? Plugin.ArmorZonesHealthyColor.Value : Healthy;
            var worn = Plugin.ArmorZonesWornColor != null ? Plugin.ArmorZonesWornColor.Value : Worn;
            var damaged = Plugin.ArmorZonesDamagedColor != null ? Plugin.ArmorZonesDamagedColor.Value : Damaged;
            return ratio <= 0.5f
                ? Color.Lerp(damaged, worn, ratio * 2f)
                : Color.Lerp(worn, healthy, (ratio - 0.5f) * 2f);
        }

        internal static void DrawSettingsPreview(Rect rect)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            RefreshLabels();
            EnsureLabelStyle();
            _label.fontSize = 11;
            bool showFront = Plugin.ArmorZonesFront == null || Plugin.ArmorZonesFront.Value;
            bool showBack = Plugin.ArmorZonesBack != null && Plugin.ArmorZonesBack.Value;
            bool showLabels = Plugin.ArmorZonesShowLabels == null || Plugin.ArmorZonesShowLabels.Value;
            bool showStatus = Plugin.ArmorZonesShowStatusText == null || Plugin.ArmorZonesShowStatusText.Value;
            int figureCount = (showFront ? 1 : 0) + (showBack ? 1 : 0);
            if (figureCount == 0)
            {
                if (showStatus)
                {
                    GUI.color = Color.white;
                    ImpactGui.DrawLabelWithOutlineOnly(new Rect(rect.x, rect.center.y - 10f, rect.width, 20f), DisabledLabel, _label);
                }
                return;
            }
            float targetWidth = figureCount == 2 ? 150f : 70f;
            float scale = Mathf.Min(rect.height / 180f, rect.width / targetWidth);
            float width = 70f * scale, height = 140f * scale, gap = 10f * scale;
            float total = figureCount == 2 ? width * 2f + gap : width;
            float x = rect.x + (rect.width - total) * 0.5f;
            Color previous = GUI.color;
            try
            {
                float cursorX = x;
                if (showFront)
                {
                    DrawFigure(new Rect(cursorX, rect.y, width, height), false, 1f, scale, false, showLabels);
                    cursorX += width + gap;
                }
                if (showBack)
                    DrawFigure(new Rect(cursorX, rect.y, width, height), true, 1f, scale, false, showLabels);
                if (showStatus)
                {
                    GUI.color = Color.white;
                    ImpactGui.DrawLabelWithOutlineOnly(new Rect(rect.x, rect.yMax - 20f, rect.width, 20f), _imagesMissing ? MissingLabel : PreviewLabel, _label);
                }
            }
            finally { GUI.color = previous; }
        }

        private static void RefreshLabels()
        {
            string language = LocalizationManager.ActiveLanguageCode;
            if (_language == language) return;
            _language = language;
            FrontLabel.text = LocalizationManager.GetUiText("armor_zones.front", "FRONT");
            BackLabel.text = LocalizationManager.GetUiText("armor_zones.back", "BACK");
            MissingLabel.text = LocalizationManager.GetUiText("armor_zones.image_missing", "IMAGE MISSING");
            DisabledLabel.text = LocalizationManager.GetUiText("armor_zones.disabled", "HUD OFF");
            WaitingLabel.text = LocalizationManager.GetUiText("armor_zones.waiting", "WAITING FOR DATA");
            PreviewLabel.text = LocalizationManager.GetUiText("armor_zones.preview", "LAYOUT PREVIEW");
            PartialLabel.text = LocalizationManager.GetUiText("armor_zones.partial", "PARTIAL DATA");
        }

        private static void Layer(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null) return;
            GUI.color = color;
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
        }

        internal static void Shutdown()
        {
            Clear();
            ArmorEquipmentReader.Shutdown();
            foreach (Texture2D texture in Textures.Values)
                if (texture != null) UnityEngine.Object.Destroy(texture);
            Textures.Clear();
            _frontBaseTexture = null;
            _backBaseTexture = null;
            _imagesMissing = false;
            _language = null;
            _label = null;
            _nextError = 0f;
            _reportedNativeRead = false;
        }
    }
}
