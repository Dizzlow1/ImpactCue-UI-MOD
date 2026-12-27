using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class CustomFactionIconManager
    {
        private const long MaxFileBytes = 8L * 1024L * 1024L;
        private const float FileCheckInterval = 1f;

        private sealed class CacheState
        {
            internal string FileName = string.Empty;
            internal Texture2D Texture;
            internal long Length = -1L;
            internal long WriteTicks = -1L;
            internal float NextCheckAt;
            internal bool Attempted;
            internal bool Mask;
        }

        private const int Shield = (int)CustomFactionIconKind.Boss + 1;
        private static readonly string[] RankFiles = { "level-1.png", "level-10.png", "level-20.png", "level-30.png", "level-40.png", "level-50.png", "level-60.png", "level-70.png", "level-80.png", "level-90.png", "level-100.png" };
        private static readonly CacheState[] Cache = new CacheState[Shield + 2 + RankFiles.Length];

        internal static Texture2D ArmorIcon(bool broken)
        {
            if (broken)
            {
                var texture = GetSlotTexture((CustomFactionIconKind)(Cache.Length - 1), "armor-break.png");
                if (texture != null) return texture;
            }
            return GetSlotTexture((CustomFactionIconKind)Shield, "armor.png");
        }

        internal static Texture2D LevelIcon(int level)
        {
            if (level <= 0 || !Plugin.LevelIcons.Value) return null;
            var index = Math.Min(level / 10, RankFiles.Length - 1);
            return GetSlotTexture((CustomFactionIconKind)(Shield + 1 + index), RankFiles[index]);
        }
        private static string[] DiscoveredFileOptions = Array.Empty<string>();
        internal static string DirectoryPath { get; private set; } = string.Empty;

        internal static void Initialize()
        {
            try
            {
                var root = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
                DirectoryPath = Path.Combine(root, "FactionIcons");
                Directory.CreateDirectory(DirectoryPath);
            }
            catch (Exception ex)
            {
                Plugin.Debug("Could not create FactionIcons directory: " + ex.GetType().Name + ": " + ex.Message);
            }
            RefreshFileOptions();
        }

        internal static string[] DiscoverFileOptions()
        {
            var options = new List<string> { string.Empty };
            for (var i = 0; i < DiscoveredFileOptions.Length; i++)
                AddFileOption(options, DiscoveredFileOptions[i]);
            return options.ToArray();
        }

        internal static bool IsLegacyBuiltInSelection(CustomFactionIconKind kind, string selection)
        {
            var legacyName = string.Empty;
            switch (kind)
            {
                case CustomFactionIconKind.PMC: legacyName = "pmc.png"; break;
                case CustomFactionIconKind.USEC: legacyName = "usec.png"; break;
                case CustomFactionIconKind.BEAR: legacyName = "bear.png"; break;
                case CustomFactionIconKind.Scav: legacyName = "scav.png"; break;
                case CustomFactionIconKind.Guard: legacyName = "guard.png"; break;
                case CustomFactionIconKind.Boss: legacyName = "boss.png"; break;
                default: return false;
            }
            if (!string.Equals((selection ?? string.Empty).Trim(), legacyName, StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(DirectoryPath))
                return false;
            try
            {
                return !File.Exists(Path.Combine(DirectoryPath, legacyName));
            }
            catch
            {
                return false;
            }
        }

        private static void RefreshFileOptions()
        {
            var options = new List<string>();
            try
            {
                if (!string.IsNullOrWhiteSpace(DirectoryPath) && Directory.Exists(DirectoryPath))
                {
                    var files = Directory.GetFiles(DirectoryPath, "*", SearchOption.TopDirectoryOnly);
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    for (var i = 0; i < files.Length; i++)
                        AddFileOption(options, Path.GetFileName(files[i]));
                }
            }
            catch (Exception ex)
            {
                Plugin.Debug("Could not scan FactionIcons directory: " + ex.GetType().Name + ": " + ex.Message);
            }
            DiscoveredFileOptions = options.ToArray();
        }

        private static void AddFileOption(List<string> options, string candidate)
        {
            var fileName = (candidate ?? string.Empty).Trim();
            if (!CustomFactionIconPolicy.IsSafePngFileName(fileName))
                return;
            for (var i = 0; i < options.Count; i++)
                if (string.Equals(options[i], fileName, StringComparison.OrdinalIgnoreCase))
                    return;
            options.Add(fileName);
        }

        internal static Texture2D GetConfiguredTexture(CustomFactionIconKind kind)
        {
            if (Plugin.CustomFactionIconsEnabled == null || !Plugin.CustomFactionIconsEnabled.Value)
                return null;
            return GetPreviewTexture(kind);
        }

        internal static Texture2D GetPreviewTexture(CustomFactionIconKind kind)
        {
            var texture = GetSlotTexture(kind, GetFileName(kind));
            if (texture == null && (kind == CustomFactionIconKind.USEC || kind == CustomFactionIconKind.BEAR))
                texture = GetSlotTexture(CustomFactionIconKind.PMC, GetFileName(CustomFactionIconKind.PMC));
            return texture;
        }

        private static string GetFileName(CustomFactionIconKind kind)
        {
            switch (kind)
            {
                case CustomFactionIconKind.PMC: return Plugin.CustomPmcIconFile?.Value;
                case CustomFactionIconKind.USEC: return Plugin.CustomUsecIconFile?.Value;
                case CustomFactionIconKind.BEAR: return Plugin.CustomBearIconFile?.Value;
                case CustomFactionIconKind.Scav: return Plugin.CustomScavIconFile?.Value;
                case CustomFactionIconKind.Guard: return Plugin.CustomGuardIconFile?.Value;
                case CustomFactionIconKind.Boss: return Plugin.CustomBossIconFile?.Value;
                default: return string.Empty;
            }
        }

        private static Texture2D GetSlotTexture(CustomFactionIconKind kind, string selection)
        {
            var index = (int)kind;
            if (index <= 0 || index >= Cache.Length)
                return null;
            var state = Cache[index];
            if (state == null)
                Cache[index] = state = new CacheState();

            var fileName = (selection ?? string.Empty).Trim();
            var mask = index < Shield && !Plugin.CustomFactionIconsPreserveColors.Value;
            if (mask != state.Mask || !string.Equals(state.FileName, fileName, StringComparison.Ordinal))
            {
                ReleaseTexture(state);
                state.FileName = fileName;
                state.Mask = mask;
                state.Length = -1L;
                state.WriteTicks = -1L;
                state.NextCheckAt = 0f;
                state.Attempted = false;
            }
            if (!CustomFactionIconPolicy.IsSafePngFileName(fileName) || string.IsNullOrWhiteSpace(DirectoryPath))
                return null;

            var now = Time.unscaledTime;
            if (now < state.NextCheckAt)
                return state.Texture;
            state.NextCheckAt = now + FileCheckInterval;

            Texture2D pending = null;
            try
            {
                var info = new FileInfo(Path.Combine(DirectoryPath, fileName));
                if (!info.Exists || info.Length < 33L || info.Length > MaxFileBytes)
                {
                    ReleaseTexture(state);
                    state.Length = -1L;
                    state.WriteTicks = -1L;
                    state.Attempted = false;
                    return null;
                }
                var length = info.Length;
                var ticks = info.LastWriteTimeUtc.Ticks;
                if (state.Attempted && state.Length == length && state.WriteTicks == ticks)
                    return state.Texture;

                ReleaseTexture(state);
                state.Length = length;
                state.WriteTicks = ticks;
                state.Attempted = true;
                var bytes = ReadBoundedPng(info.FullName);
                if (!CustomFactionIconPolicy.TryReadPngDimensions(bytes, out var width, out var height))
                    return null;

                pending = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    name = "ImpactCue Custom Faction Icon - " + fileName,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                if (!ImageConversion.LoadImage(pending, bytes, !mask) || pending.width != width || pending.height != height)
                    return null;

                if (mask)
                {
                    var pixels = pending.GetPixels32();
                    var span = pixels.AsSpan();
                    for (var i = 0; i < span.Length; i++)
                        span[i] = new Color32(255, 255, 255, span[i].a);
                    pending.SetPixels32(pixels);
                    pending.Apply(false, true);
                }
                state.Texture = pending;
                pending = null;
                return state.Texture;
            }
            catch (Exception ex)
            {
                state.Attempted = false;
                ReleaseTexture(state);
                Plugin.Debug("Custom faction icon load failed: " + fileName + ": " + ex.GetType().Name + ": " + ex.Message);
                return null;
            }
            finally
            {
                if (pending != null)
                    try { UnityEngine.Object.Destroy(pending); } catch { }
            }
        }

        private static byte[] ReadBoundedPng(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (stream.Length < 33L || stream.Length > MaxFileBytes)
                    return null;
                var bytes = new byte[(int)stream.Length];
                var offset = 0;
                while (offset < bytes.Length)
                {
                    var count = stream.Read(bytes, offset, bytes.Length - offset);
                    if (count <= 0)
                        return null;
                    offset += count;
                }
                return bytes;
            }
        }

        internal static bool IsMask(Texture texture)
        {
            if (!Plugin.MatchNameColor.Value || Plugin.CustomFactionIconsPreserveColors.Value || texture == null)
                return false;
            for (var i = 1; i < Shield; i++)
                if (Cache[i]?.Mask == true && ReferenceEquals(Cache[i].Texture, texture)) return true;
            return false;
        }

        internal static Color ResolveTint(Texture2D texture, Color color)
        {
            if (texture == null)
                return color;
            for (var i = 1; i < Cache.Length; i++)
                if (Cache[i] != null && !Cache[i].Mask && ReferenceEquals(Cache[i].Texture, texture))
                    return new Color(1f, 1f, 1f, color.a);
            return color;
        }

        internal static void PreloadConfiguredTextures()
        {
            if (Plugin.CustomFactionIconsEnabled == null || !Plugin.CustomFactionIconsEnabled.Value)
                return;
            for (var i = 1; i < Shield; i++)
                GetPreviewTexture((CustomFactionIconKind)i);
        }

        internal static void Reload()
        {
            NativeLevelIcon.Clear();
            RefreshFileOptions();
            for (var i = 1; i < Cache.Length; i++)
                Cache[i] = ResetSlot(Cache[i]);
            PreloadConfiguredTextures();
        }

        private static CacheState ResetSlot(CacheState state)
        {
            if (state != null)
                ReleaseTexture(state);
            return null;
        }

        private static void ReleaseTexture(CacheState state)
        {
            if (state.Texture != null)
                try { UnityEngine.Object.Destroy(state.Texture); } catch { }
            state.Texture = null;
        }

        internal static void OpenDirectory()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(DirectoryPath))
                    Initialize();
                Directory.CreateDirectory(DirectoryPath);
                Application.OpenURL(new Uri(DirectoryPath + Path.DirectorySeparatorChar).AbsoluteUri);
            }
            catch (Exception ex) { Plugin.Debug("Could not open FactionIcons directory: " + ex.Message); }
        }

        internal static void Shutdown()
        {
            for (var i = 1; i < Cache.Length; i++)
                Cache[i] = ResetSlot(Cache[i]);
            DiscoveredFileOptions = Array.Empty<string>();
            DirectoryPath = string.Empty;
        }
    }
}
