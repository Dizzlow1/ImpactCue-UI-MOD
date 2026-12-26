using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static readonly CustomFactionIconKind[] CustomFactionPreviewKinds =
        {
            CustomFactionIconKind.PMC, CustomFactionIconKind.USEC, CustomFactionIconKind.BEAR,
            CustomFactionIconKind.Scav, CustomFactionIconKind.Guard, CustomFactionIconKind.Boss
        };

        private static void DrawCustomFactionIconsPanel()
        {
            GUILayout.Label(LocalizationManager.GetUiText("custom_faction_icons.help",
                "Put PNG files in BepInEx/plugins/ImpactCue-UI-MOD/FactionIcons. After adding or removing files, press Reload Images, choose PNGs from the lists below, then enable custom icons. Choose Default to use ImpactCue built-in icons. USEC/BEAR on Default can still use a selected common PMC PNG before their built-in icons. Missing or invalid files use the same fallback. PNG: 2–2048 pixels per side, up to 8 MiB."), _descriptionStyle);
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            try
            {
                if (DrawActionButton(LocalizationManager.GetUiText("custom_faction_icons.open_folder", "OPEN PNG FOLDER"),
                    ActionButtonKind.Standard, 34f, "custom-faction-icons-folder"))
                    CustomFactionIconManager.OpenDirectory();
                GUILayout.Space(8f);
                if (DrawActionButton(LocalizationManager.GetUiText("custom_faction_icons.reload", "RELOAD IMAGES"),
                    ActionButtonKind.Standard, 34f, "custom-faction-icons-reload"))
                {
                    CustomFactionIconManager.Reload();
                    RefreshCustomFactionIconFileOptionCache();
                }
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8f);
            GUILayout.Label(LocalizationManager.GetUiText("custom_faction_icons.preview",
                "Configured PNG previews (also available while disabled)."), _smallStyle);
            for (var row = 0; row < 2; row++)
            {
                var previewRow = GUILayoutUtility.GetRect(180f, 82f, GUILayout.ExpandWidth(true), GUILayout.Height(82f));
                var cellWidth = previewRow.width / 3f;
                for (var column = 0; column < 3; column++)
                {
                    var kind = CustomFactionPreviewKinds[row * 3 + column];
                    var x = previewRow.x + column * cellWidth;
                    GUI.Label(new Rect(x + 4f, previewRow.y, cellWidth - 8f, 20f), kind.ToString().ToUpperInvariant(), _smallStyle);
                    var texture = CustomFactionIconManager.GetPreviewTexture(kind);
                    var imageRect = new Rect(x + 4f, previewRow.y + 23f, cellWidth - 8f, 48f);
                    if (texture == null)
                    {
                        GUI.Label(imageRect, LocalizationManager.GetUiText("custom_faction_icons.built_in", "Built-in icon"), _smallStyle);
                        continue;
                    }
                    var previousColor = GUI.color;
                    try
                    {
                        GUI.color = Color.white;
                        GUI.DrawTexture(imageRect, texture, ScaleMode.ScaleToFit, true);
                    }
                    finally
                    {
                        GUI.color = previousColor;
                    }
                }
            }
            GUILayout.Space(10f);
        }

        private static bool IsCustomFactionIconFileEntry(ConfigEntryBase entry)
        {
            return ReferenceEquals(entry, Plugin.CustomPmcIconFile) ||
                   ReferenceEquals(entry, Plugin.CustomUsecIconFile) ||
                   ReferenceEquals(entry, Plugin.CustomBearIconFile) ||
                   ReferenceEquals(entry, Plugin.CustomScavIconFile) ||
                   ReferenceEquals(entry, Plugin.CustomGuardIconFile) ||
                   ReferenceEquals(entry, Plugin.CustomBossIconFile);
        }

        private static void RefreshCustomFactionIconFileOptionCache()
        {
            RemoveCustomFactionIconFileOptionCache(Plugin.CustomPmcIconFile);
            RemoveCustomFactionIconFileOptionCache(Plugin.CustomUsecIconFile);
            RemoveCustomFactionIconFileOptionCache(Plugin.CustomBearIconFile);
            RemoveCustomFactionIconFileOptionCache(Plugin.CustomScavIconFile);
            RemoveCustomFactionIconFileOptionCache(Plugin.CustomGuardIconFile);
            RemoveCustomFactionIconFileOptionCache(Plugin.CustomBossIconFile);
            if (IsCustomFactionIconFileEntry(_selectionPopupEntry))
                CloseSelectionPopup();
        }

        private static void RemoveCustomFactionIconFileOptionCache(ConfigEntryBase entry)
        {
            if (entry != null)
                AcceptableListCache.Remove(entry);
        }
    }
}
