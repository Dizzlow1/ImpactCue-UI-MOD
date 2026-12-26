using BepInEx.Configuration;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        internal sealed class TacticalHudPresetPart
        {
            internal string Name;
            internal ConfigEntry<bool> Visible;
            internal ConfigEntry<float> X;
            internal ConfigEntry<float> Y;
            internal ConfigEntry<float> Scale;
            internal ConfigEntry<float> Opacity;
        }

        internal static TacticalHudPresetPart[] TacticalGlassParts;
        internal static ConfigEntry<bool> TacticalGlassShowMagazineCapacity;
        internal static ConfigEntry<bool> TacticalGlassBackgroundVisible;
        internal static ConfigEntry<float> TacticalGlassBackgroundOpacity;

        internal static ConfigEntry<float> DefaultHealthBarOpacity;
        internal static ConfigEntry<float> DefaultHealthValueOpacity;
        internal static ConfigEntry<float> DefaultEnergyOpacity;
        internal static ConfigEntry<float> DefaultHydrationOpacity;
        internal static ConfigEntry<float> DefaultWeightOpacity;
        internal static ConfigEntry<float> DefaultAmmoCountOpacity;
        internal static ConfigEntry<float> DefaultAmmoTypeOpacity;
        internal static ConfigEntry<float> DefaultFireModeOpacity;
        internal static ConfigEntry<float> DefaultGrenadeOpacity;
        internal static ConfigEntry<float> DefaultWeaponNameOpacity;

        private void BindTacticalHudPresetSettings()
        {
            DefaultHealthBarOpacity = BindDefaultOpacity("Health Bar Opacity", 1f, 990);
            DefaultHealthValueOpacity = BindDefaultOpacity("Health Value Opacity", 1f, 980);
            ConfigureHealthElementMetadata(DefaultHealthBarOpacity, "Health Bar Opacity", 757);
            ConfigureHealthElementMetadata(DefaultHealthValueOpacity, "Health Value Opacity", 747);
            DefaultEnergyOpacity = BindDefaultOpacity("Energy Opacity", 1f, 970);
            DefaultHydrationOpacity = BindDefaultOpacity("Hydration Opacity", 1f, 960);
            DefaultWeightOpacity = BindDefaultOpacity("Weight Opacity", 1f, 950);
            DefaultAmmoCountOpacity = BindDefaultOpacity("Ammo Count Opacity", 1f, 940);
            DefaultAmmoTypeOpacity = BindDefaultOpacity("Ammo Type Opacity", 1f, 930);
            DefaultFireModeOpacity = BindDefaultOpacity("Fire Mode Opacity", 1f, 920);
            DefaultGrenadeOpacity = BindDefaultOpacity("Grenade Opacity", 1f, 910);
            DefaultWeaponNameOpacity = BindDefaultOpacity("Weapon Name Opacity", 1f, 900);

            ConfigureHealthElementMetadata(StatusHealthBarX, "Health Bar X", 760);
            ConfigureHealthElementMetadata(StatusHealthBarY, "Health Bar Y", 759);
            ConfigureHealthElementMetadata(StatusHealthBarScale, "Health Bar Scale", 758);
            ConfigureHealthElementMetadata(StatusHealthValueX, "Health Value X", 750);
            ConfigureHealthElementMetadata(StatusHealthValueY, "Health Value Y", 749);
            ConfigureHealthElementMetadata(StatusHealthValueScale, "Health Value Scale", 748);
            ConfigureDefaultElementMetadata(StatusEnergyX, "Energy X", 869);
            ConfigureDefaultElementMetadata(StatusEnergyY, "Energy Y", 868);
            ConfigureDefaultElementMetadata(StatusEnergyScale, "Energy Scale", 867);
            ConfigureDefaultElementMetadata(StatusHydrationX, "Hydration X", 859);
            ConfigureDefaultElementMetadata(StatusHydrationY, "Hydration Y", 858);
            ConfigureDefaultElementMetadata(StatusHydrationScale, "Hydration Scale", 857);
            ConfigureDefaultElementMetadata(StatusWeightX, "Weight X", 849);
            ConfigureDefaultElementMetadata(StatusWeightY, "Weight Y", 848);
            ConfigureDefaultElementMetadata(StatusWeightScale, "Weight Scale", 847);
            ConfigureDefaultElementMetadata(StatusAmmoCountX, "Ammo Count X", 839);
            ConfigureDefaultElementMetadata(StatusAmmoCountY, "Ammo Count Y", 838);
            ConfigureDefaultElementMetadata(StatusAmmoCountScale, "Ammo Count Scale", 837);
            ConfigureDefaultElementMetadata(StatusAmmoTypeX, "Ammo Type X", 829);
            ConfigureDefaultElementMetadata(StatusAmmoTypeY, "Ammo Type Y", 828);
            ConfigureDefaultElementMetadata(StatusAmmoTypeScale, "Ammo Type Scale", 827);
            ConfigureDefaultElementMetadata(StatusFireModeX, "Fire Mode X", 819);
            ConfigureDefaultElementMetadata(StatusFireModeY, "Fire Mode Y", 818);
            ConfigureDefaultElementMetadata(StatusFireModeScale, "Fire Mode Scale", 817);
            ConfigureDefaultElementMetadata(StatusGrenadeX, "Grenade X", 809);
            ConfigureDefaultElementMetadata(StatusGrenadeY, "Grenade Y", 808);
            ConfigureDefaultElementMetadata(StatusGrenadeScale, "Grenade Scale", 807);
            ConfigureDefaultElementMetadata(StatusWeaponNameX, "Weapon Name X", 799);
            ConfigureDefaultElementMetadata(StatusWeaponNameY, "Weapon Name Y", 798);
            ConfigureDefaultElementMetadata(StatusWeaponNameScale, "Weapon Name Scale", 797);

            ConfigureHealthElementMetadata(StatusShowHealth, "Show Health", 800);
            ConfigureHealthElementMetadata(StatusShowHealthBar, "Show Health Bar", 797);
            ConfigureHealthElementMetadata(StatusShowHealthIcon, "Show Health Logo", 795);
            ConfigureHealthElementMetadata(StatusShowHealthValue, "Show Health Value", 790);
            ConfigureHealthElementMetadata(StatusHealthOnlyWhenReduced, "Show Only When Health Is Reduced", 785);
            ConfigureDefaultElementMetadata(StatusShowEnergy, "Show Energy", 1080);
            ConfigureDefaultElementMetadata(StatusShowHydration, "Show Hydration", 1070);
            ConfigureDefaultElementMetadata(StatusShowWeight, "Show Weight", 1060);
            ConfigureDefaultElementMetadata(StatusShowAmmo, "Show Ammo", 1050);
            ConfigureDefaultElementMetadata(StatusShowFireMode, "Show Fire Mode", 1040);
            ConfigureDefaultElementMetadata(StatusShowGrenade, "Show Grenade", 1030);
            ConfigureDefaultElementMetadata(StatusShowWeaponName, "Show Weapon Name", 1020);
            ConfigureHealthElementMetadata(StatusShowMaxHealth, "Show Maximum Health", 770);
            ConfigureDefaultElementMetadata(WeaponShowMagazineCapacity, "Show Magazine Capacity", 1000);
            ConfigureDefaultElementMetadata(WeaponShowAmmoType, "Show Ammo Type", 995);

            var names = new[] { "Ammo Count", "Ammo Type", "Fire Mode", "Grenade" };
            var defaultX = new[] { 0.8510f, 0.8980f, 0.9050f, 0.9180f };
            var defaultY = new[] { 0.8530f, 0.8750f, 0.8920f, 0.9050f };
            var defaultScale = new[] { 1.00f, 0.95f, 0.92f, 0.94f };
            TacticalGlassParts = new TacticalHudPresetPart[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                var name = names[i];
                TacticalGlassParts[i] = new TacticalHudPresetPart
                {
                    Name = name,
                    Visible = Config.Bind("13.4 Tactical Glass", name + " Visible", true,
                        new ConfigDescription("Show this Tactical Glass element.", null, Ui(900 - i * 10))),
                    X = Config.Bind("13.4 Tactical Glass", name + " X", defaultX[i],
                        new ConfigDescription("Independent screen X position for this Tactical Glass element.", new AcceptableValueRange<float>(0f, 1f), Ui(899 - i * 10))),
                    Y = Config.Bind("13.4 Tactical Glass", name + " Y", defaultY[i],
                        new ConfigDescription("Independent screen Y position for this Tactical Glass element.", new AcceptableValueRange<float>(0f, 1f), Ui(898 - i * 10))),
                    Scale = Config.Bind("13.4 Tactical Glass", name + " Scale", defaultScale[i],
                        new ConfigDescription("Independent element size.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), Ui(897 - i * 10))),
                    Opacity = Config.Bind("13.4 Tactical Glass", name + " Opacity", 1f,
                        new ConfigDescription("Independent element opacity.", new AcceptableValueRange<float>(0f, 1f), Ui(896 - i * 10)))
                };
            }

            TacticalGlassShowMagazineCapacity = Config.Bind("13.4 Tactical Glass", "Show Magazine Capacity", true,
                new ConfigDescription("Show magazine capacity next to the current ammo count.", null, Ui(950)));
            TacticalGlassBackgroundVisible = Config.Bind("13.4 Tactical Glass", "Background Visible", true,
                new ConfigDescription("Show the Tactical Glass background surface and separator.", null, Ui(940)));
            TacticalGlassBackgroundOpacity = Config.Bind("13.4 Tactical Glass", "Background Opacity", 1f,
                new ConfigDescription("Opacity multiplier for the Tactical Glass background surface and separator.", new AcceptableValueRange<float>(0f, 1f), Ui(930)));
        }

        private ConfigEntry<float> BindDefaultOpacity(string key, float value, int order)
        {
            return Config.Bind("13.4 Default HUD", key, value,
                new ConfigDescription("Independent opacity for this Default HUD element.", new AcceptableValueRange<float>(0f, 1f), Ui(order)));
        }


        private static void ConfigureHealthElementMetadata(ConfigEntryBase entry, string displayName, int order)
        {
            if (entry == null)
                return;

            var attributes = GetConfigurationManagerAttributes(entry);
            if (attributes == null)
                return;

            attributes.StandaloneMajorCategory = SettingsMajorCategoryId.TacticalHud;
            attributes.StandaloneSubcategoryId = "health";
            attributes.StandaloneCategoryKey = "13. Compact HUD";
            attributes.StandaloneSubcategoryLabelKey = "hud.health.label";
            attributes.StandaloneSubcategoryLabel = "Health";
            attributes.StandaloneSubcategoryOrder = 22;
            attributes.DispName = displayName;
            attributes.Order = order;
            attributes.IsAdvanced = false;
            attributes.StandaloneBrowsable = true;
            attributes.Browsable = false;
        }

        private static void ConfigureDefaultElementMetadata(ConfigEntryBase entry, string displayName, int order)
        {
            if (entry == null)
                return;

            var attributes = GetConfigurationManagerAttributes(entry);
            if (attributes == null)
                return;

            attributes.StandaloneMajorCategory = SettingsMajorCategoryId.TacticalHud;
            attributes.StandaloneSubcategoryId = "default_hud";
            attributes.StandaloneCategoryKey = "13.4 Default HUD";
            attributes.StandaloneSubcategoryLabelKey = "settings.subcategory.default_hud";
            attributes.StandaloneSubcategoryLabel = "Default HUD";
            attributes.StandaloneSubcategoryOrder = 62;
            attributes.DispName = displayName;
            attributes.Order = order;
            attributes.IsAdvanced = false;
            attributes.StandaloneBrowsable = false;
            attributes.Browsable = false;
        }

        internal static float GetDefaultElementOpacity(ConfigEntry<float> entry)
        {
            return entry != null ? UnityEngine.Mathf.Clamp01(entry.Value) : 1f;
        }

        internal static float GetTacticalGlassElementOpacity(int index)
        {
            if (TacticalGlassParts == null || index < 0 || index >= TacticalGlassParts.Length || TacticalGlassParts[index] == null || TacticalGlassParts[index].Opacity == null)
                return 1f;
            return UnityEngine.Mathf.Clamp01(TacticalGlassParts[index].Opacity.Value);
        }

        private static void UpdateTacticalHudPresetSettingVisibility()
        {
            var preset = PlayerStatusHudPreset != null ? PlayerStatusHudPreset.Value : CompactHudPreset.Default;
            var showDefault = preset == CompactHudPreset.Default;
            var showGlass = preset == CompactHudPreset.TacticalGlass;
            var showStrip = preset == CompactHudPreset.CombatStrip;

            var defaultEntries = new ConfigEntryBase[]
            {
                StatusShowHealth, StatusShowHealthBar, StatusShowHealthIcon, StatusShowHealthValue, StatusHealthOnlyWhenReduced, StatusShowEnergy, StatusShowHydration, StatusShowWeight,
                StatusShowAmmo, StatusShowFireMode, StatusShowGrenade, StatusShowWeaponName,
                StatusShowMaxHealth, WeaponShowMagazineCapacity, WeaponShowAmmoType,
                StatusHealthBarX, StatusHealthBarY, StatusHealthBarScale,
                StatusHealthValueX, StatusHealthValueY, StatusHealthValueScale,
                StatusEnergyX, StatusEnergyY, StatusEnergyScale,
                StatusHydrationX, StatusHydrationY, StatusHydrationScale,
                StatusWeightX, StatusWeightY, StatusWeightScale,
                StatusAmmoCountX, StatusAmmoCountY, StatusAmmoCountScale,
                StatusAmmoTypeX, StatusAmmoTypeY, StatusAmmoTypeScale,
                StatusFireModeX, StatusFireModeY, StatusFireModeScale,
                StatusGrenadeX, StatusGrenadeY, StatusGrenadeScale,
                StatusWeaponNameX, StatusWeaponNameY, StatusWeaponNameScale,
                DefaultHealthBarOpacity, DefaultHealthValueOpacity, DefaultEnergyOpacity,
                DefaultHydrationOpacity, DefaultWeightOpacity, DefaultAmmoCountOpacity,
                DefaultAmmoTypeOpacity, DefaultFireModeOpacity, DefaultGrenadeOpacity,
                DefaultWeaponNameOpacity,
                StatusHealthWarningPercent, StatusHydrationWarningValue, StatusEnergyWarningValue,
                StatusHealthColor, StatusHealthIconColor, StatusHealthWarningColor,
                StatusHydrationColor, StatusEnergyColor
            };
            for (var i = 0; i < defaultEntries.Length; i++)
                SetConfigBrowsable(defaultEntries[i], showDefault);

            if (TacticalGlassParts != null)
            {
                for (var i = 0; i < TacticalGlassParts.Length; i++)
                {
                    var part = TacticalGlassParts[i];
                    if (part == null) continue;
                    SetConfigBrowsable(part.Visible, showGlass);
                    SetConfigBrowsable(part.X, showGlass);
                    SetConfigBrowsable(part.Y, showGlass);
                    SetConfigBrowsable(part.Scale, showGlass);
                    SetConfigBrowsable(part.Opacity, showGlass);
                }
            }
            SetConfigBrowsable(TacticalGlassShowMagazineCapacity, showGlass);
            SetConfigBrowsable(TacticalGlassBackgroundVisible, showGlass);
            SetConfigBrowsable(TacticalGlassBackgroundOpacity, showGlass);

            if (StripParts != null)
            {
                for (var i = 0; i < StripParts.Length; i++)
                {
                    var part = StripParts[i];
                    if (part == null) continue;
                    SetConfigBrowsable(part.Visible, showStrip);
                    SetConfigBrowsable(part.X, showStrip);
                    SetConfigBrowsable(part.Y, showStrip);
                    SetConfigBrowsable(part.Scale, showStrip);
                    SetConfigBrowsable(part.Opacity, showStrip);
                }
            }
            SetConfigBrowsable(StripAccent, showStrip);
        }
    }
}
