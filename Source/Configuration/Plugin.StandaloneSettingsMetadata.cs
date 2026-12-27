using System;
using BepInEx.Configuration;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        internal static StandaloneSettingMetadata GetStandaloneSettingMetadata(ConfigEntryBase entry)
        {
            var metadata = new StandaloneSettingMetadata
            {
                MajorCategoryId = SettingsMajorCategoryId.Advanced,
                MajorCategoryLabel = SettingsMetadataCatalog.GetMajorCategoryLabel(SettingsMajorCategoryId.Advanced),
                SubcategoryId = "other",
                SubcategoryLabel = "Other",
                Category = "Other",
                SubcategoryOrder = 900,
                Name = string.Empty,
                Description = string.Empty,
                Order = 0,
                Browsable = true,
                Advanced = false,
                Beta = false,
                CustomDrawer = null
            };

            if (entry == null)
                return metadata;

            var definition = entry.Definition;
            var section = definition.Section ?? string.Empty;
            var key = definition.Key ?? string.Empty;
            var attributes = GetConfigurationManagerAttributes(entry);
            var layout = SettingsMetadataCatalog.Resolve(section, key);

            if (attributes != null)
            {
                if (attributes.StandaloneMajorCategory.HasValue)
                    layout.MajorCategory = attributes.StandaloneMajorCategory.Value;
                if (!string.IsNullOrWhiteSpace(attributes.StandaloneSubcategoryId))
                    layout.SubcategoryId = attributes.StandaloneSubcategoryId.Trim();
                if (!string.IsNullOrWhiteSpace(attributes.StandaloneCategoryKey))
                    layout.CategoryKey = attributes.StandaloneCategoryKey.Trim();
                if (!string.IsNullOrWhiteSpace(attributes.StandaloneSubcategoryLabelKey))
                    layout.CompactLabelKey = attributes.StandaloneSubcategoryLabelKey.Trim();
                if (!string.IsNullOrWhiteSpace(attributes.StandaloneSubcategoryLabel))
                    layout.CompactFallback = attributes.StandaloneSubcategoryLabel.Trim();
                if (attributes.StandaloneSubcategoryOrder.HasValue)
                    layout.SubcategoryOrder = attributes.StandaloneSubcategoryOrder.Value;
            }

            layout.MajorCategory = MenuSections.Route(layout.MajorCategory, layout.SubcategoryId);
            metadata.MajorCategoryId = layout.MajorCategory;
            metadata.MajorCategoryLabel = SettingsMetadataCatalog.GetMajorCategoryLabel(layout.MajorCategory);
            metadata.SubcategoryId = string.IsNullOrWhiteSpace(layout.SubcategoryId)
                ? "other"
                : layout.SubcategoryId;
            metadata.SubcategoryOrder = layout.SubcategoryOrder;
            metadata.Category = LocalizationManager.GetCategoryName(layout.CategoryKey);
            metadata.SubcategoryLabel = LocalizationManager.GetUiText(
                layout.CompactLabelKey,
                string.IsNullOrWhiteSpace(layout.CompactFallback)
                    ? metadata.Category
                    : layout.CompactFallback);
            if (metadata.SubcategoryId is "health" or "breath_bar")
                metadata.SubcategoryLabel = LocalizationManager.GetUiText("settings.subcategory." + metadata.SubcategoryId, metadata.SubcategoryLabel);
            metadata.Name = LocalizationManager.GetSettingName(section, key);
            if (metadata.Name == key && !string.IsNullOrWhiteSpace(attributes?.DispName))
                metadata.Name = attributes.DispName;
            metadata.Description = attributes != null && !string.IsNullOrWhiteSpace(attributes.Description)
                ? attributes.Description
                : LocalizationManager.GetSettingDescription(
                    section,
                    key,
                    entry.Description != null ? entry.Description.Description : string.Empty);
            metadata.Advanced = attributes != null && attributes.IsAdvanced.HasValue
                ? attributes.IsAdvanced.Value
                : layout.DefaultAdvanced;
            metadata.Beta = string.Equals(section, "08.5 Weapon Icons", StringComparison.Ordinal) ||
                            string.Equals(section, "13.5 Current Weapon", StringComparison.Ordinal) ||
                            string.Equals(section, "16. Raid Start", StringComparison.Ordinal) ||
                            string.Equals(section, "17. BTR Passenger HUD", StringComparison.Ordinal);

            if (attributes != null)
            {
                metadata.Order = attributes.Order ?? 0;
                metadata.Browsable = attributes.StandaloneBrowsable != false;
                metadata.CustomDrawer = attributes.CustomDrawer;
            }

            return metadata;
        }

        private static ConfigurationManagerAttributes GetConfigurationManagerAttributes(ConfigEntryBase entry)
        {
            if (entry == null || entry.Description == null || entry.Description.Tags == null)
                return null;

            var tags = entry.Description.Tags;
            for (var i = 0; i < tags.Length; i++)
            {
                if (tags[i] is ConfigurationManagerAttributes attributes)
                    return attributes;
            }

            return null;
        }
    }
}
