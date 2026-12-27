using System;
using System.Collections.Generic;
using EFT.UI;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Dizzlow.ImpactCue
{
    internal sealed class NativeLevelIcon
    {
        private static readonly Dictionary<int, (NativeLevelIcon Icon, float RetryAt)> Cache = new();
        private static GameObject _host;
        private static Image _image;
        private static bool _reportedError;

        internal readonly Texture2D Texture;
        internal readonly Rect Uv;
        internal readonly Color Tint;
        private readonly float _aspect;

        private NativeLevelIcon(Texture2D texture, Rect uv, Color tint)
        {
            Texture = texture;
            Uv = uv;
            Tint = tint;
            _aspect = Math.Abs(uv.width * texture.width / (uv.height * texture.height));
        }

        internal Rect Fit(Rect slot)
        {
            var width = Math.Min(slot.width, slot.height * _aspect);
            var height = width / _aspect;
            return new Rect(slot.x + (slot.width - width) * 0.5f, slot.y + (slot.height - height) * 0.5f, width, height);
        }

        internal static NativeLevelIcon Get(int level)
        {
            if (level <= 0) return null;
            if (Cache.TryGetValue(level, out var cached))
            {
                if (cached.Icon != null && cached.Icon.Texture != null) return cached.Icon;
                if (Time.unscaledTime < cached.RetryAt) return null;
            }

            NativeLevelIcon icon = null;
            try
            {
                icon = Resolve(level);
            }
            catch (Exception ex)
            {
                if (!_reportedError)
                {
                    _reportedError = true;
                    Plugin.Debug("Level icon unavailable: " + ex.Message);
                }
            }

            if (Cache.Count >= 128) Cache.Clear();
            Cache[level] = (icon, icon == null ? Time.unscaledTime + 2f : 0f);
            return icon;
        }

        private static NativeLevelIcon Resolve(int level)
        {
            if (_image == null)
            {
                if (_host != null) UnityEngine.Object.Destroy(_host);
                _host = new GameObject("ImpactCue Level Icon", Il2CppType.Of<RectTransform>());
                _host.SetActive(false);
                _host.hideFlags = HideFlags.HideAndDontSave;
                _image = _host.AddComponent<Image>();
                _image.raycastTarget = false;
            }

            _image.overrideSprite = null;
            _image.sprite = null;
            _image.color = Color.white;
            PlayerLevelPanel.SetLevelIcon(_image, level);
            var sprite = _image.overrideSprite ?? _image.sprite;
            if (sprite == null || _image.color.a <= 0f) return null;
            var texture = sprite.texture;
            if (texture == null || texture.width <= 0 || texture.height <= 0) return null;

            var bounds = DataUtility.GetOuterUV(sprite);
            if (!(bounds.x >= 0f && bounds.y >= 0f && bounds.z <= 1f && bounds.w <= 1f &&
                  bounds.z > bounds.x && bounds.w > bounds.y)) return null;
            var uv = new Rect(bounds.x, bounds.y, bounds.z - bounds.x, bounds.w - bounds.y);
            if (sprite.packed)
            {
                var rotation = sprite.packingRotation;
                if (rotation == SpritePackingRotation.Any) return null;
                if (rotation is SpritePackingRotation.FlipHorizontal or SpritePackingRotation.Rotate180)
                {
                    uv.x += uv.width;
                    uv.width = -uv.width;
                }
                if (rotation is SpritePackingRotation.FlipVertical or SpritePackingRotation.Rotate180)
                {
                    uv.y += uv.height;
                    uv.height = -uv.height;
                }
            }
            return new NativeLevelIcon(texture, uv, _image.color);
        }

        internal static void Clear()
        {
            Cache.Clear();
            _reportedError = false;
            try
            {
                if (_host != null) UnityEngine.Object.Destroy(_host);
            }
            catch (Exception ex)
            {
                Plugin.Debug("Level icon cleanup: " + ex.Message);
            }
            _image = null;
            _host = null;
        }
    }
}
