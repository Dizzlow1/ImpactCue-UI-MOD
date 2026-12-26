using EFT;
using EFT.UI;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static GUIStyle _btrPassengerInfoStyle;
        private static GUIStyle _btrPassengerStatusStyle;
        private static readonly string[] BtrPassengerCountLabels = { "0/4", "1/4", "2/4", "3/4", "4/4" };
        private static readonly float[] BtrPassengerWheelOffsets = { 48f, 82f, 156f, 190f };
        private static int _btrPassengerCachedSpeedKmh = int.MinValue;
        private static string _btrPassengerCachedSpeedLabel = string.Empty;
        private static int _btrPassengerCachedPauseSeconds = int.MinValue;
        private static string _btrPassengerCachedPauseLabel = string.Empty;
        private static readonly System.Reflection.FieldInfo BtrTransferItemsScreenField =
            typeof(CommonUI).GetField("TransferItemsInRaidScreen",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
        private static readonly System.Reflection.FieldInfo BtrTraderDialogScreenField =
            typeof(CommonUI).GetField("TraderDialogScreen",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);


        private const string BtrPassengerTopViewResourceName = "ImpactCue.HudIcons.BtrPassengerTopViewSimple.png";
        private static Texture2D _btrPassengerTopViewTexture;
        private static bool _btrPassengerTopViewTextureTried;

        private static void DrawBtrPassengerHud(bool editing)
        {
            if (Plugin.BtrPassengerHudEnabled == null || !Plugin.BtrPassengerHudEnabled.Value)
                return;
            if (!editing && StandaloneSettingsWindow.IsOpen)
                return;
            if (!editing && IsBtrPassengerServiceUiOpen())
                return;

            var snapshot = HudTelemetryRuntime.CurrentBtrPassengerSnapshot;
            if (!editing)
            {
                if (snapshot == null || !snapshot.Valid || snapshot.PlayerState != EPlayerBtrState.Inside)
                    return;

                // Fail closed if telemetry stops refreshing during a transient player/world
                // rebind. This avoids leaving a stale passenger HUD on screen in Fika or
                // during interrupted BTR transitions.
                if (snapshot.LastUpdatedRealtime < 0f ||
                    Time.realtimeSinceStartup - snapshot.LastUpdatedRealtime > 0.75f)
                    return;
            }

            EnsureBtrPassengerHudStyles();

            var screenScale = Mathf.Max(0.72f, GetScreenScale());
            var globalScale = Plugin.GlobalHudScale != null
                ? Mathf.Max(0.1f, Plugin.GlobalHudScale.Value)
                : 1f;
            var localScale = Plugin.BtrPassengerHudScale != null
                ? Mathf.Clamp(Plugin.BtrPassengerHudScale.Value, 0.60f, 1.60f)
                : 1f;
            var scale = screenScale * globalScale * localScale;
            var opacity = (Plugin.BtrPassengerHudOpacity != null
                ? Mathf.Clamp01(Plugin.BtrPassengerHudOpacity.Value)
                : 0.92f) * (Plugin.GlobalHudOpacity != null
                    ? Mathf.Clamp01(Plugin.GlobalHudOpacity.Value)
                    : 1f);
            if (opacity <= 0.001f)
                return;

            var previousDepth = GUI.depth;
            var previousColor = GUI.color;
            var previousContentColor = GUI.contentColor;
            var previousBackgroundColor = GUI.backgroundColor;
            var previousMatrix = GUI.matrix;
            try
            {
                GUI.depth = -1100;

                var width = 342f * scale;
                var height = 116f * scale;
                var centerX = (Plugin.BtrPassengerHudX != null
                    ? Mathf.Clamp01(Plugin.BtrPassengerHudX.Value)
                    : 0.50f) * Screen.width;
                var y = (Plugin.BtrPassengerHudY != null
                    ? Mathf.Clamp01(Plugin.BtrPassengerHudY.Value)
                    : 0.785f) * Screen.height;
                centerX = Mathf.Clamp(centerX, width * 0.5f, Mathf.Max(width * 0.5f, Screen.width - width * 0.5f));
                y = Mathf.Clamp(y, 0f, Mathf.Max(0f, Screen.height - height));
                var root = PixelSnapBtrRect(new Rect(centerX - width * 0.5f, y, width, height));

                DrawBtrPassengerSilhouette(root, scale, opacity);

                // The artwork faces left: front = lower X, rear = higher X.
                // Rotate only the ID-to-screen mapping by 180 degrees. Keep each
                // occupied flag and local-player ID check attached to the same seat.
                var seatSize = 20f * scale;
                var rearX = root.x + 160f * scale;
                var frontX = root.x + 134f * scale;
                var side0Y = root.y + 61f * scale;
                var side1Y = root.y + 31f * scale;

                var leftSeat1Occupied = editing || snapshot.LeftSeat1Occupied;
                var leftSeat0Occupied = editing || snapshot.LeftSeat0Occupied;
                var rightSeat0Occupied = editing ? false : snapshot.RightSeat0Occupied;
                var rightSeat1Occupied = editing ? true : snapshot.RightSeat1Occupied;
                var sideId = editing ? 0 : snapshot.SideId;
                var placeId = editing ? 0 : snapshot.PlaceId;
                var passengerCount = editing ? 3 : snapshot.PassengerCount;

                DrawBtrPassengerSeat(
                    new Rect(rearX, side0Y, seatSize, seatSize),
                    leftSeat1Occupied,
                    sideId == 0 && placeId == 1,
                    opacity);
                DrawBtrPassengerSeat(
                    new Rect(frontX, side0Y, seatSize, seatSize),
                    leftSeat0Occupied,
                    sideId == 0 && placeId == 0,
                    opacity);
                DrawBtrPassengerSeat(
                    new Rect(frontX, side1Y, seatSize, seatSize),
                    rightSeat0Occupied,
                    sideId == 1 && placeId == 0,
                    opacity);
                DrawBtrPassengerSeat(
                    new Rect(rearX, side1Y, seatSize, seatSize),
                    rightSeat1Occupied,
                    sideId == 1 && placeId == 1,
                    opacity);

                DrawBtrPassengerStatus(root, snapshot, passengerCount, editing, scale, opacity);

                if (editing)
                {
                    DrawEditOutline(root, Mathf.Max(0.75f, scale));
                    DrawElementLabel(
                        new Vector2(root.center.x, root.y - 9f * Mathf.Max(0.75f, scale)),
                        "BTR PASSENGER HUD",
                        Mathf.Max(0.75f, scale));
                    HandleBtrPassengerHudDrag(root);
                }
            }
            finally
            {
                GUI.depth = previousDepth;
                GUI.color = previousColor;
                GUI.contentColor = previousContentColor;
                GUI.backgroundColor = previousBackgroundColor;
                GUI.matrix = previousMatrix;
            }
        }


        private static bool IsBtrPassengerServiceUiOpen()
        {
            try
            {
                if (!MonoBehaviourSingleton<CommonUI>.Instantiated)
                    return false;

                var commonUi = MonoBehaviourSingleton<CommonUI>.Instance;
                if (commonUi == null)
                    return false;

                // Do not access CommonUI.TransferItemsInRaidScreen / TraderDialogScreen
                // directly here. Their concrete screen types inherit through
                // Sirenix.Serialization, which is intentionally not a standalone build
                // dependency of ImpactCue. Read the public fields as Unity Components
                // via reflection instead, then only touch UnityEngine.Component members.
                if (IsCommonUiComponentActive(commonUi, BtrTransferItemsScreenField))
                    return true;

                return IsCommonUiComponentActive(commonUi, BtrTraderDialogScreenField);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsCommonUiComponentActive(
            CommonUI commonUi,
            System.Reflection.FieldInfo field)
        {
            if (commonUi == null || field == null)
                return false;

            var component = field.GetValue(commonUi) as Component;
            return component != null && component.gameObject != null && component.gameObject.activeInHierarchy;
        }

        private static void DrawBtrPassengerSilhouette(Rect root, float scale, float opacity)
        {
            var topViewTexture = GetBtrPassengerTopViewTexture();
            if (topViewTexture != null)
            {
                var imageRect = PixelSnapBtrRect(new Rect(
                    root.x + 2f * scale,
                    root.y + 9f * scale,
                    247f * scale,
                    96f * scale));

                var previousColor = GUI.color;
                try
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.42f * opacity);
                    GUI.DrawTexture(imageRect, topViewTexture, ScaleMode.StretchToFill, true);
                }
                finally
                {
                    GUI.color = previousColor;
                }

                return;
            }

            // Fallback schematic if the embedded HUD image fails to load.
            // Keep only the BTR silhouette cues that remain readable at small scale:
            // pointed bow, long 8x8 hull, turret/gun, troop bay and rear engine deck.
            var outline = new Color(0.96f, 0.99f, 1.00f, 0.90f * opacity);
            var secondary = new Color(0.78f, 0.84f, 0.86f, 0.58f * opacity);
            var faint = new Color(0.72f, 0.79f, 0.81f, 0.28f * opacity);
            var hullFill = new Color(0.82f, 0.88f, 0.90f, 0.075f * opacity);
            var sectionFill = new Color(0.82f, 0.88f, 0.90f, 0.045f * opacity);
            var wheelFill = new Color(0.90f, 0.95f, 0.96f, 0.13f * opacity);
            var line = Mathf.Max(1f, 1.15f * scale);
            var thin = Mathf.Max(1f, 0.80f * scale);

            // Main hull. Front is to the left, matching the reference vehicle orientation.
            var hull = PixelSnapBtrRect(new Rect(
                root.x + 38f * scale,
                root.y + 15f * scale,
                193f * scale,
                76f * scale));
            DrawSolid(hull, hullFill);
            DrawOutlineRect(hull, line, outline);

            // Pointed amphibious bow: two strong diagonal rails plus a short nose cap.
            var bowTip = new Vector2(root.x + 8f * scale, root.y + 53f * scale);
            var bowUpper = new Vector2(root.x + 39f * scale, root.y + 16f * scale);
            var bowLower = new Vector2(root.x + 39f * scale, root.y + 90f * scale);
            DrawBtrLine(bowTip, bowUpper, line, outline);
            DrawBtrLine(bowTip, bowLower, line, outline);
            DrawBtrLine(bowUpper, bowLower, line, secondary);
            DrawSolid(PixelSnapBtrRect(new Rect(
                root.x + 8f * scale,
                root.y + 48f * scale,
                7f * scale,
                10f * scale)), faint);

            // Rear plate and small chamfers keep the silhouette from looking like a plain box.
            DrawBtrLine(
                new Vector2(root.x + 231f * scale, root.y + 15f * scale),
                new Vector2(root.x + 243f * scale, root.y + 25f * scale),
                line, outline);
            DrawBtrLine(
                new Vector2(root.x + 243f * scale, root.y + 25f * scale),
                new Vector2(root.x + 243f * scale, root.y + 81f * scale),
                line, outline);
            DrawBtrLine(
                new Vector2(root.x + 243f * scale, root.y + 81f * scale),
                new Vector2(root.x + 231f * scale, root.y + 91f * scale),
                line, outline);

            // Four axles / eight wheels. Rectangular rounded-looking blocks read better than
            // tiny detailed tyres at HUD size, so keep them intentionally simple.
            for (var i = 0; i < BtrPassengerWheelOffsets.Length; i++)
            {
                var topWheel = PixelSnapBtrRect(new Rect(
                    root.x + BtrPassengerWheelOffsets[i] * scale,
                    root.y + 8f * scale,
                    24f * scale,
                    9f * scale));
                var bottomWheel = PixelSnapBtrRect(new Rect(
                    root.x + BtrPassengerWheelOffsets[i] * scale,
                    root.y + 89f * scale,
                    24f * scale,
                    9f * scale));
                DrawSolid(topWheel, wheelFill);
                DrawSolid(bottomWheel, wheelFill);
                DrawOutlineRect(topWheel, thin, secondary);
                DrawOutlineRect(bottomWheel, thin, secondary);
            }

            // Front crew / driver section.
            var driverSection = PixelSnapBtrRect(new Rect(
                root.x + 45f * scale,
                root.y + 25f * scale,
                44f * scale,
                56f * scale));
            DrawSolid(driverSection, sectionFill);
            DrawOutlineRect(driverSection, thin, faint);
            DrawOutlineRect(PixelSnapBtrRect(new Rect(
                driverSection.x + 7f * scale,
                driverSection.y + 8f * scale,
                15f * scale,
                13f * scale)), thin, secondary);
            DrawOutlineRect(PixelSnapBtrRect(new Rect(
                driverSection.x + 7f * scale,
                driverSection.y + 35f * scale,
                15f * scale,
                13f * scale)), thin, secondary);

            // Turret: simple octagonal impression built from a core box and four short diagonals.
            var turret = PixelSnapBtrRect(new Rect(
                root.x + 96f * scale,
                root.y + 34f * scale,
                35f * scale,
                38f * scale));
            DrawSolid(turret, sectionFill);
            DrawOutlineRect(turret, line, outline);
            DrawBtrLine(new Vector2(turret.x, turret.y + 8f * scale),
                new Vector2(turret.x + 8f * scale, turret.y), thin, secondary);
            DrawBtrLine(new Vector2(turret.xMax - 8f * scale, turret.y),
                new Vector2(turret.xMax, turret.y + 8f * scale), thin, secondary);
            DrawBtrLine(new Vector2(turret.x, turret.yMax - 8f * scale),
                new Vector2(turret.x + 8f * scale, turret.yMax), thin, secondary);
            DrawBtrLine(new Vector2(turret.xMax - 8f * scale, turret.yMax),
                new Vector2(turret.xMax, turret.yMax - 8f * scale), thin, secondary);

            // Cannon points toward the bow. A second faint line gives it a compact HUD-glyph feel.
            DrawSolid(PixelSnapBtrRect(new Rect(
                root.x + 21f * scale,
                turret.center.y - 1.35f * scale,
                turret.x - (root.x + 21f * scale),
                2.7f * scale)), outline);
            DrawSolid(PixelSnapBtrRect(new Rect(
                root.x + 17f * scale,
                turret.center.y - 2.35f * scale,
                9f * scale,
                4.7f * scale)), secondary);

            // Passenger bay. Live seat icons are drawn on top of this neutral compartment.
            var passengerBay = PixelSnapBtrRect(new Rect(
                root.x + 128f * scale,
                root.y + 24f * scale,
                62f * scale,
                58f * scale));
            DrawSolid(passengerBay, new Color(0.72f, 0.79f, 0.81f, 0.035f * opacity));
            DrawOutlineRect(passengerBay, thin, secondary);
            DrawSolid(PixelSnapBtrRect(new Rect(
                passengerBay.center.x - thin * 0.5f,
                passengerBay.y + 4f * scale,
                thin,
                passengerBay.height - 8f * scale)), faint);

            // Rear engine deck: two coarse grilles are enough to identify the BTR layout.
            var engine = PixelSnapBtrRect(new Rect(
                root.x + 196f * scale,
                root.y + 26f * scale,
                34f * scale,
                54f * scale));
            DrawSolid(engine, sectionFill);
            DrawOutlineRect(engine, thin, secondary);
            for (var i = 0; i < 3; i++)
            {
                DrawSolid(PixelSnapBtrRect(new Rect(
                    engine.x + 6f * scale,
                    engine.y + (9f + i * 13f) * scale,
                    engine.width - 12f * scale,
                    thin)), faint);
            }

            // Minimal roof/hatch lines. Stop here on purpose: too much detail makes the HUD noisy.
            DrawOutlineRect(PixelSnapBtrRect(new Rect(
                root.x + 137f * scale,
                root.y + 17f * scale,
                15f * scale,
                8f * scale)), thin, faint);
            DrawOutlineRect(PixelSnapBtrRect(new Rect(
                root.x + 166f * scale,
                root.y + 17f * scale,
                15f * scale,
                8f * scale)), thin, faint);
        }

        internal static void ReleaseBtrPassengerHudResources()
        {
            if (_btrPassengerTopViewTexture != null)
            {
                Object.Destroy(_btrPassengerTopViewTexture);
                _btrPassengerTopViewTexture = null;
            }

            _btrPassengerTopViewTextureTried = false;
            for (var i = 0; i < BtrSeatTextures.Length; i++)
            {
                if (BtrSeatTextures[i] != null)
                {
                    Object.Destroy(BtrSeatTextures[i]);
                    BtrSeatTextures[i] = null;
                }
            }
            if (_btrGaugeFaceTexture != null)
            {
                Object.Destroy(_btrGaugeFaceTexture);
                _btrGaugeFaceTexture = null;
            }
        }

        private static Texture2D GetBtrPassengerTopViewTexture()
        {
            if (_btrPassengerTopViewTexture != null)
                return _btrPassengerTopViewTexture;
            if (_btrPassengerTopViewTextureTried)
                return null;

            _btrPassengerTopViewTextureTried = true;

            try
            {
                var assembly = typeof(ImpactGui).Assembly;
                using (var stream = assembly.GetManifestResourceStream(BtrPassengerTopViewResourceName))
                {
                    if (stream == null)
                        return null;

                    using (var memory = new System.IO.MemoryStream())
                    {
                        stream.CopyTo(memory);
                        var bytes = memory.ToArray();
                        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
                        {
                            name = "ImpactCue.BtrPassengerTopViewSimple",
                            wrapMode = TextureWrapMode.Clamp,
                            filterMode = FilterMode.Bilinear,
                            hideFlags = HideFlags.HideAndDontSave
                        };

                        if (!ImageConversion.LoadImage(texture, (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)bytes, true))
                        {
                            Object.Destroy(texture);
                            return null;
                        }

                        _btrPassengerTopViewTexture = texture;
                    }
                }
            }
            catch
            {
                if (_btrPassengerTopViewTexture != null)
                {
                    Object.Destroy(_btrPassengerTopViewTexture);
                    _btrPassengerTopViewTexture = null;
                }
            }

            return _btrPassengerTopViewTexture;
        }

        private static void DrawBtrLine(Vector2 start, Vector2 end, float thickness, Color color)
        {
            var delta = end - start;
            var length = delta.magnitude;
            if (length <= 0.01f)
                return;

            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            DrawRotatedBar((start + end) * 0.5f, length, thickness, angle, color);
        }

        // Empty / occupied / local. Cache only artwork, never live occupancy.
        private static readonly Texture2D[] BtrSeatTextures = new Texture2D[3];

        private static void DrawBtrPassengerSeat(
            Rect rect,
            bool occupied,
            bool current,
            float opacity)
        {
            // Local seat wins even while the synchronized occupied flag is catching up.
            var state = current ? 2 : occupied ? 1 : 0;
            var texture = GetBtrSeatTexture(state);
            var previousColor = GUI.color;
            try
            {
                GUI.color = new Color(1f, 1f, 1f, opacity);
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            }
            finally { GUI.color = previousColor; }
        }

        private static Texture2D GetBtrSeatTexture(int state)
        {
            if (BtrSeatTextures[state] != null)
                return BtrSeatTextures[state];

            const int size = 64;
            const float extent = 20f;
            var aa = extent / size;
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f) * extent / size - 10f;
                    var dy = (y + 0.5f) * extent / size - 10f;
                    var radius = Mathf.Sqrt(dx * dx + dy * dy);
                    Color color;
                    if (state == 0)
                    {
                        // A real hollow ring: the center has zero alpha.
                        var coverage = Mathf.Clamp01((0.5f - Mathf.Abs(radius - 6.3f)) / aa + 0.5f);
                        color = new Color(0.76f, 0.83f, 0.87f, coverage * 0.48f);
                    }
                    else
                    {
                        // Dark separator keeps the solid dot readable over the BTR lines.
                        var halo = Mathf.Clamp01((6.5f - radius) / aa + 0.5f);
                        var fill = Mathf.Clamp01((5.1f - radius) / aa + 0.5f);
                        var alpha = fill + (1f - fill) * halo * 0.78f;
                        var tint = state == 2
                            ? new Color(0.83f, 1f, 0.43f, 1f)
                            : new Color(0.96f, 0.99f, 1f, 1f);
                        // Straight-alpha composition avoids dark fringes on the dot edge.
                        color = alpha > 0f
                            ? new Color((tint.r * fill + 0.025f * halo * 0.78f * (1f - fill)) / alpha,
                                (tint.g * fill + 0.035f * halo * 0.78f * (1f - fill)) / alpha,
                                (tint.b * fill + 0.045f * halo * 0.78f * (1f - fill)) / alpha, alpha)
                            : new Color(0f, 0f, 0f, 0f);
                        if (state == 2 && radius > 7f)
                        {
                            // Local seat gets a second shape cue as well as its lime color.
                            var ring = Mathf.Clamp01((0.5f - Mathf.Abs(radius - 8f)) / aa + 0.5f);
                            color = new Color(tint.r, tint.g, tint.b, ring * 0.95f);
                        }
                    }
                    pixels[y * size + x] = color;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                name = "ImpactCue.BtrSeat." + state,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            BtrSeatTextures[state] = texture;
            return texture;
        }

        private static void DrawCircleFill(Rect rect, Color color)
        {
            var radiusX = rect.width * 0.5f;
            var radiusY = rect.height * 0.5f;
            var centerX = rect.x + radiusX;
            var centerY = rect.y + radiusY;
            var minY = Mathf.FloorToInt(rect.y);
            var maxY = Mathf.CeilToInt(rect.yMax);
            for (var y = minY; y < maxY; y++)
            {
                var dy = ((y + 0.5f) - centerY) / Mathf.Max(0.001f, radiusY);
                if (dy < -1f || dy > 1f)
                    continue;

                var dx = Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)) * radiusX;
                var left = centerX - dx;
                var width = dx * 2f;
                if (width <= 0.1f)
                    continue;

                DrawSolid(new Rect(left, y, width, 1f), color);
            }
        }

        // One screen-space convention for the dial, labels and needle:
        // 0 degrees points right; positive angles turn clockwise (GUI Y points down).
        // 0 km/h = lower left, 50 = top, 100 = lower right. Never wrap this sweep.
        private const float BtrGaugeMaximumKmh = 100f;
        private const float BtrGaugeStartDegrees = 135f;
        private const float BtrGaugeSweepDegrees = 270f;
        private static readonly string[] BtrGaugeLabels = { "0", "20", "40", "60", "80", "100" };
        private static readonly Vector2[] BtrGaugeDirections = CreateBtrGaugeDirections();
        private static Texture2D _btrGaugeFaceTexture;

        private static Vector2 BtrGaugeDirection(float kmh)
        {
            var angle = (BtrGaugeStartDegrees + BtrGaugeSweepDegrees *
                Mathf.Clamp01(kmh / BtrGaugeMaximumKmh)) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private static Vector2[] CreateBtrGaugeDirections()
        {
            var directions = new Vector2[21];
            for (var i = 0; i < directions.Length; i++)
                directions[i] = BtrGaugeDirection(i * 5f);
            return directions;
        }

        // Rasterize only the fixed face, rim and ticks, once. Each repaint draws one
        // texture instead of hundreds of overlapping scanline rectangles. The texture
        // contains real transparent pixels; a translucent fill cannot erase a solid rim.
        private static Texture2D GetBtrGaugeFaceTexture()
        {
            if (_btrGaugeFaceTexture != null)
                return _btrGaugeFaceTexture;

            const int size = 256;
            const float extent = 80f;
            var pixels = new Color[size * size];
            var aa = extent / size;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    // Texture Y is bottom-up; convert to the same coordinates as IMGUI.
                    var point = new Vector2((x + 0.5f) * extent / size - 40f,
                        40f - (y + 0.5f) * extent / size);
                    var radius = point.magnitude;
                    var color = new Color(0.025f, 0.035f, 0.045f,
                        0.64f * Mathf.Clamp01((37f - radius) / aa + 0.5f));
                    var degrees = Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg;
                    var progress = Mathf.Repeat(degrees - BtrGaugeStartDegrees, 360f);
                    var rimCoverage = progress <= BtrGaugeSweepDegrees
                        ? Mathf.Clamp01((0.55f - Mathf.Abs(radius - 36.5f)) / aa + 0.5f)
                        : 0f;
                    color = Color.Lerp(color, new Color(0.74f, 0.80f, 0.84f, 0.88f), rimCoverage);

                    // A restrained red arc from 80 through 100, using the same sweep.
                    if (progress >= BtrGaugeSweepDegrees * 0.8f && progress <= BtrGaugeSweepDegrees)
                    {
                        var coverage = Mathf.Clamp01((0.7f - Mathf.Abs(radius - 34f)) / aa + 0.5f);
                        color = Color.Lerp(color, new Color(0.93f, 0.24f, 0.21f, 0.92f), coverage);
                    }

                    for (var i = 0; i < BtrGaugeDirections.Length; i++)
                    {
                        var major = i % 4 == 0;
                        var inner = major ? 28.5f : 31f;
                        var direction = BtrGaugeDirections[i];
                        var along = Mathf.Clamp(Vector2.Dot(point, direction), inner, 33f);
                        var distance = (point - direction * along).magnitude;
                        var coverage = Mathf.Clamp01(((major ? 0.65f : 0.35f) - distance) / aa + 0.5f);
                        var tickColor = i >= 16
                            ? new Color(0.96f, 0.28f, 0.24f, 0.96f)
                            : new Color(0.92f, 0.96f, 0.98f, major ? 0.96f : 0.64f);
                        color = Color.Lerp(color, tickColor, coverage);
                    }
                    pixels[y * size + x] = color;
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                name = "ImpactCue.BtrSpeedometerFace",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _btrGaugeFaceTexture = texture;
            return texture;
        }

        private static void DrawBtrPassengerStatus(
            Rect root,
            BtrPassengerHudSnapshot snapshot,
            int passengerCount,
            bool editing,
            float scale,
            float opacity)
        {
            var vehicleState = editing ? EBtrState.Running : snapshot.VehicleState;
            var currentSpeed = editing ? 8.5f : snapshot.CurrentSpeed;
            // Preserve the existing CurrentSpeed * 3.6 convention. EFT's implementation
            // is not shipped in this source; verify its units against SPT in-game.
            var speedValid = !float.IsNaN(currentSpeed) && !float.IsInfinity(currentSpeed);
            var speedKmh = speedValid ? Mathf.Clamp(currentSpeed * 3.6f, 0f, 999f) : 0f;
            var kmh = speedValid ? Mathf.RoundToInt(speedKmh) : -1;
            var pauseSeconds = editing ? 18 : Mathf.Max(0, snapshot.TimeToEndPause);
            var moving = vehicleState == EBtrState.Running;

            if (_btrPassengerCachedSpeedKmh != kmh)
            {
                _btrPassengerCachedSpeedKmh = kmh;
                _btrPassengerCachedSpeedLabel = speedValid ? kmh.ToString() : "--";
            }
            if (_btrPassengerCachedPauseSeconds != pauseSeconds)
            {
                _btrPassengerCachedPauseSeconds = pauseSeconds;
                _btrPassengerCachedPauseLabel = pauseSeconds + "s";
            }

            // Add 12 logical pixels between the approved BTR artwork and gauge.
            // The 342 x 116 root also covers the shifted gauge for drag/wheel editing.
            var center = new Vector2(root.x + 298f * scale, root.y + 44f * scale);
            var labelColor = new Color(0.96f, 0.99f, 1f, opacity);
            var faintColor = new Color(0.78f, 0.84f, 0.88f, 0.82f * opacity);
            var red = new Color(0.98f, 0.25f, 0.21f, opacity);
            var accent = moving
                ? new Color(0.72f, 0.94f, 0.82f, opacity)
                : new Color(0.96f, 0.84f, 0.48f, opacity);

            if (Plugin.BtrPassengerHudShowSpeed == null || Plugin.BtrPassengerHudShowSpeed.Value)
            {
                var oldColor = GUI.color;
                try
                {
                    GUI.color = new Color(1f, 1f, 1f, opacity);
                    GUI.DrawTexture(new Rect(center.x - 40f * scale, center.y - 40f * scale,
                        80f * scale, 80f * scale), GetBtrGaugeFaceTexture(), ScaleMode.StretchToFill, true);
                }
                finally { GUI.color = oldColor; }
    
                _btrPassengerInfoStyle.fontSize = Mathf.Max(5, Mathf.RoundToInt(7f * scale));
                for (var i = 0; i < BtrGaugeLabels.Length; i++)
                {
                    var position = center + BtrGaugeDirections[i * 4] * (23f * scale);
                    _btrPassengerInfoStyle.normal.textColor = i >= 4 ? red : labelColor;
                    GUI.Label(new Rect(position.x - 9f * scale, position.y - 5f * scale,
                        18f * scale, 10f * scale), BtrGaugeLabels[i], _btrPassengerInfoStyle);
                }
    
                if (speedValid)
                {
                    // Explicit endpoints: the tip reaches toward the tick, with only a
                    // short counterweight behind the pivot. Do not center a full bar here.
                    var direction = BtrGaugeDirection(speedKmh);
                    DrawBtrLine(center - direction * (4f * scale),
                        center + direction * (16f * scale), Mathf.Max(0.8f, 1.35f * scale), red);
                }
                DrawCircleFill(new Rect(center.x - 2.4f * scale, center.y - 2.4f * scale,
                    4.8f * scale, 4.8f * scale), red);
    
                // Digital readout occupies the unused lower arc; status is outside the dial.
                _btrPassengerStatusStyle.fontSize = Mathf.Max(7, Mathf.RoundToInt(12f * scale));
                _btrPassengerStatusStyle.normal.textColor = labelColor;
                GUI.Label(new Rect(center.x - 14f * scale, center.y + 23f * scale,
                    28f * scale, 15f * scale), _btrPassengerCachedSpeedLabel, _btrPassengerStatusStyle);
                _btrPassengerInfoStyle.fontSize = Mathf.Max(5, Mathf.RoundToInt(6f * scale));
                _btrPassengerInfoStyle.normal.textColor = faintColor;
                GUI.Label(new Rect(center.x - 16f * scale, root.y + 82f * scale,
                    32f * scale, 9f * scale), "km/h", _btrPassengerInfoStyle);
    
            }

            _btrPassengerInfoStyle.fontSize = Mathf.Max(5, Mathf.RoundToInt(7f * scale));
            _btrPassengerInfoStyle.normal.textColor = accent;
            GUI.Label(new Rect(center.x - 32f * scale, root.y + 92f * scale,
                64f * scale, 10f * scale), moving ? "MOVING" : "STOPPED", _btrPassengerInfoStyle);
            _btrPassengerInfoStyle.normal.textColor = faintColor;
            if (Plugin.BtrPassengerHudShowPassengerCount == null || Plugin.BtrPassengerHudShowPassengerCount.Value)
                GUI.Label(new Rect(center.x - 32f * scale, root.y + 104f * scale,
                    28f * scale, 10f * scale), BtrPassengerCountLabels[Mathf.Clamp(passengerCount, 0, 4)], _btrPassengerInfoStyle);
            if (!moving && pauseSeconds > 0 &&
                (Plugin.BtrPassengerHudShowStopTimer == null || Plugin.BtrPassengerHudShowStopTimer.Value))
                GUI.Label(new Rect(center.x + 4f * scale, root.y + 104f * scale,
                    32f * scale, 10f * scale), _btrPassengerCachedPauseLabel, _btrPassengerInfoStyle);
        }

        private static void EnsureBtrPassengerHudStyles()
        {
            if (_btrPassengerInfoStyle == null)
            {
                _btrPassengerInfoStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Clip,
                    padding = new RectOffset(0, 0, 0, 0)
                };
            }

            if (_btrPassengerStatusStyle == null)
            {
                _btrPassengerStatusStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Clip,
                    padding = new RectOffset(0, 0, 0, 0)
                };
            }
        }

        private static Rect PixelSnapBtrRect(Rect rect)
        {
            return new Rect(
                Mathf.Round(rect.x),
                Mathf.Round(rect.y),
                Mathf.Max(1f, Mathf.Round(rect.width)),
                Mathf.Max(1f, Mathf.Round(rect.height)));
        }
    }
}
