using System.IO;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class ArmorHitIconRenderer
    {
        private const string ResourceName = "ImpactCue.HitFeedback.ArmorShield.png";
        private const float BaseHeight1080 = 20f;
        private const float WidthToHeight = 0.70f;

        private static Texture2D _shieldTexture;
        private static float _lastHitAt = -100f;
        private static float _previousHitAt = -100f;
        private static int _burstCount;
        private static int _lastTriggerFrame = -1;

        private static float _displayAlpha;
        private static float _displayScale = 1f;
        private static float _displayOffsetX;
        private static float _displayOffsetY;
        private static float _alphaVelocity;
        private static float _scaleVelocity;
        private static float _offsetXVelocity;
        private static float _offsetVelocity;
        private static float _swayDirection = 1f;
        private static bool _currentPenetrated, _broken;

        private static float _previewBurstUntil = -100f;
        private static float _nextPreviewPulseAt = -100f;

        internal static bool IsActive =>
            _displayAlpha > 0.003f || Plugin.HudTime - _lastHitAt <= GetEffectiveDuration() + 0.12f;

        internal static void Trigger(bool penetrated, bool broken = false)
        {
            if (Plugin.ArmorHitIconEnabled == null || !Plugin.ArmorHitIconEnabled.Value)
                return;
            if (penetrated && !IsPenetratedIconEnabled())
                return;
            if (!penetrated && !IsBlockedIconEnabled())
                return;

            if (Time.frameCount == _lastTriggerFrame)
            {
                _broken |= broken;
                if (penetrated)
                    _currentPenetrated = true;
                return;
            }

            _lastTriggerFrame = Time.frameCount;
            _broken = broken;
            _currentPenetrated = penetrated;
            TriggerCore(Plugin.HudTime);
        }

        internal static void Preview()
        {
            if (Plugin.ArmorHitIconEnabled == null || !Plugin.ArmorHitIconEnabled.Value)
                return;

            if (!HasEnabledVariant())
                return;

            ResetMotionOnly();
            var now = Plugin.HudTime;
            _previewBurstUntil = now + 0.62f;
            _nextPreviewPulseAt = now;
            _currentPenetrated = !IsBlockedIconEnabled() && IsPenetratedIconEnabled();
            TriggerCore(now);
        }

        internal static void Draw()
        {
            if (Plugin.ArmorHitIconEnabled == null || !Plugin.ArmorHitIconEnabled.Value)
                return;

            var currentEvent = Event.current;
            if (currentEvent != null && currentEvent.type != EventType.Repaint)
                return;

            EnsureTexture();
            if (_shieldTexture == null)
                return;

            var now = Plugin.HudTime;
            AdvancePreviewBurst(now);
            UpdateMotion(now);
            if (_displayAlpha <= 0.003f)
                return;
            if (_currentPenetrated ? !IsPenetratedIconEnabled() : !IsBlockedIconEnabled())
                return;

            DrawIcon(_displayAlpha, _displayScale, _displayOffsetX, _displayOffsetY, _currentPenetrated, _broken);
        }

        internal static void DrawHudEditorPreview()
        {
            if (Plugin.ArmorHitIconEnabled == null || !Plugin.ArmorHitIconEnabled.Value)
                return;

            var currentEvent = Event.current;
            if (currentEvent != null && currentEvent.type != EventType.Repaint)
                return;

            EnsureTexture();
            if (_shieldTexture == null || !HasEnabledVariant())
                return;

            DrawIcon(0.95f, 1f, 0f, 0f, IsPenetratedIconEnabled());
        }

        internal static Rect GetHudEditorBounds()
        {
            var mainRect = GetConfiguredRect(1f, 0f, 0f);
            const float minimumWidth = 38f;
            const float minimumHeight = 44f;
            var width = Mathf.Max(mainRect.width + 12f, minimumWidth);
            var height = Mathf.Max(mainRect.height + 12f, minimumHeight);
            return CenteredRect(mainRect.center, width, height);
        }

        internal static void DrawSettingsPreview(float previewElapsed)
        {
            if (Plugin.ArmorHitIconEnabled == null || !Plugin.ArmorHitIconEnabled.Value)
                return;

            var currentEvent = Event.current;
            if (currentEvent != null && currentEvent.type != EventType.Repaint)
                return;

            EnsureTexture();
            if (_shieldTexture == null)
                return;

            const float cycle = 1.10f;
            const float burstLength = 0.50f;
            const float pulseInterval = 0.075f;
            var previewTime = Mathf.Max(0f, previewElapsed);
            var phase = Mathf.Repeat(previewTime, cycle);
            var previewPenetrated = Mathf.FloorToInt(previewTime / cycle) % 2 == 1;
            var duration = GetEffectiveDuration();
            var alpha = 0f;
            var scale = 1f;
            var x = 0f;
            var y = 0f;

            if (phase <= burstLength + duration)
            {
                var inBurst = phase <= burstLength;
                var sincePulse = inBurst ? Mathf.Repeat(phase, pulseInterval) : phase - burstLength;
                var pulseT = Mathf.Clamp01(sincePulse / 0.075f);
                var pulse = 1f - Smooth01(pulseT);
                var motion = GetMotionStrength();

                if (inBurst)
                {
                    alpha = 1f;
                    var burstProgress = Mathf.Clamp01(phase / burstLength);
                    var pulseIndex = Mathf.FloorToInt(phase / pulseInterval);
                    var swayDirection = (pulseIndex & 1) == 0 ? -1f : 1f;
                    scale += (0.038f + 0.010f * burstProgress) * pulse * motion;
                    x += swayDirection * (1.8f + 0.7f * burstProgress) * motion;
                    y -= (2.2f + 1.0f * burstProgress) * pulse * motion;
                }
                else
                {
                    var fade = 1f - Mathf.Clamp01((phase - burstLength) / Mathf.Max(0.05f, duration));
                    alpha = Smooth01(fade);
                    scale += 0.018f * fade * motion;
                    y -= 1.0f * fade * motion;
                }
            }

            if (alpha > 0.003f && HasEnabledVariant())
            {
                if (previewPenetrated && !IsPenetratedIconEnabled())
                    previewPenetrated = false;
                else if (!previewPenetrated && !IsBlockedIconEnabled())
                    previewPenetrated = true;

                if (previewPenetrated ? IsPenetratedIconEnabled() : IsBlockedIconEnabled())
                    DrawIcon(alpha, scale, x, y, previewPenetrated, Mathf.FloorToInt(previewTime / cycle) % 3 == 2);
            }
        }

        private static void TriggerCore(float now)
        {
            var sustain = GetSustainWindow();
            var interval = now - _lastHitAt;
            _previousHitAt = _lastHitAt;
            _lastHitAt = now;

            if (interval >= 0f && interval <= Mathf.Max(0.04f, sustain * 1.35f))
            {
                _burstCount = Mathf.Min(_burstCount + 1, 6);
                _swayDirection = (_burstCount & 1) == 0 ? -1f : 1f;
            }
            else
            {
                _burstCount = 1;
                _swayDirection = 1f;
            }
        }

        private static void AdvancePreviewBurst(float now)
        {
            if (now > _previewBurstUntil)
                return;

            if (now + 0.0001f < _nextPreviewPulseAt)
                return;

            TriggerCore(now);
            _nextPreviewPulseAt = now + 0.075f;
        }

        private static void UpdateMotion(float now)
        {
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.05f);
            var duration = GetEffectiveDuration();
            var sinceHit = now - _lastHitAt;
            var active = sinceHit >= 0f && sinceHit <= duration;
            var sustainWindow = GetSustainWindow();
            var lastInterval = _lastHitAt - _previousHitAt;
            var sustained = active && _burstCount >= 2 && lastInterval >= 0f &&
                            lastInterval <= Mathf.Max(0.04f, sustainWindow * 1.35f) &&
                            sinceHit <= sustainWindow * 1.20f;

            var motion = GetMotionStrength();
            var pulseT = Mathf.Clamp01(sinceHit / 0.085f);
            var pulse = active ? 1f - Smooth01(pulseT) : 0f;
            var burstWeight = Mathf.Clamp01((_burstCount - 1) / 5f);

            var targetAlpha = active ? 1f : 0f;
            var targetScale = 1f;
            var targetX = 0f;
            var targetY = 0f;

            if (active)
            {
                targetScale += pulse * 0.045f * motion;
                targetX += _swayDirection * pulse * 0.45f * motion;
                targetY -= pulse * 2.6f * motion;

                if (sustained)
                {
                    var swayAmplitude = 2.0f + 0.8f * burstWeight;
                    targetX = _swayDirection * swayAmplitude * motion;
                    targetScale += 0.012f * burstWeight * motion;
                    targetY -= 1.25f * burstWeight * motion;
                }
            }

            _displayAlpha = Mathf.SmoothDamp(
                _displayAlpha, targetAlpha, ref _alphaVelocity,
                active ? 0.022f : 0.055f, Mathf.Infinity, dt);
            _displayScale = Mathf.SmoothDamp(
                _displayScale, targetScale, ref _scaleVelocity,
                active ? 0.028f : 0.060f, Mathf.Infinity, dt);
            _displayOffsetX = Mathf.SmoothDamp(
                _displayOffsetX, targetX, ref _offsetXVelocity,
                active ? 0.024f : 0.055f, Mathf.Infinity, dt);
            _displayOffsetY = Mathf.SmoothDamp(
                _displayOffsetY, targetY, ref _offsetVelocity,
                active ? 0.030f : 0.065f, Mathf.Infinity, dt);
        }

        private static void DrawIcon(float animationAlpha, float animationScale, float motionOffsetX, float motionOffsetY, bool penetrated, bool broken = false)
        {
            if (penetrated && !IsPenetratedIconEnabled())
                return;

            var screenScale = Mathf.Clamp(Screen.height / 1080f, 0.70f, 1.60f);
            var mainRect = GetConfiguredRect(animationScale, motionOffsetX, motionOffsetY);

            var configuredColor = penetrated
                ? (Plugin.ArmorHitIconColor != null
                    ? Plugin.ArmorHitIconColor.Value
                    : new Color(0.16f, 0.62f, 1.00f, 1f))
                : (Plugin.ArmorHitIconBlockedColor != null
                    ? Plugin.ArmorHitIconBlockedColor.Value
                    : new Color(1.00f, 0.29f, 0.29f, 1f));
            var opacity = Plugin.ArmorHitIconOpacity != null
                ? Mathf.Clamp01(Plugin.ArmorHitIconOpacity.Value)
                : 0.84f;
            var globalOpacity = Plugin.GlobalHudOpacity != null ? Mathf.Clamp01(Plugin.GlobalHudOpacity.Value) : 1f;
            var colorAlpha = Mathf.Clamp01(configuredColor.a);
            var finalAlpha = Mathf.Clamp01(animationAlpha) * opacity * globalOpacity * colorAlpha;
            if (finalAlpha <= 0.001f)
                return;

            var custom = Plugin.CustomShield.Value ? CustomFactionIconManager.ArmorIcon(broken) : null;
            var icon = custom ?? _shieldTexture;
            var previous = GUI.color;
            try
            {
                GUI.color = new Color(configuredColor.r, configuredColor.g, configuredColor.b, finalAlpha * 0.075f);
                GUI.DrawTexture(Expand(mainRect, 1.35f * screenScale), icon, ScaleMode.StretchToFill, true);

                GUI.color = new Color(0.025f, 0.085f, 0.15f, finalAlpha * 0.72f);
                GUI.DrawTexture(Expand(mainRect, 0.70f * screenScale), icon, ScaleMode.StretchToFill, true);

                ImpactGui.DrawHudImageOutlineOnly(mainRect, icon, ScaleMode.StretchToFill, true, finalAlpha);
                GUI.color = custom != null ? new Color(1f, 1f, 1f, finalAlpha) : new Color(configuredColor.r, configuredColor.g, configuredColor.b, finalAlpha);
                GUI.DrawTexture(mainRect, icon, ScaleMode.StretchToFill, true);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        private static Rect GetConfiguredRect(float animationScale, float motionOffsetX, float motionOffsetY)
        {
            var screenScale = Mathf.Clamp(Screen.height / 1080f, 0.70f, 1.60f);
            var globalScale = Plugin.GlobalHudScale != null ? Plugin.GlobalHudScale.Value : 1f;
            var iconScale = Plugin.ArmorHitIconScale != null ? Plugin.ArmorHitIconScale.Value : 1f;
            var height = BaseHeight1080 * screenScale * globalScale * Mathf.Max(0.1f, iconScale) * animationScale;
            var width = height * WidthToHeight;

            var baseX = Plugin.HitMarkerX != null
                ? Mathf.Clamp01(Plugin.HitMarkerX.Value) * Screen.width
                : Screen.width * 0.5f;
            var baseY = Plugin.HitMarkerY != null
                ? Mathf.Clamp01(Plugin.HitMarkerY.Value) * Screen.height
                : Screen.height * 0.5f;
            var offsetX = Plugin.ArmorHitIconOffsetX != null
                ? Plugin.ArmorHitIconOffsetX.Value * screenScale
                : 0f;
            var offsetY = Plugin.ArmorHitIconOffsetY != null
                ? Plugin.ArmorHitIconOffsetY.Value * screenScale
                : 12f * screenScale;

            var center = new Vector2(
                baseX + offsetX + motionOffsetX * screenScale,
                baseY + offsetY + motionOffsetY * screenScale);
            return CenteredRect(center, width, height);
        }

        internal static void Reset()
        {
            _lastHitAt = -100f;
            _previousHitAt = -100f;
            _burstCount = 0;
            _lastTriggerFrame = -1;
            _broken = false;
            _previewBurstUntil = -100f;
            _nextPreviewPulseAt = -100f;
            ResetMotionOnly();
        }

        private static void ResetMotionOnly()
        {
            _displayAlpha = 0f;
            _displayScale = 1f;
            _displayOffsetX = 0f;
            _displayOffsetY = 0f;
            _alphaVelocity = 0f;
            _scaleVelocity = 0f;
            _offsetXVelocity = 0f;
            _offsetVelocity = 0f;
            _swayDirection = 1f;
            _currentPenetrated = false;
        }

        internal static void Shutdown()
        {
            Reset();
            if (_shieldTexture == null)
                return;

            try { UnityEngine.Object.Destroy(_shieldTexture); } catch { }
            _shieldTexture = null;
        }

        private static bool IsPenetratedIconEnabled()
        {
            return Plugin.PenetratedArmorHitIconEnabled == null || Plugin.PenetratedArmorHitIconEnabled.Value;
        }

        private static bool IsBlockedIconEnabled()
        {
            return Plugin.BlockedArmorHitIconEnabled == null || Plugin.BlockedArmorHitIconEnabled.Value;
        }

        private static bool HasEnabledVariant()
        {
            return IsPenetratedIconEnabled() || IsBlockedIconEnabled();
        }

        private static float GetEffectiveDuration()
        {
            return Plugin.ArmorHitIconDuration != null
                ? Mathf.Max(0.06f, Plugin.ArmorHitIconDuration.Value)
                : 0.16f;
        }

        private static float GetMotionStrength()
        {
            return Plugin.ArmorHitIconMotionStrength != null
                ? Mathf.Clamp(Plugin.ArmorHitIconMotionStrength.Value, 0f, 2f)
                : 0.85f;
        }

        private static float GetSustainWindow()
        {
            return Plugin.ArmorHitIconSustainWindow != null
                ? Mathf.Clamp(Plugin.ArmorHitIconSustainWindow.Value, 0.02f, 0.25f)
                : 0.085f;
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private static Rect CenteredRect(Vector2 center, float width, float height)
        {
            return new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);
        }

        private static Rect Expand(Rect rect, float amount)
        {
            return new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);
        }

        private static void EnsureTexture()
        {
            if (_shieldTexture != null)
                return;

            try
            {
                var assembly = typeof(ArmorHitIconRenderer).Assembly;
                using (var stream = assembly.GetManifestResourceStream(ResourceName))
                {
                    if (stream == null)
                    {
                        Plugin.Log?.LogWarning("ImpactCue: embedded Armor Hit Icon resource is missing: " + ResourceName);
                        return;
                    }

                    using (var memory = new MemoryStream())
                    {
                        stream.CopyTo(memory);
                        var bytes = memory.ToArray();
                        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
                        {
                            name = "ImpactCue_ArmorHitShield",
                            filterMode = FilterMode.Bilinear,
                            wrapMode = TextureWrapMode.Clamp,
                            hideFlags = HideFlags.HideAndDontSave
                        };

                        if (!ImageConversion.LoadImage(texture, bytes, true) || texture.width < 2 || texture.height < 2)
                        {
                            UnityEngine.Object.Destroy(texture);
                            Plugin.Log?.LogWarning("ImpactCue: embedded Armor Hit Icon could not be decoded.");
                            return;
                        }

                        _shieldTexture = texture;
                    }
                }
            }
            catch (System.Exception ex)
            {
                Plugin.Debug("Armor Hit Icon load failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }
}
