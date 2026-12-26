using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class TargetIdentityIcons
    {
        private const int MaxEmbeddedImageBytes = 16 * 1024 * 1024;

        private static Texture2D _blackDivision;
        private static Texture2D _wedge;
        private static Texture2D _killa;
        private static Texture2D _tagilla;
        private static bool _blackDivisionTried;
        private static bool _wedgeTried;
        private static bool _killaTried;
        private static bool _tagillaTried;

        internal static Texture2D GetFactionReplacement(ImpactFaction faction, ImpactBoss boss = ImpactBoss.None)
        {
            if (faction != ImpactFaction.BlackDivision)
                return null;

            if (boss == ImpactBoss.Wedge)
                return LoadPngOnce(ref _wedge, ref _wedgeTried,
                    "ImpactCue.Identity.Wedge.png", "ImpactCue Identity Wedge");

            return LoadPngOnce(ref _blackDivision, ref _blackDivisionTried,
                "ImpactCue.Identity.BlackDivision.png", "ImpactCue Identity BlackDivision");
        }

        internal static Texture2D GetBossReplacement(ImpactBoss boss, ImpactFaction faction)
        {
            if (boss == ImpactBoss.Wedge)
                return LoadPngOnce(ref _wedge, ref _wedgeTried,
                    "ImpactCue.Identity.Wedge.png", "ImpactCue Identity Wedge");

            if (faction == ImpactFaction.BlackDivision || boss == ImpactBoss.BlackDivisionBoss)
                return LoadPngOnce(ref _blackDivision, ref _blackDivisionTried,
                    "ImpactCue.Identity.BlackDivision.png", "ImpactCue Identity BlackDivision");

            switch (boss)
            {
                case ImpactBoss.Killa:
                case ImpactBoss.VengefulKilla:
                    return LoadPngOnce(ref _killa, ref _killaTried,
                        "ImpactCue.Identity.Killa.png", "ImpactCue Identity Killa");

                case ImpactBoss.Tagilla:
                case ImpactBoss.ShadowTagilla:
                    return LoadPngOnce(ref _tagilla, ref _tagillaTried,
                        "ImpactCue.Identity.Tagilla.png", "ImpactCue Identity Tagilla");

                default:
                    return null;
            }
        }

        internal static void Shutdown()
        {
            DestroyTexture(ref _blackDivision);
            DestroyTexture(ref _wedge);
            DestroyTexture(ref _killa);
            DestroyTexture(ref _tagilla);

            _blackDivisionTried = false;
            _wedgeTried = false;
            _killaTried = false;
            _tagillaTried = false;
        }

        private static void DestroyTexture(ref Texture2D texture)
        {
            if (texture == null)
                return;

            try { UnityEngine.Object.Destroy(texture); } catch { }
            texture = null;
        }

        private static Texture2D LoadPngOnce(ref Texture2D cache, ref bool attempted, string resourceName, string textureName)
        {
            if (cache != null)
                return cache;
            if (attempted)
                return null;

            attempted = true;
            cache = LoadEmbeddedPng(resourceName, textureName);
            return cache;
        }

        private static Texture2D LoadEmbeddedPng(string resourceName, string textureName)
        {
            Texture2D texture = null;
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null || !stream.CanRead)
                        return null;
                    if (stream.Length <= 0 || stream.Length > MaxEmbeddedImageBytes || stream.Length > int.MaxValue)
                        return null;

                    var length = (int)stream.Length;
                    var bytes = new byte[length];
                    var offset = 0;
                    while (offset < length)
                    {
                        var read = stream.Read(bytes, offset, length - offset);
                        if (read <= 0)
                            return null;
                        offset += read;
                    }

                    texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
                    {
                        name = textureName,
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        anisoLevel = 0,
                        hideFlags = HideFlags.HideAndDontSave
                    };

                    if (!ImageConversion.LoadImage(texture, bytes, true))
                    {
                        UnityEngine.Object.Destroy(texture);
                        return null;
                    }

                    texture.filterMode = FilterMode.Bilinear;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.anisoLevel = 0;
                    return texture;
                }
            }
            catch
            {
                if (texture != null)
                    UnityEngine.Object.Destroy(texture);
                return null;
            }
        }
    }
}
