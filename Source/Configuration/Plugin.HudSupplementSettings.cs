using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        internal static ConfigEntry<Color> StatusLowAmmoWarningColor;
        internal static ConfigEntry<Color> StatusHydrationWarningColor;
        internal static ConfigEntry<Color> StatusEnergyWarningColor;
        internal static ConfigEntry<bool> StaminaHudWarningEnabled;
        internal static ConfigEntry<float> StaminaHudWarningThresholdPercent;
        internal static ConfigEntry<Color> StaminaHudWarningColor;
        internal static ConfigEntry<bool> StaminaHudNumberAsPercent;
        internal static ConfigEntry<bool> StatusHoldBreathShowLabel;
        internal static ConfigEntry<bool> StatusHoldBreathShowBar;
        internal static ConfigEntry<bool> StatusHoldBreathShowNumber;
        internal static ConfigEntry<Color> StatusHoldBreathColor;
        internal static ConfigEntry<bool> StatusHoldBreathWarningEnabled;
        internal static ConfigEntry<float> StatusHoldBreathWarningThresholdPercent;
        internal static ConfigEntry<Color> StatusHoldBreathWarningColor;
        internal static ConfigEntry<int> MagazineHudMaxVisible;
        internal static ConfigEntry<int> MagazineHudColumns;
        internal static ConfigEntry<bool> MagazineHudHideEmpty;
        internal static ConfigEntry<Color> MagazineHudColor;
        internal static ConfigEntry<bool> MagazineHudWarningEnabled;
        internal static ConfigEntry<float> MagazineHudWarningThresholdPercent;
        internal static ConfigEntry<Color> MagazineHudWarningColor;
        internal static ConfigEntry<Color> ArmorZonesHealthyColor;
        internal static ConfigEntry<Color> ArmorZonesWornColor;
        internal static ConfigEntry<Color> ArmorZonesDamagedColor;
        internal static ConfigEntry<bool> BtrPassengerHudShowSpeed;
        internal static ConfigEntry<bool> BtrPassengerHudShowPassengerCount;
        internal static ConfigEntry<bool> BtrPassengerHudShowStopTimer;
        internal static ConfigEntry<bool> CurrentWeaponHudShowIcon;

        private void BindHudSupplementSettings()
        {
            StatusLowAmmoWarningColor = Config.Bind("13. Compact HUD", "Low Ammo Warning Color", new Color(1f, 0.22f, 0.18f, 1f),
                new ConfigDescription("Ammo count color below the low-ammo threshold. Applies to all Tactical HUD presets.", null, Ui(750)));
            var resourceWarningColor = StatusHealthWarningColor != null ? StatusHealthWarningColor.Value : new Color(1f, 0.26f, 0.22f, 1f);
            StatusHydrationWarningColor = Config.Bind("13. Compact HUD", "Low Hydration Color", resourceWarningColor,
                new ConfigDescription("Hydration warning color, independent of the health warning color.", null, Ui(619)));
            StatusEnergyWarningColor = Config.Bind("13. Compact HUD", "Low Energy Color", resourceWarningColor,
                new ConfigDescription("Energy warning color, independent of the health warning color.", null, Ui(618)));

            StaminaHudNumberAsPercent = Config.Bind("13.7 Stamina HUD", "Show Stamina Percentage", false,
                new ConfigDescription("Show stamina as a percentage of its maximum instead of the raw value.", null, Ui(795)));
            StaminaHudWarningEnabled = Config.Bind("13.7 Stamina HUD", "Low Stamina Warning", false,
                new ConfigDescription("Use the warning color when stamina is at or below the configured percentage. No warning sound.", null, Ui(729)));
            StaminaHudWarningThresholdPercent = Config.Bind("13.7 Stamina HUD", "Low Stamina Threshold (%)", 25f,
                new ConfigDescription("Stamina percentage at or below which the warning color is used.", new AcceptableValueRange<float>(1f, 100f), Ui(728)));
            StaminaHudWarningColor = Config.Bind("13.7 Stamina HUD", "Low Stamina Color", new Color(1f, 0.26f, 0.22f, 1f),
                new ConfigDescription("Color of the label, bar, and number during a low-stamina warning.", null, Ui(727)));

            StatusHoldBreathShowLabel = Config.Bind("13. Compact HUD", "Show Breath Label", true,
                new ConfigDescription("Show the Breath Bar label. Single Icon Mode takes priority.", null, BreathBarUi(736)));
            StatusHoldBreathShowBar = Config.Bind("13. Compact HUD", "Show Breath Bar", true,
                new ConfigDescription("Show the Breath Bar. The lung icon remains visible. Single Icon Mode takes priority.", null, BreathBarUi(735)));
            StatusHoldBreathShowNumber = Config.Bind("13. Compact HUD", "Show Breath Number", true,
                new ConfigDescription("Show the remaining breath value. Single Icon Mode takes priority.", null, BreathBarUi(734)));
            StatusHoldBreathColor = Config.Bind("13. Compact HUD", "Breath Color", Color.white,
                new ConfigDescription("Normal color of the lung fill, label, bar, and number.", null, BreathBarUi(733)));
            StatusHoldBreathWarningEnabled = Config.Bind("13. Compact HUD", "Low Breath Warning", false,
                new ConfigDescription("Use the warning color when breath is at or below the configured percentage. No warning sound.", null, BreathBarUi(732)));
            StatusHoldBreathWarningThresholdPercent = Config.Bind("13. Compact HUD", "Low Breath Threshold (%)", 25f,
                new ConfigDescription("Breath percentage at or below which the warning color is used.", new AcceptableValueRange<float>(1f, 100f), BreathBarUi(731)));
            StatusHoldBreathWarningColor = Config.Bind("13. Compact HUD", "Low Breath Color", new Color(1f, 0.26f, 0.22f, 1f),
                new ConfigDescription("Color of the lung fill and Breath Bar during a low-breath warning.", null, BreathBarUi(730)));

            MagazineHudMaxVisible = Config.Bind("13.9 Magazine HUD", "Maximum Visible Magazines", 12,
                new ConfigDescription("Maximum number of magazine icons shown. The title counts all eligible magazines.", new AcceptableValueRange<int>(1, 12), Ui(794)));
            MagazineHudColumns = Config.Bind("13.9 Magazine HUD", "Magazine Columns", 6,
                new ConfigDescription("Number of magazine icons per row.", new AcceptableValueRange<int>(1, 6), Ui(793)));
            MagazineHudHideEmpty = Config.Bind("13.9 Magazine HUD", "Hide Empty Magazines", false,
                new ConfigDescription("Hide empty magazines from the list and title count. Remaining magazines keep their inventory order.", null, Ui(792)));
            MagazineHudColor = Config.Bind("13.9 Magazine HUD", "Magazine Color", Color.white,
                new ConfigDescription("Normal color of magazine icons and ammunition numbers.", null, Ui(749)));
            MagazineHudWarningEnabled = Config.Bind("13.9 Magazine HUD", "Low Magazine Warning", false,
                new ConfigDescription("Use the warning color for each magazine strictly below the configured percentage. No warning sound.", null, Ui(748)));
            MagazineHudWarningThresholdPercent = Config.Bind("13.9 Magazine HUD", "Low Magazine Threshold (%)", 25f,
                new ConfigDescription("Magazine percentage below which its icon and ammunition number use the warning color.", new AcceptableValueRange<float>(1f, 100f), Ui(747)));
            MagazineHudWarningColor = Config.Bind("13.9 Magazine HUD", "Low Magazine Color", new Color(1f, 0.22f, 0.18f, 1f),
                new ConfigDescription("Color of each low-ammo magazine icon and its ammunition number.", null, Ui(746)));

            ArmorZonesHealthyColor = Config.Bind("13.10 Armor Zones", "Healthy Armor Color", new Color(0.35f, 0.78f, 0.36f, 1f),
                new ConfigDescription("Armor zone color at full durability. Blends toward the worn color as durability decreases.", null, Ui(814)));
            ArmorZonesWornColor = Config.Bind("13.10 Armor Zones", "Worn Armor Color", new Color(0.91f, 0.79f, 0.24f, 1f),
                new ConfigDescription("Armor zone color at 50 percent durability.", null, Ui(813)));
            ArmorZonesDamagedColor = Config.Bind("13.10 Armor Zones", "Damaged Armor Color", new Color(0.88f, 0.29f, 0.23f, 1f),
                new ConfigDescription("Armor zone color at zero durability. Blends toward the worn color as durability increases.", null, Ui(812)));

            BtrPassengerHudShowSpeed = Config.Bind("17. BTR Passenger HUD", "Show Speed Gauge", true,
                new ConfigDescription("Show the BTR speed gauge, numeric speed, and km/h label.", null, Ui(499)));
            BtrPassengerHudShowPassengerCount = Config.Bind("17. BTR Passenger HUD", "Show Passenger Count", true,
                new ConfigDescription("Show the BTR passenger count. Seat indicators remain visible.", null, Ui(498)));
            BtrPassengerHudShowStopTimer = Config.Bind("17. BTR Passenger HUD", "Show Stop Timer", true,
                new ConfigDescription("Show remaining pause seconds when the BTR is stopped and a countdown is available.", null, Ui(497)));
            CurrentWeaponHudShowIcon = Config.Bind("13.5 Current Weapon", "Show Weapon Icon", true,
                new ConfigDescription("Show the current weapon icon. Disable and enable Show Weapon Name for a name-only HUD.", null, Ui(795)));
        }
    }
}
