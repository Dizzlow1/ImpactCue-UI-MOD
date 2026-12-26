using BepInEx.Configuration;
using UnityEngine;
namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        internal sealed class StripPart
        {
            internal string Name;
            internal ConfigEntry<bool> Visible;
            internal ConfigEntry<float> X, Y, Scale, Opacity;
        }
        internal static StripPart[] StripParts;
        internal static ConfigEntry<Color> StripAccent;
        private void BindCombatStrip()
        {
            var names = new[] { "Weapon Icon", "Weapon Name", "Ammo Count", "Magazine Capacity", "Ammo Type", "Fire Mode", "Grenade Icon", "Grenade Count", "Grenade Name", "Accent Line", "Fade Background" };
            StripParts = new StripPart[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                var name = names[i];
                var configName = i == 3 ? "Reserve Ammo" : name;
                StripParts[i] = new StripPart
                {
                    Name = name,
                    Visible = Config.Bind("13.6 Combat Strip", configName + " Visible", true, new ConfigDescription("Show this Combat Strip element.", null, Ui(900 - i * 10))),
                    X = Config.Bind("13.6 Combat Strip", configName + " X", 0f, new ConfigDescription("Horizontal offset from the reference layout.", new AcceptableValueRange<float>(-600f, 600f), Ui(899 - i * 10))),
                    Y = Config.Bind("13.6 Combat Strip", configName + " Y", 0f, new ConfigDescription("Vertical offset from the reference layout.", new AcceptableValueRange<float>(-200f, 200f), Ui(898 - i * 10))),
                    Scale = Config.Bind("13.6 Combat Strip", configName + " Scale", 1f, new ConfigDescription("Independent element size.", new AcceptableValueRange<float>(0.25f, 4f), Ui(897 - i * 10))),
                    Opacity = Config.Bind("13.6 Combat Strip", configName + " Opacity", 1f, new ConfigDescription("Independent element opacity.", new AcceptableValueRange<float>(0f, 1f), Ui(896 - i * 10)))
                };
            }
            StripAccent = Config.Bind("13.6 Combat Strip", "Accent Color", new Color(0.10f, 0.82f, 1f, 1f), new ConfigDescription("Color of the fading line and background.", null, Ui(1000)));
        }
    }
}
