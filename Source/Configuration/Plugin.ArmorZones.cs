using BepInEx.Configuration;
namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        internal static ConfigEntry<bool> ArmorZonesEnabled;
        internal static ConfigEntry<bool> ArmorZonesFront;
        internal static ConfigEntry<bool> ArmorZonesBack;
        internal static ConfigEntry<bool> ArmorZonesShowLabels;
        internal static ConfigEntry<bool> ArmorZonesShowStatusText;
        internal static ConfigEntry<bool> ArmorZonesIndependentLayout;
        internal static ConfigEntry<float> ArmorZonesX;
        internal static ConfigEntry<float> ArmorZonesY;
        internal static ConfigEntry<float> ArmorZonesScale;
        internal static ConfigEntry<float> ArmorZonesOpacity;
        internal static ConfigEntry<float> ArmorZonesFrontX;
        internal static ConfigEntry<float> ArmorZonesFrontY;
        internal static ConfigEntry<float> ArmorZonesFrontScale;
        internal static ConfigEntry<float> ArmorZonesFrontOpacity;
        internal static ConfigEntry<float> ArmorZonesBackX;
        internal static ConfigEntry<float> ArmorZonesBackY;
        internal static ConfigEntry<float> ArmorZonesBackScale;
        internal static ConfigEntry<float> ArmorZonesBackOpacity;

        private void BindArmorZoneHud()
        {
            ArmorZonesEnabled = Config.Bind("13.10 Armor Zones", "Armor Zones Enabled", false, new ConfigDescription("Display your equipped armor durability by body zone.", null, Ui(900)));
            ArmorZonesFront = Config.Bind("13.10 Armor Zones", "Show Front", true, new ConfigDescription("Display the front armor figure.", null, Ui(895)));
            ArmorZonesBack = Config.Bind("13.10 Armor Zones", "Show Back", true, new ConfigDescription("Display the back armor figure.", null, Ui(890)));
            ArmorZonesShowLabels = Config.Bind("13.10 Armor Zones", "Show Front Back Labels", true, new ConfigDescription("Display the FRONT and BACK labels below the armor figures.", null, Ui(885)));
            ArmorZonesShowStatusText = Config.Bind("13.10 Armor Zones", "Show Status Text", true, new ConfigDescription("Display Armor Condition status text such as waiting, preview, or partial data.", null, Ui(880)));
            ArmorZonesIndependentLayout = Config.Bind("13.10 Armor Zones", "Independent Front Back Layout", false, new ConfigDescription("Move, resize, and adjust Front and Back figures independently.", null, Ui(875)));

            ArmorZonesX = Config.Bind("13.10 Armor Zones", "Position X", 0.04f, new ConfigDescription("Horizontal position for the combined Armor Condition layout.", new AcceptableValueRange<float>(0f, 1f), Ui(870)));
            ArmorZonesY = Config.Bind("13.10 Armor Zones", "Position Y", 0.55f, new ConfigDescription("Vertical position for the combined Armor Condition layout.", new AcceptableValueRange<float>(0f, 1f), Ui(865)));
            ArmorZonesScale = Config.Bind("13.10 Armor Zones", "Scale", 1f, new ConfigDescription("Armor figure size multiplier for the combined layout.", new AcceptableValueRange<float>(0.5f, 3f), Ui(860)));
            ArmorZonesOpacity = Config.Bind("13.10 Armor Zones", "Opacity", 0.95f, new ConfigDescription("Armor figure opacity for the combined layout.", new AcceptableValueRange<float>(0.1f, 1f), Ui(855)));

            ArmorZonesFrontX = Config.Bind("13.10 Armor Zones", "Front Position X", 0.04f, new ConfigDescription("Horizontal position of the Front figure when independent layout is enabled.", new AcceptableValueRange<float>(0f, 1f), Ui(850)));
            ArmorZonesFrontY = Config.Bind("13.10 Armor Zones", "Front Position Y", 0.55f, new ConfigDescription("Vertical position of the Front figure when independent layout is enabled.", new AcceptableValueRange<float>(0f, 1f), Ui(845)));
            ArmorZonesFrontScale = Config.Bind("13.10 Armor Zones", "Front Scale", 1f, new ConfigDescription("Front figure size multiplier when independent layout is enabled.", new AcceptableValueRange<float>(0.5f, 3f), Ui(840)));
            ArmorZonesFrontOpacity = Config.Bind("13.10 Armor Zones", "Front Opacity", 0.95f, new ConfigDescription("Front figure opacity when independent layout is enabled.", new AcceptableValueRange<float>(0.1f, 1f), Ui(835)));

            ArmorZonesBackX = Config.Bind("13.10 Armor Zones", "Back Position X", 0.085f, new ConfigDescription("Horizontal position of the Back figure when independent layout is enabled.", new AcceptableValueRange<float>(0f, 1f), Ui(830)));
            ArmorZonesBackY = Config.Bind("13.10 Armor Zones", "Back Position Y", 0.55f, new ConfigDescription("Vertical position of the Back figure when independent layout is enabled.", new AcceptableValueRange<float>(0f, 1f), Ui(825)));
            ArmorZonesBackScale = Config.Bind("13.10 Armor Zones", "Back Scale", 1f, new ConfigDescription("Back figure size multiplier when independent layout is enabled.", new AcceptableValueRange<float>(0.5f, 3f), Ui(820)));
            ArmorZonesBackOpacity = Config.Bind("13.10 Armor Zones", "Back Opacity", 0.95f, new ConfigDescription("Back figure opacity when independent layout is enabled.", new AcceptableValueRange<float>(0.1f, 1f), Ui(815)));
        }
    }
}
