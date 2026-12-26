using BepInEx.Configuration;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        internal static ConfigEntry<bool> CustomFactionIconsEnabled;
        internal static ConfigEntry<bool> CustomFactionIconsPreserveColors;
        internal static ConfigEntry<string> CustomPmcIconFile;
        internal static ConfigEntry<string> CustomUsecIconFile;
        internal static ConfigEntry<string> CustomBearIconFile;
        internal static ConfigEntry<string> CustomScavIconFile;
        internal static ConfigEntry<string> CustomGuardIconFile;
        internal static ConfigEntry<string> CustomBossIconFile;

        private void BindCustomFactionIconSettings()
        {
            const string section = "08.6 Custom Faction Icons";
            CustomFactionIconsEnabled = Config.Bind(section, "Custom Faction Icons Enabled", false,
                new ConfigDescription("Use custom PNG images for Kill Feed actor icons. Put the files in BepInEx/plugins/ImpactCue-UI-MOD/FactionIcons. Missing or invalid images fall back to the existing icons.", null, Ui(800)));
            CustomFactionIconsPreserveColors = Config.Bind(section, "Preserve PNG Colors", true,
                new ConfigDescription("Keep the original colors of custom PNG images. Disable to apply the existing Faction Icon Color or Boss Star Color. Existing opacity and outline settings still apply.", null, Ui(790)));
            CustomPmcIconFile = Config.Bind(section, "PMC Icon File", string.Empty,
                new ConfigDescription("Choose the common PMC PNG from the FactionIcons list. Select Default to use the built-in PMC icons. A valid USEC/BEAR-specific selection takes priority. Missing or invalid files use the built-in icons.", null, Ui(780)));
            CustomUsecIconFile = Config.Bind(section, "USEC Icon File", string.Empty,
                new ConfigDescription("Choose an optional USEC PNG from the FactionIcons list. Default means no USEC-specific PNG: the common PMC image is used first, then the built-in USEC icon. Missing or invalid files use the same fallback.", null, Ui(770)));
            CustomBearIconFile = Config.Bind(section, "BEAR Icon File", string.Empty,
                new ConfigDescription("Choose an optional BEAR PNG from the FactionIcons list. Default means no BEAR-specific PNG: the common PMC image is used first, then the built-in BEAR icon. Missing or invalid files use the same fallback.", null, Ui(760)));
            CustomScavIconFile = Config.Bind(section, "Scav Icon File", string.Empty,
                new ConfigDescription("Choose the PNG for Scav-style faction marks from the FactionIcons list, including non-boss Raiders/Rogues/Cultists. Select Default to use the built-in icon. Missing or invalid files use the built-in icon.", null, Ui(750)));
            CustomGuardIconFile = Config.Bind(section, "Guard Icon File", string.Empty,
                new ConfigDescription("Choose the PNG for boss guards/followers from the FactionIcons list. Select Default to use the built-in guard/follower icon logic. PMC squad members keep their PMC image. Named bosses such as Big Pipe and Birdeye use the Boss image.", null, Ui(740)));
            CustomBossIconFile = Config.Bind(section, "Boss Icon File", string.Empty,
                new ConfigDescription("Choose the common boss PNG from the FactionIcons list, including Killa/Tagilla and Black Division bosses. Select Default to use the built-in boss icons. Missing or invalid files keep the built-in boss icons.", null, Ui(730)));
        }
    }
}
