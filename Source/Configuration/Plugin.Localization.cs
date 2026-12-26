using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        private void InitializeLocalization()
        {
            if (InterfaceLanguage != null)
            {
                var legacy = InterfaceLanguage.Value ?? "Auto";
                if (string.Equals(legacy, "English", StringComparison.OrdinalIgnoreCase))
                    InterfaceLanguage.Value = "en";
                else if (string.Equals(legacy, "Japanese", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(legacy, "日本語", StringComparison.Ordinal))
                    InterfaceLanguage.Value = "ja";
            }

            LocalizationManager.Reload(InterfaceLanguage != null ? InterfaceLanguage.Value : "Auto");
            ApplyLocalizationToConfig();

            if (InterfaceLanguage != null)
                InterfaceLanguage.SettingChanged += OnInterfaceLanguageChanged;

            Logger.LogInfo("ImpactCue locale: " + LocalizationManager.ActiveLanguageCode +
                           " (" + LocalizationManager.LocaleDirectory + ")");
        }

        private void OnInterfaceLanguageChanged(object sender, EventArgs args)
        {
            LocalizationManager.Reload(InterfaceLanguage != null ? InterfaceLanguage.Value : "Auto");
            ApplyLocalizationToConfig();
            StandaloneSettingsWindow.MarkLayoutDirty();
            Logger.LogInfo("ImpactCue locale changed to: " + LocalizationManager.ActiveLanguageCode +
                           ". Built-in F10 settings were refreshed.");
        }

        private void ApplyLocalizationToConfig()
        {
            foreach (var pair in Config)
            {
                var definition = pair.Key;
                var entry = pair.Value;
                if (entry == null || entry.Description == null || entry.Description.Tags == null)
                    continue;

                ConfigurationManagerAttributes attributes = null;
                var tags = entry.Description.Tags;
                for (var i = 0; i < tags.Length; i++)
                {
                    attributes = tags[i] as ConfigurationManagerAttributes;
                    if (attributes != null)
                        break;
                }

                if (attributes == null)
                    continue;

                attributes.Browsable = false;

                var displayCategoryKey = ResolveDisplayCategoryKey(definition.Section, definition.Key);
                attributes.Category = LocalizationManager.GetCategoryName(displayCategoryKey);
                if (IsDisplayAdvanced(definition.Section, definition.Key))
                    attributes.IsAdvanced = true;
                attributes.DispName = LocalizationManager.GetSettingName(definition.Section, definition.Key);
                attributes.Description = LocalizationManager.GetSettingDescription(
                    definition.Section,
                    definition.Key,
                    entry.Description.Description);
            }

            StandaloneSettingsWindow.MarkLayoutDirty();
        }
        private static string ResolveDisplayCategoryKey(string section, string key)
        {
            return SettingsMetadataCatalog.Resolve(section, key).CategoryKey;
        }

        private static bool IsDisplayAdvanced(string section, string key)
        {
            return SettingsMetadataCatalog.Resolve(section, key).DefaultAdvanced;
        }

    }
}
