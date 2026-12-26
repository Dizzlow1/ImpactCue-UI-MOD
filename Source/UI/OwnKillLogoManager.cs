using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class OwnKillLogoManager
    {
        private const long MaxFileBytes = 8L * 1024L * 1024L;
        private const int MaxDimension = 2048;
        private const float FileMetadataCheckInterval = 1f;
        private static Texture2D _texture;
        private static string _loadedFile = string.Empty;
        private static string _lastCheckedFile = string.Empty;
        private static long _loadedLength = -1L;
        private static long _loadedWriteTicks = -1L;
        private static float _nextFileMetadataCheckAt;
        private static readonly Dictionary<OwnKillLogoPreset, Texture2D> PresetTextures = new Dictionary<OwnKillLogoPreset, Texture2D>();
        internal static string DirectoryPath { get; private set; } = string.Empty;

        internal static void Initialize()
        {
            try
            {
                var assemblyDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
                DirectoryPath = Path.Combine(assemblyDirectory, "KillFeedLogos");
                Directory.CreateDirectory(DirectoryPath);
            }
            catch (Exception ex)
            {
                Plugin.Debug("Could not create KillFeedLogos directory: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        internal static void PreloadConfiguredTexture()
        {
            GetConfiguredTexture();
        }

        internal static Texture2D GetConfiguredTexture()
        {
            if (Plugin.OwnKillLogoEnabled == null || !Plugin.OwnKillLogoEnabled.Value)
                return null;

            var preset = Plugin.OwnKillLogoPresetEntry != null ? Plugin.OwnKillLogoPresetEntry.Value : OwnKillLogoPreset.Diamond;
            if (preset != OwnKillLogoPreset.CustomImage)
                return GetPresetTexture(preset);
            if (Plugin.OwnKillLogoFile == null)
                return null;

            var fileName = (Plugin.OwnKillLogoFile.Value ?? string.Empty).Trim();
            if (!IsSafeSupportedFileName(fileName) || string.IsNullOrWhiteSpace(DirectoryPath))
                return null;

            var now = Time.unscaledTime;
            var sameLoadedFile = string.Equals(_loadedFile, fileName, StringComparison.OrdinalIgnoreCase);
            var sameCheckedFile = string.Equals(_lastCheckedFile, fileName, StringComparison.OrdinalIgnoreCase);
            if (sameCheckedFile && now < _nextFileMetadataCheckAt)
                return sameLoadedFile ? _texture : null;

            _lastCheckedFile = fileName;
            _nextFileMetadataCheckAt = now + FileMetadataCheckInterval;

            string path;
            try
            {
                path = Path.GetFullPath(Path.Combine(DirectoryPath, fileName));
                var root = Path.GetFullPath(DirectoryPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                           Path.DirectorySeparatorChar;
                if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    return null;
            }
            catch { return null; }

            FileInfo info;
            try { info = new FileInfo(path); }
            catch { return null; }
            if (!info.Exists || info.Length < 16L || info.Length > MaxFileBytes)
            {
                if (sameLoadedFile)
                {
                    ReleaseTexture();
                    _loadedLength = -1L;
                    _loadedWriteTicks = -1L;
                }
                return null;
            }

            var length = info.Length;
            var writeTicks = info.LastWriteTimeUtc.Ticks;
            if (sameLoadedFile && _loadedLength == length && _loadedWriteTicks == writeTicks)
                return _texture;

            ReleaseTexture();
            _loadedFile = fileName;
            _loadedLength = length;
            _loadedWriteTicks = writeTicks;

            Texture2D pendingTexture = null;
            try
            {
                var bytes = File.ReadAllBytes(path);
                if (bytes == null || bytes.Length < 16 || bytes.LongLength > MaxFileBytes)
                    return null;

                var extension = Path.GetExtension(path);
                if (!ExternalCrosshairManager.TryReadImageDimensions(bytes, extension, out var width, out var height) ||
                    width < 2 || height < 2 || width > MaxDimension || height > MaxDimension)
                {
                    Plugin.Debug("Own Kill logo skipped because dimensions are invalid or outside 2-2048 px: " + fileName);
                    return null;
                }

                pendingTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                pendingTexture.name = "ImpactCue Own Kill Logo - " + fileName;
                pendingTexture.wrapMode = TextureWrapMode.Clamp;
                pendingTexture.filterMode = FilterMode.Bilinear;
                pendingTexture.hideFlags = HideFlags.DontSave;
                if (!ImageConversion.LoadImage(pendingTexture, bytes, true) || pendingTexture.width < 2 || pendingTexture.height < 2 ||
                    pendingTexture.width > MaxDimension || pendingTexture.height > MaxDimension)
                    return null;

                _texture = pendingTexture;
                pendingTexture = null;
                return _texture;
            }
            catch (Exception ex)
            {
                Plugin.Debug("Own Kill logo load failed: " + ex.GetType().Name + ": " + ex.Message);
                _loadedLength = -1L;
                _loadedWriteTicks = -1L;
                return null;
            }
            finally
            {
                if (pendingTexture != null)
                    try { UnityEngine.Object.Destroy(pendingTexture); } catch { }
            }
        }

        internal static string[] DiscoverFileOptions()
        {
            var names = new List<string> { "own-kill-logo.png" };
            try
            {
                if (string.IsNullOrWhiteSpace(DirectoryPath))
                    Initialize();
                if (!Directory.Exists(DirectoryPath))
                    return names.ToArray();
                var files = Directory.GetFiles(DirectoryPath, "*.*", SearchOption.TopDirectoryOnly);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < files.Length; i++)
                {
                    var name = Path.GetFileName(files[i]);
                    if (IsSafeSupportedFileName(name) && !names.Exists(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
                        names.Add(name);
                }
            }
            catch { }
            return names.ToArray();
        }

        internal static void Shutdown()
        {
            ReleaseTexture();
            foreach (var pair in PresetTextures)
            {
                if (pair.Value != null)
                    try { UnityEngine.Object.Destroy(pair.Value); } catch { }
            }
            PresetTextures.Clear();
            _loadedFile = string.Empty;
            _lastCheckedFile = string.Empty;
            _loadedLength = -1L;
            _loadedWriteTicks = -1L;
            _nextFileMetadataCheckAt = 0f;
            DirectoryPath = string.Empty;
        }

        private static Texture2D GetPresetTexture(OwnKillLogoPreset preset)
        {
            if (PresetTextures.TryGetValue(preset, out var cached) && cached != null)
                return cached;
            const int size = 64;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var nx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                var ny = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                bool filled;
                switch (preset)
                {
                    case OwnKillLogoPreset.Shield:
                        filled = ny < 0.78f && ny > -0.82f && Math.Abs(nx) < (ny > 0.20f ? 0.64f : 0.64f + ny * 0.58f) &&
                                 !(Math.Abs(nx) < 0.38f && ny > -0.48f && ny < 0.54f);
                        break;
                    case OwnKillLogoPreset.Target:
                        var radius = (float)Math.Sqrt(nx * nx + ny * ny);
                        filled = (radius > 0.56f && radius < 0.76f) || Math.Abs(nx) < 0.075f || Math.Abs(ny) < 0.075f;
                        break;
                    case OwnKillLogoPreset.Cross:
                        filled = (Math.Abs(nx) < 0.16f && Math.Abs(ny) < 0.72f) || (Math.Abs(ny) < 0.16f && Math.Abs(nx) < 0.72f);
                        break;
                    default:
                        var diamond = Math.Abs(nx) + Math.Abs(ny);
                        filled = diamond < 0.82f && diamond > 0.48f;
                        break;
                }
                pixels[y * size + x] = filled ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ImpactCue Own Kill Logo Preset - " + preset,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            PresetTextures[preset] = texture;
            return texture;
        }

        private static bool IsSafeSupportedFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || !string.Equals(fileName, Path.GetFileName(fileName), StringComparison.Ordinal))
                return false;
            var extension = Path.GetExtension(fileName);
            return extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
                   extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                   extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase);
        }

        private static void ReleaseTexture()
        {
            if (_texture != null)
            {
                try { UnityEngine.Object.Destroy(_texture); } catch { }
                _texture = null;
            }
        }
    }
}
