using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class ExternalCrosshairManager
    {
        private sealed class ImageAsset
        {
            internal string FileName;
            internal string FullPath;
            internal long Length;
            internal long LastWriteTicks;
            internal Texture2D Texture;
            internal long LastAccessSerial;
        }

        private const int MaxImages = 128;
        private const long MaxImageBytes = 8L * 1024L * 1024L;
        private const int MaxDimension = 2048;
        private const int MinDimension = 2;
        private const long TextureMemoryBudgetBytes = 64L * 1024L * 1024L;
        private static readonly string[] SupportedExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".tga" };
        private static readonly Dictionary<string, ImageAsset> Assets =
            new Dictionary<string, ImageAsset>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<string> OrderedNames = new List<string>();
        private static readonly HashSet<string> FailedLoads = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static long LoadedTextureBytes;
        private static long AccessSerial;
        private static string LastLookupName;
        private static ImageAsset LastLookupAsset;
        private static int LastTextureLoadFrame = -1;

        internal static string DirectoryPath { get; private set; } = string.Empty;
        internal static int Count => OrderedNames.Count;
        internal static string SupportedFormatsLabel => "PNG / JPG / JPEG / BMP / TGA";

        internal static void Initialize()
        {
            EnsureDirectory();
            Refresh();
        }

        internal static void EnsureDirectory()
        {
            try
            {
                DirectoryPath = ResolveDirectory();
                Directory.CreateDirectory(DirectoryPath);
            }
            catch (Exception ex)
            {
                Plugin.Debug("Could not create Crosshairs directory: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        internal static void Refresh()
        {
            try
            {
                EnsureDirectory();
                FailedLoads.Clear();
                LastLookupName = null;
                LastLookupAsset = null;
                if (string.IsNullOrWhiteSpace(DirectoryPath) || !Directory.Exists(DirectoryPath))
                    return;

                var files = Directory.GetFiles(DirectoryPath, "*.*", SearchOption.TopDirectoryOnly);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var nextNames = new List<string>(Math.Min(files.Length, MaxImages));

                for (var i = 0; i < files.Length && nextNames.Count < MaxImages; i++)
                {
                    var path = files[i];
                    var extension = Path.GetExtension(path);
                    if (!IsSupportedExtension(extension))
                        continue;

                    var fileName = Path.GetFileName(path);
                    if (string.IsNullOrWhiteSpace(fileName) || !IsSafeFileName(fileName))
                        continue;

                    FileInfo info;
                    try { info = new FileInfo(path); }
                    catch { continue; }
                    if (!info.Exists || info.Length < 16L || info.Length > MaxImageBytes)
                        continue;

                    seen.Add(fileName);
                    nextNames.Add(fileName);

                    if (Assets.TryGetValue(fileName, out var existing) && existing != null)
                    {
                        var ticks = info.LastWriteTimeUtc.Ticks;
                        if (existing.Length == info.Length && existing.LastWriteTicks == ticks &&
                            string.Equals(existing.FullPath, info.FullName, StringComparison.OrdinalIgnoreCase))
                            continue;

                        UnloadAssetTexture(existing);
                        Assets.Remove(fileName);
                    }

                    Assets[fileName] = new ImageAsset
                    {
                        FileName = fileName,
                        FullPath = info.FullName,
                        Length = info.Length,
                        LastWriteTicks = info.LastWriteTimeUtc.Ticks,
                        Texture = null
                    };
                }

                var stale = new List<string>();
                foreach (var pair in Assets)
                {
                    if (!seen.Contains(pair.Key))
                        stale.Add(pair.Key);
                }
                for (var i = 0; i < stale.Count; i++)
                {
                    var key = stale[i];
                    if (Assets.TryGetValue(key, out var asset) && asset != null)
                        UnloadAssetTexture(asset);
                    Assets.Remove(key);
                }

                OrderedNames.Clear();
                OrderedNames.AddRange(nextNames);
            }
            catch (Exception ex)
            {
                Plugin.Debug("Crosshair image discovery failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        internal static string GetNameAt(int index)
        {
            return index >= 0 && index < OrderedNames.Count ? OrderedNames[index] : string.Empty;
        }

        internal static bool Contains(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return false;
            var safeName = Path.GetFileName(fileName);
            if (!string.Equals(safeName, fileName, StringComparison.Ordinal) || !IsSafeFileName(safeName))
                return false;
            return Assets.ContainsKey(safeName);
        }

        internal static string GetDisplayName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return "Image";

            try
            {
                var name = Path.GetFileNameWithoutExtension(fileName);
                return string.IsNullOrWhiteSpace(name) ? Path.GetFileName(fileName) : name;
            }
            catch
            {
                return fileName;
            }
        }

        internal static bool TryGetTexture(string fileName, out Texture2D texture)
        {
            texture = null;
            if (string.IsNullOrWhiteSpace(fileName))
                return false;

            ImageAsset asset;
            string safeName;
            if (LastLookupAsset != null && string.Equals(fileName, LastLookupName, StringComparison.OrdinalIgnoreCase))
            {
                safeName = LastLookupName;
                asset = LastLookupAsset;
            }
            else
            {
                safeName = Path.GetFileName(fileName);
                if (!string.Equals(safeName, fileName, StringComparison.Ordinal) || !IsSafeFileName(safeName))
                    return false;
                if (!Assets.TryGetValue(safeName, out asset) || asset == null)
                    return false;
                LastLookupName = safeName;
                LastLookupAsset = asset;
            }

            if (asset.Texture != null)
            {
                asset.LastAccessSerial = ++AccessSerial;
                texture = asset.Texture;
                return true;
            }

            if (FailedLoads.Contains(safeName))
                return false;

            var frame = Time.frameCount;
            if (LastTextureLoadFrame == frame)
                return false;
            LastTextureLoadFrame = frame;

            texture = LoadTexture(asset);
            if (texture == null)
            {
                FailedLoads.Add(safeName);
                return false;
            }

            var textureBytes = EstimateTextureBytes(texture);
            TrimTextureCache(textureBytes, safeName);
            asset.Texture = texture;
            asset.LastAccessSerial = ++AccessSerial;
            LoadedTextureBytes += textureBytes;
            return true;
        }

        internal static void PreloadConfiguredTexture()
        {
            if (Plugin.CrosshairPresetEntry == null || Plugin.CrosshairPresetEntry.Value != CrosshairPreset.UserImage ||
                Plugin.CrosshairImageFile == null)
                return;

            var fileName = Plugin.CrosshairImageFile.Value;
            if (!string.IsNullOrWhiteSpace(fileName))
                TryGetTexture(fileName, out _);
        }

        internal static void Release()
        {
            foreach (var pair in Assets)
            {
                if (pair.Value != null)
                    UnloadAssetTexture(pair.Value);
            }
            Assets.Clear();
            OrderedNames.Clear();
            FailedLoads.Clear();
            LoadedTextureBytes = 0L;
            AccessSerial = 0L;
            LastLookupName = null;
            LastLookupAsset = null;
            LastTextureLoadFrame = -1;
            DirectoryPath = string.Empty;
        }

        private static Texture2D LoadTexture(ImageAsset asset)
        {
            if (asset == null || string.IsNullOrWhiteSpace(asset.FullPath))
                return null;

            Texture2D texture = null;
            try
            {
                if (!TryResolvePath(asset.FileName, out var fullPath) ||
                    !string.Equals(fullPath, asset.FullPath, StringComparison.OrdinalIgnoreCase))
                    return null;

                var info = new FileInfo(fullPath);
                if (!info.Exists || info.Length < 16L || info.Length > MaxImageBytes)
                    return null;

                var bytes = File.ReadAllBytes(fullPath);
                if (bytes == null || bytes.Length < 16 || bytes.LongLength > MaxImageBytes)
                    return null;

                var extension = Path.GetExtension(fullPath);
                if (!TryReadImageDimensions(bytes, extension, out var width, out var height))
                    return null;
                if (width < MinDimension || height < MinDimension || width > MaxDimension || height > MaxDimension)
                {
                    Plugin.Log?.LogWarning("Crosshair image skipped because dimensions are outside 2-2048 px: " + asset.FileName);
                    return null;
                }

                if (extension.Equals(".bmp", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryDecodeBmp(bytes, width, height, out var pixels))
                        return null;
                    texture = CreateDecodedTexture(width, height, pixels, asset.FileName);
                }
                else if (extension.Equals(".tga", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryDecodeTga(bytes, width, height, out var pixels))
                        return null;
                    texture = CreateDecodedTexture(width, height, pixels, asset.FileName);
                }
                else
                {
                    texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    texture.name = "ImpactCue Crosshair Image - " + asset.FileName;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Bilinear;
                    texture.hideFlags = HideFlags.DontSave;

                    if (!ImageConversion.LoadImage(texture, bytes, true))
                        return null;
                }

                if (texture == null || texture.width < MinDimension || texture.height < MinDimension ||
                    texture.width > MaxDimension || texture.height > MaxDimension)
                    return null;

                var result = texture;
                texture = null;
                return result;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("Crosshair image load failed for '" + asset.FileName + "': " + ex.GetType().Name + ": " + ex.Message);
                return null;
            }
            finally
            {
                DestroyTexture(texture);
            }
        }

        private static Texture2D CreateDecodedTexture(int width, int height, Color32[] pixels, string fileName)
        {
            if (pixels == null || pixels.Length != width * height)
                return null;

            Texture2D texture = null;
            try
            {
                texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.name = "ImpactCue Crosshair Image - " + fileName;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                texture.hideFlags = HideFlags.DontSave;
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                var result = texture;
                texture = null;
                return result;
            }
            finally
            {
                DestroyTexture(texture);
            }
        }

        internal static bool TryReadImageDimensions(byte[] data, string extension, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (data == null || string.IsNullOrWhiteSpace(extension))
                return false;

            if (extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
            {
                if (data.Length < 24 || data[0] != 0x89 || data[1] != 0x50 || data[2] != 0x4E || data[3] != 0x47 ||
                    data[4] != 0x0D || data[5] != 0x0A || data[6] != 0x1A || data[7] != 0x0A)
                    return false;

                width = ReadInt32BigEndian(data, 16);
                height = ReadInt32BigEndian(data, 20);
                return width > 0 && height > 0;
            }

            if (extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
                return TryReadJpegDimensions(data, out width, out height);

            if (extension.Equals(".bmp", StringComparison.OrdinalIgnoreCase))
            {
                if (data.Length < 54 || data[0] != (byte)'B' || data[1] != (byte)'M')
                    return false;
                var w = ReadInt32LittleEndian(data, 18);
                var h = ReadInt32LittleEndian(data, 22);
                if (w <= 0 || h == 0 || h == int.MinValue)
                    return false;
                width = w;
                height = Math.Abs(h);
                return true;
            }

            if (extension.Equals(".tga", StringComparison.OrdinalIgnoreCase))
            {
                if (data.Length < 18 || data[1] != 0)
                    return false;
                var type = data[2];
                if (type != 2 && type != 3 && type != 10 && type != 11)
                    return false;
                width = ReadUInt16LittleEndian(data, 12);
                height = ReadUInt16LittleEndian(data, 14);
                return width > 0 && height > 0;
            }

            return false;
        }

        private static bool TryDecodeBmp(byte[] data, int width, int height, out Color32[] pixels)
        {
            pixels = null;
            if (data == null || data.Length < 54 || width <= 0 || height <= 0)
                return false;

            var pixelOffset = ReadUInt32LittleEndian(data, 10);
            var dibSize = ReadUInt32LittleEndian(data, 14);
            var signedHeight = ReadInt32LittleEndian(data, 22);
            var planes = ReadUInt16LittleEndian(data, 26);
            var bitsPerPixel = ReadUInt16LittleEndian(data, 28);
            var compression = ReadUInt32LittleEndian(data, 30);
            if (dibSize < 40 || planes != 1 || (bitsPerPixel != 24 && bitsPerPixel != 32) || compression != 0)
                return false;

            var bytesPerPixel = bitsPerPixel / 8;
            var rowStrideLong = ((long)width * bitsPerPixel + 31L) / 32L * 4L;
            var required = (long)pixelOffset + rowStrideLong * height;
            if (pixelOffset >= data.Length || rowStrideLong <= 0 || required > data.LongLength)
                return false;

            pixels = new Color32[width * height];
            var topDown = signedHeight < 0;
            var anyAlpha = false;
            for (var sourceY = 0; sourceY < height; sourceY++)
            {
                var destY = topDown ? height - 1 - sourceY : sourceY;
                var rowStart = (long)pixelOffset + rowStrideLong * sourceY;
                for (var x = 0; x < width; x++)
                {
                    var src = rowStart + x * bytesPerPixel;
                    if (src < 0 || src + bytesPerPixel > data.LongLength)
                        return false;
                    var i = (int)src;
                    var b = data[i];
                    var g = data[i + 1];
                    var r = data[i + 2];
                    var a = bytesPerPixel == 4 ? data[i + 3] : (byte)255;
                    if (a != 0) anyAlpha = true;
                    pixels[destY * width + x] = new Color32(r, g, b, a);
                }
            }

            if (bitsPerPixel == 32 && !anyAlpha)
            {
                for (var i = 0; i < pixels.Length; i++)
                    pixels[i].a = 255;
            }
            return true;
        }

        private static bool TryDecodeTga(byte[] data, int width, int height, out Color32[] pixels)
        {
            pixels = null;
            if (data == null || data.Length < 18 || width <= 0 || height <= 0 || data[1] != 0)
                return false;

            var imageType = data[2];
            var trueColor = imageType == 2 || imageType == 10;
            var gray = imageType == 3 || imageType == 11;
            var rle = imageType == 10 || imageType == 11;
            if (!trueColor && !gray)
                return false;

            var depth = data[16];
            if ((trueColor && depth != 24 && depth != 32) || (gray && depth != 8))
                return false;

            var offset = 18 + data[0];
            if (offset < 18 || offset >= data.Length)
                return false;

            var sourcePixels = new Color32[width * height];
            var sourceIndex = 0;
            if (!rle)
            {
                for (; sourceIndex < sourcePixels.Length; sourceIndex++)
                {
                    if (!TryReadTgaPixel(data, ref offset, trueColor, depth, out sourcePixels[sourceIndex]))
                        return false;
                }
            }
            else
            {
                while (sourceIndex < sourcePixels.Length)
                {
                    if (offset >= data.Length)
                        return false;
                    var header = data[offset++];
                    var count = (header & 0x7F) + 1;
                    if (count <= 0 || sourceIndex + count > sourcePixels.Length)
                        return false;

                    if ((header & 0x80) != 0)
                    {
                        if (!TryReadTgaPixel(data, ref offset, trueColor, depth, out var pixel))
                            return false;
                        for (var i = 0; i < count; i++)
                            sourcePixels[sourceIndex++] = pixel;
                    }
                    else
                    {
                        for (var i = 0; i < count; i++)
                        {
                            if (!TryReadTgaPixel(data, ref offset, trueColor, depth, out sourcePixels[sourceIndex]))
                                return false;
                            sourceIndex++;
                        }
                    }
                }
            }

            if (trueColor && depth == 32 && (data[17] & 0x0F) == 0)
            {
                for (var i = 0; i < sourcePixels.Length; i++)
                    sourcePixels[i].a = 255;
            }

            pixels = new Color32[sourcePixels.Length];
            var originTop = (data[17] & 0x20) != 0;
            var originRight = (data[17] & 0x10) != 0;
            for (var sourceY = 0; sourceY < height; sourceY++)
            {
                var destY = originTop ? height - 1 - sourceY : sourceY;
                for (var sourceX = 0; sourceX < width; sourceX++)
                {
                    var destX = originRight ? width - 1 - sourceX : sourceX;
                    pixels[destY * width + destX] = sourcePixels[sourceY * width + sourceX];
                }
            }
            return true;
        }

        private static bool TryReadTgaPixel(byte[] data, ref int offset, bool trueColor, int depth, out Color32 pixel)
        {
            pixel = default;
            if (trueColor)
            {
                var bytes = depth / 8;
                if (offset < 0 || offset + bytes > data.Length)
                    return false;
                var b = data[offset++];
                var g = data[offset++];
                var r = data[offset++];
                var a = bytes == 4 ? data[offset++] : (byte)255;
                pixel = new Color32(r, g, b, a);
                return true;
            }

            if (offset < 0 || offset >= data.Length)
                return false;
            var value = data[offset++];
            pixel = new Color32(value, value, value, 255);
            return true;
        }

        private static bool TryReadJpegDimensions(byte[] data, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (data == null || data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8)
                return false;

            var index = 2;
            while (index + 3 < data.Length)
            {
                if (data[index] != 0xFF)
                {
                    index++;
                    continue;
                }

                while (index < data.Length && data[index] == 0xFF)
                    index++;
                if (index >= data.Length)
                    break;

                var marker = data[index++];
                if (marker == 0xD8 || marker == 0xD9 || marker == 0x01)
                    continue;
                if (index + 1 >= data.Length)
                    break;

                var segmentLength = (data[index] << 8) | data[index + 1];
                if (segmentLength < 2 || index + segmentLength > data.Length)
                    break;

                if (IsJpegStartOfFrame(marker) && segmentLength >= 7)
                {
                    height = (data[index + 3] << 8) | data[index + 4];
                    width = (data[index + 5] << 8) | data[index + 6];
                    return width > 0 && height > 0;
                }

                index += segmentLength;
            }

            return false;
        }

        private static bool IsJpegStartOfFrame(byte marker)
        {
            return marker == 0xC0 || marker == 0xC1 || marker == 0xC2 || marker == 0xC3 ||
                   marker == 0xC5 || marker == 0xC6 || marker == 0xC7 ||
                   marker == 0xC9 || marker == 0xCA || marker == 0xCB ||
                   marker == 0xCD || marker == 0xCE || marker == 0xCF;
        }

        private static int ReadInt32BigEndian(byte[] data, int offset)
        {
            if (data == null || offset < 0 || offset + 3 >= data.Length)
                return 0;

            var value = ((long)data[offset] << 24) |
                        ((long)data[offset + 1] << 16) |
                        ((long)data[offset + 2] << 8) |
                        data[offset + 3];
            return value > int.MaxValue ? 0 : (int)value;
        }

        private static int ReadInt32LittleEndian(byte[] data, int offset)
        {
            if (data == null || offset < 0 || offset + 3 >= data.Length)
                return 0;
            return data[offset] |
                   (data[offset + 1] << 8) |
                   (data[offset + 2] << 16) |
                   (data[offset + 3] << 24);
        }

        private static ushort ReadUInt16LittleEndian(byte[] data, int offset)
        {
            if (data == null || offset < 0 || offset + 1 >= data.Length)
                return 0;
            return (ushort)(data[offset] | (data[offset + 1] << 8));
        }

        private static uint ReadUInt32LittleEndian(byte[] data, int offset)
        {
            if (data == null || offset < 0 || offset + 3 >= data.Length)
                return 0;
            return (uint)(data[offset] |
                          (data[offset + 1] << 8) |
                          (data[offset + 2] << 16) |
                          (data[offset + 3] << 24));
        }

        private static bool TryResolvePath(string fileName, out string fullPath)
        {
            fullPath = string.Empty;
            if (string.IsNullOrWhiteSpace(fileName) || !IsSafeFileName(fileName))
                return false;

            try
            {
                var directory = ResolveDirectory();
                var root = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                var candidate = Path.GetFullPath(Path.Combine(directory, fileName));
                if (!candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    return false;
                fullPath = candidate;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsSafeFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 180)
                return false;
            if (!string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
                return false;
            return fileName.IndexOf(Path.DirectorySeparatorChar) < 0 && fileName.IndexOf(Path.AltDirectorySeparatorChar) < 0;
        }

        private static bool IsSupportedExtension(string extension)
        {
            if (string.IsNullOrWhiteSpace(extension))
                return false;
            for (var i = 0; i < SupportedExtensions.Length; i++)
            {
                if (extension.Equals(SupportedExtensions[i], StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static long EstimateTextureBytes(Texture2D texture)
        {
            if (texture == null)
                return 0L;

            try
            {
                return Math.Max(0L, (long)texture.width * texture.height * 4L);
            }
            catch
            {
                return 0L;
            }
        }

        private static void TrimTextureCache(long incomingBytes, string protectedFileName)
        {
            if (incomingBytes <= 0L)
                return;

            while (LoadedTextureBytes > 0L &&
                   LoadedTextureBytes + incomingBytes > TextureMemoryBudgetBytes)
            {
                ImageAsset oldest = null;
                foreach (var pair in Assets)
                {
                    var candidate = pair.Value;
                    if (candidate == null || candidate.Texture == null ||
                        string.Equals(pair.Key, protectedFileName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (oldest == null || candidate.LastAccessSerial < oldest.LastAccessSerial)
                        oldest = candidate;
                }

                if (oldest == null)
                    break;

                UnloadAssetTexture(oldest);
            }
        }

        private static void UnloadAssetTexture(ImageAsset asset)
        {
            if (asset == null || asset.Texture == null)
                return;

            var texture = asset.Texture;
            asset.Texture = null;
            asset.LastAccessSerial = 0L;
            LoadedTextureBytes = Math.Max(0L, LoadedTextureBytes - EstimateTextureBytes(texture));
            DestroyTexture(texture);
        }

        private static string ResolveDirectory()
        {
            var assemblyPath = Assembly.GetExecutingAssembly().Location;
            var pluginDirectory = Path.GetDirectoryName(assemblyPath) ?? string.Empty;
            DirectoryPath = Path.Combine(pluginDirectory, "Crosshairs");
            return DirectoryPath;
        }

        private static void DestroyTexture(Texture2D texture)
        {
            if (texture == null)
                return;
            try { UnityEngine.Object.Destroy(texture); }
            catch { }
        }
    }
}
