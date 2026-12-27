using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        private void BindConfiguration()
        {
            BindCombatStrip();
            BindRaidOptions();

            var localeOptions = LocalizationManager.DiscoverLocaleOptions();
            InterfaceLanguage = Config.Bind("01. General", "Language", "en",
                new ConfigDescription(
                    "Select a locale discovered from the locales folder. JSON files are shown by filename without the .json extension. Add a locale JSON file and restart the game to refresh this list.",
                    new AcceptableValueList<string>(localeOptions),
                    HiddenUi()));
            StandaloneSettingsHotkey = Config.Bind("01. General", "Standalone Settings Hotkey", KeyCode.F10,
                new ConfigDescription("Open or close the built-in ImpactCue settings window. This does not require ConfigurationManager/F12.", null, Ui(1005)));
            ImpactCueEnabled = Config.Bind("01. General", "ImpactCue Enabled", true,
                new ConfigDescription("Master switch for ImpactCue HUD rendering.", null, Ui(1000)));
            HudPositionEditMode = Config.Bind("01. General", "HUD Position Edit Mode", false,
                new ConfigDescription(
                    "Enable, close the settings window, then drag ImpactCue HUD blocks to reposition them. With HUD Click To Settings enabled, click a block without dragging to open its matching built-in settings.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawHudPositionEditButton,
                        Order = 990,
                        Browsable = false,
                        StandaloneBrowsable = true
                    }));
            HudClickToSettingsEnabled = Config.Bind("01. General", "HUD Click To Settings", true,
                new ConfigDescription(
                    "While HUD Position Edit Mode is active, click a HUD block without dragging to open its matching built-in ImpactCue settings. Disable to keep edit mode drag-only.",
                    null, Ui(985)));
            GlobalHudScale = Config.Bind("01. General", "HUD Scale", 1.00f,
                new ConfigDescription("Global size multiplier applied to all ImpactCue HUD elements.",
                    new AcceptableValueRange<float>(0.60f, 1.60f), Ui(980)));
            GlobalHudOpacity = Config.Bind("01. General", "HUD Opacity", 1.00f,
                new ConfigDescription("Global opacity applied to all ImpactCue HUD elements.",
                    new AcceptableValueRange<float>(0.20f, 1.00f), Ui(970)));
            HudTextOutlineEnabled = Config.Bind("01. General", "HUD Text Outline Enabled", false,
                new ConfigDescription("Draw a separate outline around ImpactCue HUD text without replacing the existing drop shadow.", null, Ui(965)));
            HudTextOutlineColor = Config.Bind("01. General", "HUD Text Outline Color", new Color(0f, 0f, 0f, 0.90f),
                new ConfigDescription("Color and opacity of the optional HUD text outline.", null, Ui(964)));
            HudTextOutlineThickness = Config.Bind("01. General", "HUD Text Outline Thickness", 1.00f,
                new ConfigDescription("Thickness of the optional HUD text outline at 1080p.",
                    new AcceptableValueRange<float>(0.50f, 3.00f), Ui(963)));
            HudImageOutlineEnabled = Config.Bind("01. General", "HUD Image Outline Enabled", false,
                new ConfigDescription("Draw a configurable outline around supported ImpactCue HUD image and icon elements.", null, Ui(962)));
            HudImageOutlineColor = Config.Bind("01. General", "HUD Image Outline Color", new Color(0f, 0f, 0f, 0.90f),
                new ConfigDescription("Color and opacity of the optional HUD image outline.", null, Ui(961)));
            HudImageOutlineThickness = Config.Bind("01. General", "HUD Image Outline Thickness", 1.00f,
                new ConfigDescription("Thickness of the optional HUD image outline at 1080p.",
                    new AcceptableValueRange<float>(0.50f, 3.00f), Ui(960)));
            HideHudWhenInventoryOpen = Config.Bind("01. General", "Hide HUD While Inventory Is Open", true,
                new ConfigDescription("Hide all ImpactCue HUD rendering while the in-raid inventory/loot screen is open.", null, Ui(960)));
            PatchNotesInfo = Config.Bind("01. General", "Patch Notes", false,
                new ConfigDescription(
                    "Reserved for older configs.",
                    null,
                    HiddenUi()));

            EnableHitMarker = Config.Bind("02. Hit Marker", "Hit Marker Enabled", true,
                new ConfigDescription("Show the hit marker when your attack damages another player/bot.", null, Ui(900)));
            ShowHitMarkerWhileAiming = Config.Bind("02. Hit Marker", "Show Hit Marker While Scoped", true,
                new ConfigDescription("Disable to hide only the hit marker while aiming/scoped. Floating damage remains independent.", null, Ui(890)));
            HitMarkerStyle = Config.Bind("02. Hit Marker", "Style", MarkerStyleMode.ClassicX,
                new ConfigDescription("Procedural ImpactCue marker style. No external UI assets are used.", null, Ui(880)));
            HitMarkerColor = Config.Bind("02. Hit Marker", "Color", Color.white,
                new ConfigDescription("Normal hit marker color.", null, Ui(870)));
            MarkerScale = Config.Bind("02. Hit Marker", "Size", 0.88f,
                new ConfigDescription("Hit marker size multiplier.", new AcceptableValueRange<float>(0.50f, 2.00f), Ui(860)));
            HitDuration = Config.Bind("02. Hit Marker", "Duration", 0.24f,
                new ConfigDescription("Hit marker lifetime in seconds.", new AcceptableValueRange<float>(0.08f, 1.00f), Ui(850)));
            MarkerThickness = Config.Bind("02. Hit Marker", "Thickness", 1.75f,
                new ConfigDescription("Base marker line thickness at 1080p.", new AcceptableValueRange<float>(0.80f, 4.00f), Ui(840)));
            MarkerGap = Config.Bind("02. Hit Marker", "Gap", 17.0f,
                new ConfigDescription("Final gap between the marker and screen center at 1080p.", new AcceptableValueRange<float>(6.0f, 36.0f), Ui(830)));
            UseKillMarkerColor = Config.Bind("02. Hit Marker", "Use Kill Color", false,
                new ConfigDescription("Use a separate color when the registered hit is lethal.", null, Ui(820)));
            KillMarkerColor = Config.Bind("02. Hit Marker", "Kill Color", Color.white,
                new ConfigDescription("Color used for lethal-hit markers when Use Kill Color is enabled.", null, Ui(810)));
            UseHeadshotMarkerColor = Config.Bind("02. Hit Marker", "Use Headshot Color", false,
                new ConfigDescription("Use a separate color for head hits.", null, Ui(800)));
            HeadshotHitMarkerColor = Config.Bind("02. Hit Marker", "Headshot Color", Color.white,
                new ConfigDescription("Color used for head-hit markers when Use Headshot Color is enabled.", null, Ui(790)));

            ArmorHitIconEnabled = Config.Bind("02. Hit Marker", "Armor Hit Icon Enabled", true,
                new ConfigDescription("Show the armor shield only for confirmed armor contact. Blocked hits are red and penetrations are blue; Flesh hits never show it.", null, Ui(780)));
            PenetratedArmorHitIconEnabled = Config.Bind("02. Hit Marker", "Penetrated Armor Icon Enabled", true,
                new ConfigDescription("Show the armor shield when the hit penetrates armor. Disable this without affecting blocked or deflected armor hits.", null, Ui(775)));
            BlockedArmorHitIconEnabled = Config.Bind("02. Hit Marker", "Blocked Armor Icon Enabled", true,
                new ConfigDescription("Show the armor shield when armor blocks or deflects the hit. Disable this without affecting penetrated armor hits.", null, Ui(773)));
            ArmorHitIconScale = Config.Bind("02. Hit Marker", "Armor Hit Icon Size", 1.00f,
                new ConfigDescription("Armor contact icon size multiplier.", new AcceptableValueRange<float>(0.50f, 2.50f), Ui(770)));
            ArmorHitIconOpacity = Config.Bind("02. Hit Marker", "Armor Hit Icon Opacity", 0.84f,
                new ConfigDescription("Opacity of the armor contact icon.", new AcceptableValueRange<float>(0.10f, 1.00f), Ui(760)));
            ArmorHitIconDuration = Config.Bind("02. Hit Marker", "Armor Hit Icon Duration", 0.16f,
                new ConfigDescription("How long the armor contact icon remains visible after the latest armor hit.", new AcceptableValueRange<float>(0.06f, 1.00f), Ui(750)));
            ArmorHitIconMotionStrength = Config.Bind("02. Hit Marker", "Armor Hit Icon Motion Strength", 0.85f,
                new ConfigDescription("Controls the restrained pop and sustained full-auto motion of the armor icon.", new AcceptableValueRange<float>(0.00f, 2.00f), Ui(740)));
            ArmorHitIconSustainWindow = Config.Bind("02. Hit Marker", "Armor Hit Icon Sustain Window", 0.085f,
                new ConfigDescription("Time window used to treat repeated armor contacts as one sustained full-auto burst.", new AcceptableValueRange<float>(0.02f, 0.25f), Ui(730)));
            ArmorHitIconOffsetX = Config.Bind("02. Hit Marker", "Armor Hit Icon Offset X", 0f,
                new ConfigDescription("Horizontal offset from the Hit Marker position at 1080p.", new AcceptableValueRange<float>(-200f, 200f), Ui(720)));
            ArmorHitIconOffsetY = Config.Bind("02. Hit Marker", "Armor Hit Icon Offset Y", 12f,
                new ConfigDescription("Vertical offset from the Hit Marker position at 1080p. Positive values move the icon downward.", new AcceptableValueRange<float>(-200f, 200f), Ui(710)));
            ArmorHitIconColor = Config.Bind("02. Hit Marker", "Armor Hit Icon Color", new Color(0.16f, 0.62f, 1.00f, 1f),
                new ConfigDescription("Color used when an armor hit penetrates.", null, Ui(700)));
            ArmorHitIconBlockedColor = Config.Bind("02. Hit Marker", "Armor Blocked Icon Color", new Color(1.00f, 0.29f, 0.29f, 1f),
                new ConfigDescription("Color used when armor stops or deflects the hit.", null, Ui(690)));

            ShowDamageNumber = Config.Bind("03. Floating Damage", "Floating Damage Enabled", true,
                new ConfigDescription("Show floating damage numbers independently from the hit marker.", null, Ui(700)));
            DamageColor = Config.Bind("03. Floating Damage", "Color", Color.white,
                new ConfigDescription("Normal floating damage color.", null, Ui(690)));
            HeadshotDamageColor = Config.Bind("03. Floating Damage", "Headshot Color", Color.white,
                new ConfigDescription("Floating damage color for head hits. Default remains white.", null, Ui(680)));
            DamageScale = Config.Bind("03. Floating Damage", "Font Size", 0.92f,
                new ConfigDescription("Floating damage text size multiplier.", new AcceptableValueRange<float>(0.55f, 1.80f), Ui(670)));
            DamageFloatDuration = Config.Bind("03. Floating Damage", "Duration", 0.68f,
                new ConfigDescription("Floating damage lifetime in seconds.", new AcceptableValueRange<float>(0.25f, 1.50f), Ui(660)));
            DamageFloatRise = Config.Bind("03. Floating Damage", "Float Distance", 42f,
                new ConfigDescription("How far damage numbers rise in screen pixels at 1080p.", new AcceptableValueRange<float>(10f, 100f), Ui(650)));
            DamageFadeOut = Config.Bind("03. Floating Damage", "Fade Out", true,
                new ConfigDescription("Fade damage numbers near the end of their lifetime.", null, Ui(640)));
            DamageShowDecimal = Config.Bind("03. Floating Damage", "Show Decimal", false,
                new ConfigDescription("Show one decimal place instead of rounded whole damage.", null, Ui(630)));
            CombineRapidHits = Config.Bind("03. Floating Damage", "Combine Rapid Hits", false,
                new ConfigDescription("Combine rapid hits on the same target into one floating number.", null, Ui(620)));
            DamageMergeWindow = Config.Bind("03. Floating Damage", "Combine Window", 0.15f,
                new ConfigDescription("Maximum time between hits that may be combined.", new AcceptableValueRange<float>(0.05f, 0.50f), Ui(610)));
            PreventDamageOverlap = Config.Bind("03. Floating Damage", "Prevent Overlap", true,
                new ConfigDescription("Prevent active floating-damage labels from covering each other.", null, Ui(600)));
            DamageSpreadMode = Config.Bind("03. Floating Damage", "Damage Spread Pattern", DamageSpreadPattern.Smart,
                new ConfigDescription("Overlap layout: Smart finds nearby open slots, Alternating fans left/right, Vertical stacks upward, None disables collision repositioning.", null, Ui(590)));
            DamageMinimumSeparation = Config.Bind("03. Floating Damage", "Minimum Damage Separation", 18f,
                new ConfigDescription("Minimum extra spacing used by floating-damage collision avoidance at 1080p.", new AcceptableValueRange<float>(0f, 40f), Ui(580)));
            DamageMaximumOffset = Config.Bind("03. Floating Damage", "Maximum Damage Offset", 80f,
                new ConfigDescription("Maximum distance a collision-resolved damage label may move from its intended position at 1080p.", new AcceptableValueRange<float>(20f, 180f), Ui(570)));

            EnableKillFeed = Config.Bind("04. Kill Feed", "Kill Feed Enabled", true,
                new ConfigDescription("Show the frameless ImpactCue kill feed.", null, Ui(600)));
            OwnKillsOnly = Config.Bind("04. Kill Feed", "Own Kills Only", true,
                new ConfigDescription("Only show your kills. Disable to include observed kill events.", null, Ui(590)));
            FeedScale = Config.Bind("04. Kill Feed", "Font / UI Size", 0.82f,
                new ConfigDescription("Kill feed size multiplier.", new AcceptableValueRange<float>(HudScaleLimits.KillFeedOverallMin, HudScaleLimits.KillFeedOverallMax), Ui(580)));
            FeedDuration = Config.Bind("04. Kill Feed", "Display Duration", 4.5f,
                new ConfigDescription("Seconds each entry remains visible.", new AcceptableValueRange<float>(1.0f, 15.0f), Ui(570)));
            MaxFeedEntries = Config.Bind("04. Kill Feed", "Max Entries", 6,
                new ConfigDescription("Maximum visible kill feed entries.", new AcceptableValueRange<int>(1, 10), Ui(560)));
            FeedFadeDuration = Config.Bind("04. Kill Feed", "Fade Duration", 0.50f,
                new ConfigDescription("Fade-out duration in seconds.", new AcceptableValueRange<float>(0.10f, 1.50f), Ui(550)));
            KillerNameColor = Config.Bind("04. Kill Feed", "Killer Name Color", Color.white,
                new ConfigDescription("Killer-name color.", null, Ui(540)));
            VictimNameColor = Config.Bind("04. Kill Feed", "Victim Name Color", new Color(1.00f, 0.23f, 0.23f, 1f),
                new ConfigDescription("Fallback victim-name color used when faction coloring is disabled or the victim faction is unknown.", null, Ui(530)));
            ColorVictimNameByFaction = Config.Bind("04. Kill Feed", "Color Victim Name By Faction", false,
                new ConfigDescription("Color victim names by identity for faster recognition. USEC, BEAR, SCAV, Boss, Follower, Rogue, Raider, and Cultist each have their own configurable color; other identities use Victim Name Color.", null, Ui(529)));
            VictimUsecColor = Config.Bind("04. Kill Feed", "USEC Victim Color", new Color(0.28f, 0.66f, 1.00f, 1f),
                new ConfigDescription("Victim-name color used for USEC when faction coloring is enabled.", null, Ui(528)));
            VictimBearColor = Config.Bind("04. Kill Feed", "BEAR Victim Color", new Color(1.00f, 0.53f, 0.18f, 1f),
                new ConfigDescription("Victim-name color used for BEAR when faction coloring is enabled.", null, Ui(527)));
            VictimScavColor = Config.Bind("04. Kill Feed", "SCAV Victim Color", new Color(0.64f, 0.67f, 0.70f, 1f),
                new ConfigDescription("Victim-name color used for SCAV when faction coloring is enabled.", null, Ui(526)));
            VictimBossColor = Config.Bind("04. Kill Feed", "Boss Victim Color", new Color(1.00f, 0.28f, 0.24f, 1f),
                new ConfigDescription("Victim-name color used for main bosses when faction coloring is enabled.", null, Ui(525)));
            VictimFollowerColor = Config.Bind("04. Kill Feed", "Follower Victim Color", new Color(0.95f, 0.68f, 0.24f, 1f),
                new ConfigDescription("Victim-name color used for boss followers and guards when faction coloring is enabled.", null, Ui(524)));
            VictimRogueColor = Config.Bind("04. Kill Feed", "Rogue Victim Color", new Color(0.28f, 0.80f, 0.86f, 1f),
                new ConfigDescription("Victim-name color used for Rogues when faction coloring is enabled.", null, Ui(523)));
            VictimRaiderColor = Config.Bind("04. Kill Feed", "Raider Victim Color", new Color(0.70f, 0.48f, 0.96f, 1f),
                new ConfigDescription("Victim-name color used for Raiders when faction coloring is enabled.", null, Ui(522)));
            VictimCultistColor = Config.Bind("04. Kill Feed", "Cultist Victim Color", new Color(0.72f, 0.34f, 0.82f, 1f),
                new ConfigDescription("Victim-name color used for Cultists when faction coloring is enabled.", null, Ui(521)));
            DistanceColor = Config.Bind("04. Kill Feed", "Distance Color", new Color(0.49f, 0.94f, 0.42f, 1f),
                new ConfigDescription("Kill-distance color.", null, Ui(520)));
            WeaponNameColor = Config.Bind("04. Kill Feed", "Weapon Name Color", Color.white,
                new ConfigDescription("Color of the localized EFT/SPT weapon ShortName; unresolved values fall back to a broad weapon category.", null, Ui(510)));
            HeadshotColor = Config.Bind("04. Kill Feed", "Headshot Marker Color", new Color(1.00f, 0.20f, 0.18f, 1f),
                new ConfigDescription("Headshot-only kill feed marker color.", null, Ui(500)));
            KillFeedFontFamily = Config.Bind("04. Kill Feed", "Font Family", "Default",
                new ConfigDescription("Font used only by Kill Feed text. The installed font list is cached once during startup.", new AcceptableValueList<string>(DiscoverKillFeedFontOptions()), Ui(499)));
            FeedBackdropEnabled = Config.Bind("04. Kill Feed", "Row Background Enabled", false,
                new ConfigDescription("Show the subtle banner behind each standard Kill Feed row. Independent element layout remains frameless.", null, Ui(499)));
            FeedBackdropOpacity = Config.Bind("04. Kill Feed", "Row Background Opacity", 0.12f,
                new ConfigDescription("Opacity of the Kill Feed row background banner.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(498)));
            FeedBackdropColor = Config.Bind("04. Kill Feed", "Row Background Color", new Color(0.015f, 0.018f, 0.022f, 1f),
                new ConfigDescription("Color of the Kill Feed row background banner.", null, Ui(497)));

            FeedAnchorPreset = Config.Bind("05. Kill Feed Layout", "Kill Feed Anchor", KillFeedAnchorPreset.TopCenter,
                new ConfigDescription("Screen anchor for the kill feed. Custom uses the advanced Custom Kill Feed X/Y values.", null, Ui(500)));
            FeedOffsetX = Config.Bind("05. Kill Feed Layout", "Kill Feed Offset X", 0f,
                new ConfigDescription("Horizontal pixel offset from the selected anchor at 1080p.", new AcceptableValueRange<float>(-1000f, 1000f), Ui(490)));
            FeedOffsetY = Config.Bind("05. Kill Feed Layout", "Kill Feed Offset Y", 32f,
                new ConfigDescription("Vertical pixel offset from the selected anchor at 1080p. Default is 32px lower than the safe-area anchor.", new AcceptableValueRange<float>(-500f, 1000f), Ui(480)));
            FeedHeaderMode = Config.Bind("05. Kill Feed Layout", "Kill Feed Header", KillFeedHeaderMode.EditModeOnly,
                new ConfigDescription("KILL FEED header visibility: Hidden, EditModeOnly, or Always.", null, Ui(470)));
            FeedHeaderSpacing = Config.Bind("05. Kill Feed Layout", "Kill Feed Header Spacing", 16f,
                new ConfigDescription("Vertical spacing between the KILL FEED header and the first entry at 1080p.", new AcceptableValueRange<float>(0f, 48f), Ui(460)));
            FeedEntrySpacing = Config.Bind("05. Kill Feed Layout", "Kill Feed Entry Spacing", 2f,
                new ConfigDescription("Vertical gap between kill feed rows at 1080p.", new AcceptableValueRange<float>(0f, 16f), Ui(450)));
            FeedElementSpacing = Config.Bind("05. Kill Feed Layout", "Kill Feed Element Spacing", 12f,
                new ConfigDescription("Horizontal spacing between killer, weapon, victim, distance, and headshot elements at 1080p.", new AcceptableValueRange<float>(2f, 28f), Ui(440)));
            FeedIndependentElementLayout = Config.Bind("05. Kill Feed Layout", "Independent Kill Feed Element Layout", false,
                new ConfigDescription("Allow killer/victim names, identity icons, weapon, distance, and headshot marker to be moved and scaled independently inside every kill-feed row while HUD Edit Mode is active.", null,
                    new ConfigurationManagerAttributes
                    {
                        Order = 989,
                        IsAdvanced = false,
                        Browsable = false,
                        StandaloneBrowsable = true,
                        StandaloneMajorCategory = SettingsMajorCategoryId.General,
                        StandaloneSubcategoryId = "general",
                        StandaloneCategoryKey = "01. General",
                        StandaloneSubcategoryLabelKey = "settings.subcategory.general",
                        StandaloneSubcategoryLabel = "General",
                        StandaloneSubcategoryOrder = 10
                    }));
            ResetFeedElementLayoutAction = Config.Bind("05. Kill Feed Layout", "Reset Kill Feed Element Layout", false,
                new ConfigDescription("Reset all independent Kill Feed element offsets and scales to the default row layout.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawResetKillFeedElementLayoutButton, Order = 430, IsAdvanced = false, Browsable = false, StandaloneBrowsable = true }));

            FeedKillerIconOffsetX = Config.Bind("99. Internal", "Feed Killer Icon Offset X", 0f, new ConfigDescription("Kill Feed killer identity icon X offset.", new AcceptableValueRange<float>(-600f, 600f), HiddenUi()));
            FeedKillerIconOffsetY = Config.Bind("99. Internal", "Feed Killer Icon Offset Y", 0f, new ConfigDescription("Kill Feed killer identity icon Y offset.", new AcceptableValueRange<float>(-200f, 200f), HiddenUi()));
            FeedKillerIconScale = Config.Bind("99. Internal", "Feed Killer Icon Scale", 1.00f, new ConfigDescription("Kill Feed killer identity icon scale.", new AcceptableValueRange<float>(HudScaleLimits.KillFeedElementMin, HudScaleLimits.KillFeedElementMax), HiddenUi()));
            FeedKillerNameOffsetX = Config.Bind("99. Internal", "Feed Killer Name Offset X", 0f, new ConfigDescription("Kill Feed killer-name X offset.", new AcceptableValueRange<float>(-600f, 600f), HiddenUi()));
            FeedKillerNameOffsetY = Config.Bind("99. Internal", "Feed Killer Name Offset Y", 0f, new ConfigDescription("Kill Feed killer-name Y offset.", new AcceptableValueRange<float>(-200f, 200f), HiddenUi()));
            FeedKillerNameScale = Config.Bind("99. Internal", "Feed Killer Name Scale", 1.00f, new ConfigDescription("Kill Feed killer-name scale.", new AcceptableValueRange<float>(HudScaleLimits.KillFeedElementMin, HudScaleLimits.KillFeedElementMax), HiddenUi()));
            FeedWeaponOffsetX = Config.Bind("99. Internal", "Feed Weapon Offset X", 0f, new ConfigDescription("Kill Feed weapon-name X offset.", new AcceptableValueRange<float>(-600f, 600f), HiddenUi()));
            FeedWeaponOffsetY = Config.Bind("99. Internal", "Feed Weapon Offset Y", 0f, new ConfigDescription("Kill Feed weapon-name Y offset.", new AcceptableValueRange<float>(-200f, 200f), HiddenUi()));
            FeedWeaponScale = Config.Bind("99. Internal", "Feed Weapon Scale", 1.00f, new ConfigDescription("Kill Feed weapon-name scale.", new AcceptableValueRange<float>(HudScaleLimits.KillFeedElementMin, HudScaleLimits.KillFeedElementMax), HiddenUi()));
            FeedVictimIconOffsetX = Config.Bind("99. Internal", "Feed Victim Icon Offset X", 0f, new ConfigDescription("Kill Feed victim identity icon X offset.", new AcceptableValueRange<float>(-600f, 600f), HiddenUi()));
            FeedVictimIconOffsetY = Config.Bind("99. Internal", "Feed Victim Icon Offset Y", 0f, new ConfigDescription("Kill Feed victim identity icon Y offset.", new AcceptableValueRange<float>(-200f, 200f), HiddenUi()));
            FeedVictimIconScale = Config.Bind("99. Internal", "Feed Victim Icon Scale", 1.00f, new ConfigDescription("Kill Feed victim identity icon scale.", new AcceptableValueRange<float>(HudScaleLimits.KillFeedElementMin, HudScaleLimits.KillFeedElementMax), HiddenUi()));
            FeedVictimNameOffsetX = Config.Bind("99. Internal", "Feed Victim Name Offset X", 0f, new ConfigDescription("Kill Feed victim-name X offset.", new AcceptableValueRange<float>(-600f, 600f), HiddenUi()));
            FeedVictimNameOffsetY = Config.Bind("99. Internal", "Feed Victim Name Offset Y", 0f, new ConfigDescription("Kill Feed victim-name Y offset.", new AcceptableValueRange<float>(-200f, 200f), HiddenUi()));
            FeedVictimNameScale = Config.Bind("99. Internal", "Feed Victim Name Scale", 1.00f, new ConfigDescription("Kill Feed victim-name scale.", new AcceptableValueRange<float>(HudScaleLimits.KillFeedElementMin, HudScaleLimits.KillFeedElementMax), HiddenUi()));
            FeedDistanceOffsetX = Config.Bind("99. Internal", "Feed Distance Offset X", 0f, new ConfigDescription("Kill Feed distance X offset.", new AcceptableValueRange<float>(-600f, 600f), HiddenUi()));
            FeedDistanceOffsetY = Config.Bind("99. Internal", "Feed Distance Offset Y", 0f, new ConfigDescription("Kill Feed distance Y offset.", new AcceptableValueRange<float>(-200f, 200f), HiddenUi()));
            FeedDistanceScale = Config.Bind("99. Internal", "Feed Distance Scale", 1.00f, new ConfigDescription("Kill Feed distance scale.", new AcceptableValueRange<float>(HudScaleLimits.KillFeedElementMin, HudScaleLimits.KillFeedElementMax), HiddenUi()));
            FeedHeadshotOffsetX = Config.Bind("99. Internal", "Feed Headshot Offset X", 0f, new ConfigDescription("Kill Feed headshot marker X offset.", new AcceptableValueRange<float>(-600f, 600f), HiddenUi()));
            FeedHeadshotOffsetY = Config.Bind("99. Internal", "Feed Headshot Offset Y", 0f, new ConfigDescription("Kill Feed headshot marker Y offset.", new AcceptableValueRange<float>(-200f, 200f), HiddenUi()));
            FeedHeadshotScale = Config.Bind("99. Internal", "Feed Headshot Scale", 1.00f, new ConfigDescription("Kill Feed headshot marker scale.", new AcceptableValueRange<float>(HudScaleLimits.KillFeedElementMin, HudScaleLimits.KillFeedElementMax), HiddenUi()));

            UseKillFeedSafeArea = Config.Bind("06. Kill Feed Safe Area", "Use Safe Area", true,
                new ConfigDescription("Keep the anchored kill feed inside configurable screen-edge margins.", null, Ui(400)));
            SafeMarginTop = Config.Bind("06. Kill Feed Safe Area", "Safe Margin Top", 48f,
                new ConfigDescription("Top screen margin at 1080p.", new AcceptableValueRange<float>(0f, 300f), Ui(390)));
            SafeMarginBottom = Config.Bind("06. Kill Feed Safe Area", "Safe Margin Bottom", 32f,
                new ConfigDescription("Bottom screen margin at 1080p.", new AcceptableValueRange<float>(0f, 300f), Ui(380)));
            SafeMarginLeft = Config.Bind("06. Kill Feed Safe Area", "Safe Margin Left", 24f,
                new ConfigDescription("Left screen margin at 1080p.", new AcceptableValueRange<float>(0f, 300f), Ui(370)));
            SafeMarginRight = Config.Bind("06. Kill Feed Safe Area", "Safe Margin Right", 24f,
                new ConfigDescription("Right screen margin at 1080p.", new AcceptableValueRange<float>(0f, 300f), Ui(360)));

            FeedRowStackAnimation = Config.Bind("07. Kill Feed Animation", "Row Stack Animation", KillFeedRowStackAnimation.StackPush,
                new ConfigDescription("Choose how existing Kill Feed rows move when a new kill is inserted. Off disables row-stack motion without disabling text animations.", null, Ui(440)));
            FeedAnimationPreset = Config.Bind("07. Kill Feed Animation", "Animation Preset", KillFeedAnimationPreset.Slide,
                new ConfigDescription("Choose the Kill Feed animation preset. Presets are ordered from simple motion to typing, natural typing, word/caret effects, special text, and impact effects.", null, Ui(430)));
            FeedAnimationSpeed = Config.Bind("07. Kill Feed Animation", "Animation Speed", 1.00f,
                new ConfigDescription("Global speed multiplier for kill-feed entrance and text animations.", new AcceptableValueRange<float>(0.50f, 2.00f), Ui(420)));
            FeedTextCharacterInterval = Config.Bind("07. Kill Feed Animation", "Character Interval", 0.024f,
                new ConfigDescription("Base delay between animated characters. Long names automatically shorten this interval so the feed stays readable and fast.", new AcceptableValueRange<float>(0.008f, 0.080f), Ui(410)));
            FeedTextElementStagger = Config.Bind("07. Kill Feed Animation", "Element Stagger", 0.055f,
                new ConfigDescription("Delay in seconds between Killer, Weapon, Victim, Distance, and Headshot animation segments.", new AcceptableValueRange<float>(0.000f, 0.200f), Ui(400)));
            FeedTextSlideDistance = Config.Bind("07. Kill Feed Animation", "Text Slide Distance", 34f,
                new ConfigDescription("Horizontal travel distance used by Slide + Type, Keyboard Burst, and Projectile Type at 1080p.", new AcceptableValueRange<float>(0f, 140f), Ui(390)));
            VictimHighlight = Config.Bind("07. Kill Feed Animation", "Victim Highlight Style", VictimHighlightStyle.Pulse,
                new ConfigDescription("Victim emphasis: None, Pulse, Flash, Flicker, or BracketBlink. This is independent of the entrance animation preset.", null, Ui(380)));
            VictimPulseStrength = Config.Bind("07. Kill Feed Animation", "Victim Pulse Strength", 0.75f,
                new ConfigDescription("Strength of victim-name Pulse/Flicker/Flash effects. 0 disables intensity changes.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(370)));
            VictimPulseCount = Config.Bind("07. Kill Feed Animation", "Victim Pulse Count", 3,
                new ConfigDescription("Number of pulse cycles used by Pulse and BracketBlink.", new AcceptableValueRange<int>(1, 6), Ui(360)));
            VictimHighlightDuration = Config.Bind("07. Kill Feed Animation", "Victim Highlight Duration", 0.45f,
                new ConfigDescription("How long victim-name emphasis remains active after the entry appears.", new AcceptableValueRange<float>(0.15f, 1.20f), Ui(350)));
            VictimFlickerSpeed = Config.Bind("07. Kill Feed Animation", "Victim Flicker Speed", 14f,
                new ConfigDescription("Flicker changes per second for the Flicker highlight style.", new AcceptableValueRange<float>(4f, 30f), Ui(340)));

            ShowKillerName = Config.Bind("08. Kill Feed Elements", "Show Killer Name", true,
                new ConfigDescription("Show the killer name.", null, Ui(380)));
            ShowVictimName = Config.Bind("08. Kill Feed Elements", "Show Victim Name", true,
                new ConfigDescription("Show the victim name.", null, Ui(370)));
            ShowDistance = Config.Bind("08. Kill Feed Elements", "Show Distance", true,
                new ConfigDescription("Show kill distance in meters when available.", null, Ui(350)));
            ShowFeedHeadshotMarker = Config.Bind("08. Kill Feed Elements", "Show Headshot Marker", true,
                new ConfigDescription("Show the small red headshot marker only for headshot kills.", null, Ui(340)));
            ShowFactionIcon = Config.Bind("08. Kill Feed Elements", "Show Faction Icon", true,
                new ConfigDescription("Show the broad USEC / BEAR / SCAV identity mark beside killer and victim names. The mark is resolved from currently-loaded EFT assets; BOSS-class entries use the separate star icon instead.", null, Ui(290)));
            FactionIconColor = Config.Bind("08. Kill Feed Elements", "Faction Icon Color", Color.white,
                new ConfigDescription("Tint applied to USEC / BEAR / SCAV marks.", null, Ui(280)));
            FactionIconSize = Config.Bind("08. Kill Feed Elements", "Faction Icon Size", 18f,
                new ConfigDescription("USEC / BEAR / SCAV mark size in pixels at 1080p.", new AcceptableValueRange<float>(HudScaleLimits.FactionIconSizeMin, HudScaleLimits.FactionIconSizeMax), Ui(270)));
            FactionIconOpacity = Config.Bind("08. Kill Feed Elements", "Faction Icon Opacity", 0.95f,
                new ConfigDescription("Faction mark opacity before the global HUD opacity is applied.", new AcceptableValueRange<float>(0.10f, 1.00f), Ui(260)));
            ShowBossIcon = Config.Bind("08. Kill Feed Elements", "Show Boss Icon", true,
                new ConfigDescription("Show one common five-point star for all BOSS-class entries, including Black Division and boss guards/followers.", null, Ui(250)));
            BossIconColor = Config.Bind("08. Kill Feed Elements", "Boss Star Color", new Color(1.00f, 0.22f, 0.22f, 1.00f),
                new ConfigDescription("Tint applied to the BOSS star. The default is a restrained tactical red.", null, Ui(240)));
            BossIconOpacity = Config.Bind("08. Kill Feed Elements", "Boss Star Opacity", 1.00f,
                new ConfigDescription("BOSS star opacity before the global HUD opacity is applied.", new AcceptableValueRange<float>(0.10f, 1.00f), Ui(230)));
            BossIconGlow = Config.Bind("08. Kill Feed Elements", "Boss Star Glow", true,
                new ConfigDescription("Draw a subtle red glow behind the BOSS star.", null, Ui(220)));
            BossIconGlowStrength = Config.Bind("08. Kill Feed Elements", "Boss Star Glow Strength", 0.24f,
                new ConfigDescription("Glow intensity. Kept deliberately low so the star stays readable without becoming dazzling.", new AcceptableValueRange<float>(0.00f, 0.60f), Ui(210)));
            OwnKillLogoEnabled = Config.Bind("08. Kill Feed Elements", "Own Kill Logo Enabled", false,
                new ConfigDescription("Replace the killer identity icon with a custom logo only for kills made by the local player.", null, Ui(205)));
            OwnKillLogoPresetEntry = Config.Bind("08. Kill Feed Elements", "Own Kill Logo Preset", OwnKillLogoPreset.Diamond,
                new ConfigDescription("Choose a built-in local-kill logo or Custom Image to use a file from KillFeedLogos.", null, Ui(204)));
            OwnKillLogoFile = Config.Bind("08. Kill Feed Elements", "Own Kill Logo File", "own-kill-logo.png",
                new ConfigDescription("Image in BepInEx/plugins/ImpactCue-UI-MOD/KillFeedLogos. Supports PNG, JPG and JPEG; restart after adding a new file.", new AcceptableValueList<string>(OwnKillLogoManager.DiscoverFileOptions()), Ui(203)));
            OwnKillLogoOpacity = Config.Bind("08. Kill Feed Elements", "Own Kill Logo Opacity", 1.00f,
                new ConfigDescription("Opacity of the custom logo shown for local-player kills.", new AcceptableValueRange<float>(0.10f, 1.00f), Ui(202)));
            OwnKillLogoColor = Config.Bind("08. Kill Feed Elements", "Own Kill Logo Color", Color.white,
                new ConfigDescription("Tint applied to the custom local-kill logo. White preserves the original image colors.", null, Ui(201)));

            BindCustomFactionIconSettings();

            ShowWeaponIcon = Config.Bind("08.5 Weapon Icons", "Weapon Icon Enabled", true,
                new ConfigDescription("Show a white weapon silhouette beside the Kill Feed weapon name when ImpactCue has an icon for that EFT/SPT item.", null, Ui(600)));
            ShowWeaponName = Config.Bind("08.5 Weapon Icons", "Show Weapon Name", true,
                new ConfigDescription("Show or hide the weapon name beside the Kill Feed weapon icon. When disabled, a supported weapon icon can remain visible by itself.", null, Ui(595)));
            WeaponIconPlacementEntry = Config.Bind("08.5 Weapon Icons", "Placement", WeaponIconPlacement.BeforeWeaponName,
                new ConfigDescription("Place the weapon icon before or after the weapon name. If Show Weapon Name is disabled, the icon remains visible by itself.", null, Ui(590)));
            WeaponIconHeight = Config.Bind("08.5 Weapon Icons", "Height", 15f,
                new ConfigDescription("Weapon icon height in pixels at 1080p. Width follows the original silhouette aspect ratio.", new AcceptableValueRange<float>(HudScaleLimits.WeaponIconHeightMin, HudScaleLimits.WeaponIconHeightMax), Ui(580)));
            WeaponIconGap = Config.Bind("08.5 Weapon Icons", "Name Gap", 4f,
                new ConfigDescription("Spacing between the weapon icon and weapon name at 1080p.", new AcceptableValueRange<float>(0f, 20f), Ui(570)));
            WeaponIconOpacity = Config.Bind("08.5 Weapon Icons", "Opacity", 0.95f,
                new ConfigDescription("Weapon icon opacity before global HUD opacity is applied.", new AcceptableValueRange<float>(0.10f, 1.00f), Ui(560)));
            WeaponIconColor = Config.Bind("08.5 Weapon Icons", "Color", Color.white,
                new ConfigDescription("Tint applied to embedded weapon silhouettes. White preserves the intended monochrome UI style.", null, Ui(550)));

            FeedAnchorX = Config.Bind("09. HUD Position", "Custom Kill Feed X", 0.50f,
                new ConfigDescription("Kill Feed horizontal position slider. 0 = left, 1 = right. Moving this slider automatically switches Kill Feed Anchor to Custom.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(220, "Kill Feed Position X")));
            FeedAnchorY = Config.Bind("09. HUD Position", "Custom Kill Feed Y", 0.075f,
                new ConfigDescription("Kill Feed vertical position slider. 0 = top, 1 = bottom. Moving this slider automatically switches Kill Feed Anchor to Custom.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(210, "Kill Feed Position Y")));
            HitMarkerX = Config.Bind("09. HUD Position", "Hit Marker X", 0.50f,
                new ConfigDescription("Hit Marker horizontal position slider. 0 = left, 1 = right.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(200, "Hit Marker Position X")));
            HitMarkerY = Config.Bind("09. HUD Position", "Hit Marker Y", 0.50f,
                new ConfigDescription("Hit Marker vertical position slider. 0 = top, 1 = bottom.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(190, "Hit Marker Position Y")));
            DamageAnchorX = Config.Bind("09. HUD Position", "Floating Damage X", 0.50f,
                new ConfigDescription("Floating Damage horizontal origin slider. 0 = left, 1 = right.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(180, "Floating Damage Position X")));
            DamageAnchorY = Config.Bind("09. HUD Position", "Floating Damage Y", 0.528f,
                new ConfigDescription("Floating Damage vertical origin slider. 0 = top, 1 = bottom.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(170, "Floating Damage Position Y")));
            PlayerStatusHudX = Config.Bind("09. HUD Position", "Compact HUD X", 0.012f,
                new ConfigDescription("Compact HUD horizontal position slider. 0 = left, 1 = right. This is the same position used by drag editing.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(168, "Compact HUD Position X")));
            PlayerStatusHudY = Config.Bind("09. HUD Position", "Compact HUD Y", 0.882f,
                new ConfigDescription("Compact HUD vertical position slider. 0 = top, 1 = bottom. This is the same position used by drag editing.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(166, "Compact HUD Position Y")));
            RaidCompassX = Config.Bind("09. HUD Position", "Raid Compass X", 0.50f,
                new ConfigDescription("Raid Compass horizontal center-position slider. 0 = left, 1 = right. This is the same position used by drag editing.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(164, "Raid Compass Position X")));
            RaidCompassY = Config.Bind("09. HUD Position", "Raid Compass Y", 0.075f,
                new ConfigDescription("Raid Compass vertical position slider. 0 = top, 1 = bottom. This is the same position used by drag editing.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(162, "Raid Compass Position Y")));

            FeedAnchorX.SettingChanged += OnKillFeedAbsolutePositionChanged;
            FeedAnchorY.SettingChanged += OnKillFeedAbsolutePositionChanged;

            HudCenterSnap = Config.Bind("09. HUD Position", "Center Snap", true,
                new ConfigDescription("Snap dragged HUD elements to horizontal/vertical screen center when close.", null, Ui(160, true)));
            HudSnapDistance = Config.Bind("09. HUD Position", "Center Snap Distance", 14f,
                new ConfigDescription("Screen-pixel distance used by center snapping at 1080p.", new AcceptableValueRange<float>(0f, 100f), Ui(150, true)));
            HudSafeAreaSnap = Config.Bind("09. HUD Position", "Safe Area Snap", true,
                new ConfigDescription("While dragging Kill Feed, snap it to the configured safe-area edges when close.", null, Ui(140, true)));
            HudEditorCenterCrosshair = Config.Bind("09. HUD Position", "Editor Center Crosshair", true,
                new ConfigDescription("Show a small screen-center alignment crosshair only while HUD Position Edit Mode is active.", null, Ui(139, true)));
            HudEditorGrid = Config.Bind("09. HUD Position", "Editor Grid", true,
                new ConfigDescription("Show a subtle center-anchored alignment grid only while HUD Position Edit Mode is active.", null, Ui(138, true)));
            HudEditorGridSpacing = Config.Bind("09. HUD Position", "Editor Grid Spacing", 64f,
                new ConfigDescription("Grid-line spacing at 1080p while HUD Position Edit Mode is active.", new AcceptableValueRange<float>(24f, 256f), Ui(137, true)));
            HudEditorGuideLines = Config.Bind("09. HUD Position", "Editor Guide Lines", true,
                new ConfigDescription("While dragging a HUD element, show alignment guides through its edges and center.", null, Ui(136, true)));
            ResetKillFeedPositionAction = Config.Bind("09. HUD Position", "Reset Kill Feed Position", false,
                new ConfigDescription("Reset only Kill Feed position/anchor.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawResetKillFeedPositionButton, Order = 130, IsAdvanced = true }));
            ResetHitMarkerPositionAction = Config.Bind("09. HUD Position", "Reset Hit Marker Position", false,
                new ConfigDescription("Reset only Hit Marker position.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawResetHitMarkerPositionButton, Order = 120, IsAdvanced = true }));
            ResetDamagePositionAction = Config.Bind("09. HUD Position", "Reset Floating Damage Position", false,
                new ConfigDescription("Reset only Floating Damage position.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawResetDamagePositionButton, Order = 110, IsAdvanced = true }));
            ResetPlayerStatusPositionAction = Config.Bind("09. HUD Position", "Reset Compact HUD Position", false,
                new ConfigDescription("Reset only Compact HUD position.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawResetPlayerStatusPositionButton, Order = 108, IsAdvanced = true }));
            ResetRaidCompassPositionAction = Config.Bind("09. HUD Position", "Reset Raid Compass Position", false,
                new ConfigDescription("Reset only Raid Compass position.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawResetRaidCompassPositionButton, Order = 104, IsAdvanced = true }));
            ResetHudPositionsAction = Config.Bind("09. HUD Position", "Reset All HUD Positions", false,
                new ConfigDescription("Reset all ImpactCue HUD positions to their defaults.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawResetHudPositionsButton, Order = 100, IsAdvanced = true }));

            MaxActiveDamageNumbers = Config.Bind("10. Advanced", "Maximum Damage Numbers", 24,
                new ConfigDescription("Maximum floating damage entries kept at once.", new AcceptableValueRange<int>(4, 64), Ui(100, true)));
            UiAnimationFpsIndependent = Config.Bind("10. Advanced", "UI Animation FPS Independent", true,
                new ConfigDescription("Use unscaled real-time for HUD animation so game time-scale changes do not distort animation timing.", null, Ui(90, true)));
            DeveloperToolsEnabled = Config.Bind("10. Advanced", "Developer Tools", false,
                new ConfigDescription("Show ImpactCue developer diagnostics. Keep disabled during normal gameplay.", null, Ui(85, true)));
            DebugLogging = Config.Bind("10. Advanced", "Debug Logging", false,
                new ConfigDescription("Enable extra ImpactCue diagnostic logging.", null,
                    new ConfigurationManagerAttributes { Order = 80, IsAdvanced = true, Browsable = false }));
            DumpRuntimeAuditAction = Config.Bind("10. Advanced", "Dump Runtime Audit", false,
                new ConfigDescription(
                    "Write the current SPT/EFT ExfiltrationController, field/property/method list, and detected Transit records to ImpactCue-Runtime-Audit.txt.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawRuntimeAuditButton,
                        Order = 70,
                        IsAdvanced = true,
                        Browsable = false
                    }));

            if (DeveloperToolsEnabled != null)
                DeveloperToolsEnabled.SettingChanged += OnDeveloperToolsChanged;
            UpdateDeveloperToolsSettingVisibility(false);

            var hitSoundPresets = KillSoundManager.DiscoverSoundOptions();

            HitSoundEnabled = Config.Bind("11. Hit Sound", "Hit Sound Enabled", true,
                new ConfigDescription("Play hit-confirm sounds for your bullet hits. Flesh, armor, and head impacts can use different presets.", null, Ui(760)));
            HitSoundMasterVolume = Config.Bind("11. Hit Sound", "Master Volume", 0.65f,
                new ConfigDescription("Overall volume multiplier applied to every hit-sound category.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(750)));

            HitSoundBodyEnabled = Config.Bind("11. Hit Sound", "Body Hit Sound Enabled", true,
                new ConfigDescription("Play the Flesh Hit preset for non-lethal bullet hits that do not contact armor and are not head hits.", null, Ui(740)));
            HitSoundBodyPresetEntry = Config.Bind("11. Hit Sound", "Body Hit Preset", "Bright Pop",
                new ConfigDescription("Built-in preset or Custom WAV / MP3 / OGG used for flesh hits.",
                    new AcceptableValueList<string>(hitSoundPresets), Ui(730)));
            HitSoundBodyVolume = Config.Bind("11. Hit Sound", "Body Hit Volume", 0.52f,
                new ConfigDescription("Volume for flesh-hit sounds before Master Volume is applied.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(720)));
            HitSoundBodyPitchOffset = Config.Bind("11. Hit Sound", "Flesh Hit Pitch Offset", 0.00f,
                new ConfigDescription("Pitch adjustment applied only to Flesh Hit sounds.", new AcceptableValueRange<float>(-0.30f, 0.30f), Ui(710)));

            HitSoundArmorEnabled = Config.Bind("11. Hit Sound", "Armor Hit Sound Enabled", true,
                new ConfigDescription("Use a dedicated sound whenever the projectile contacts and damages armor. Armor takes priority over Head/Flesh for that impact.", null, Ui(700)));
            BreakSound = Config.Bind("11. Hit Sound", "Armor Break Sound", false,
                new ConfigDescription("Play a separate hit sound when your shot reduces armor durability to zero.", null, Ui(689)));
            BreakPreset = Config.Bind("11. Hit Sound", "Armor Break Preset", "Sharp Confirm",
                new ConfigDescription("Uses the armor hit volume and pitch.", new AcceptableValueList<string>(hitSoundPresets), Ui(688)));
            HitSoundArmorPresetEntry = Config.Bind("11. Hit Sound", "Armor Hit Preset", "Pulse Strike",
                new ConfigDescription("Built-in preset or Custom WAV / MP3 / OGG used for armor-contact hits.",
                    new AcceptableValueList<string>(hitSoundPresets), Ui(690)));
            HitSoundArmorVolume = Config.Bind("11. Hit Sound", "Armor Hit Volume", 0.64f,
                new ConfigDescription("Volume for armor-hit sounds before Master Volume is applied.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(680)));
            HitSoundArmorPitchOffset = Config.Bind("11. Hit Sound", "Armor Hit Pitch Offset", -0.08f,
                new ConfigDescription("Pitch adjustment applied only to Armor Hit sounds.", new AcceptableValueRange<float>(-0.30f, 0.30f), Ui(670)));

            HitSoundHeadEnabled = Config.Bind("11. Hit Sound", "Head Hit Sound Enabled", true,
                new ConfigDescription("Use a separate sound for non-lethal unarmored head hits. Armor-contacting head hits use Armor Hit instead.", null, Ui(660)));
            HitSoundHeadPresetEntry = Config.Bind("11. Hit Sound", "Head Hit Preset", "Sharp Confirm",
                new ConfigDescription("Built-in preset or Custom WAV / MP3 / OGG used for unarmored head hits.",
                    new AcceptableValueList<string>(hitSoundPresets), Ui(650)));
            HitSoundHeadVolume = Config.Bind("11. Hit Sound", "Head Hit Volume", 0.72f,
                new ConfigDescription("Volume for head-hit sounds before Master Volume is applied.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(640)));

            HitSoundPitch = Config.Bind("11. Hit Sound", "Base Pitch", 1.00f,
                new ConfigDescription("Global playback pitch applied to Flesh, Armor, and Head hit sounds.", new AcceptableValueRange<float>(0.60f, 1.50f), Ui(620)));
            HitSoundPitchVariation = Config.Bind("11. Hit Sound", "Random Pitch Variation", 0.015f,
                new ConfigDescription("Small random pitch variation per hit so repeated impacts sound less mechanical.", new AcceptableValueRange<float>(0.00f, 0.15f), Ui(610)));
            HitSoundHeadPitchOffset = Config.Bind("11. Hit Sound", "Head Hit Pitch Offset", 0.10f,
                new ConfigDescription("Pitch adjustment applied only to Head Hit sounds.", new AcceptableValueRange<float>(-0.30f, 0.30f), Ui(630)));
            HitSoundStereoPan = Config.Bind("11. Hit Sound", "Stereo Pan", 0.00f,
                new ConfigDescription("-1 = left, 0 = center, +1 = right.", new AcceptableValueRange<float>(-1.00f, 1.00f), Ui(590)));
            HitSoundDelay = Config.Bind("11. Hit Sound", "Playback Delay", 0.00f,
                new ConfigDescription("Delay between the registered hit and the hit-confirm sound, in seconds.", new AcceptableValueRange<float>(0.00f, 0.30f), Ui(580)));
            HitSoundMinInterval = Config.Bind("11. Hit Sound", "Minimum Interval", 0.025f,
                new ConfigDescription("Minimum time between hit sounds. Prevents harsh stacking during shotgun/full-auto hits.", new AcceptableValueRange<float>(0.00f, 0.25f), Ui(570)));
            HitSoundMuteScoped = Config.Bind("11. Hit Sound", "Mute While Scoped", false,
                new ConfigDescription("Suppress hit sounds while aiming/scoped.", null, Ui(560)));

            PreviewBodyHitSoundAction = Config.Bind("11. Hit Sound", "Preview Body Hit Sound", false,
                new ConfigDescription("Play the selected Flesh Hit preset with the current volume/pitch settings.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawPreviewFleshHitSoundButton, Order = 725, IsAdvanced = false, StandaloneBrowsable = false }));
            PreviewArmorHitSoundAction = Config.Bind("11. Hit Sound", "Preview Armor Hit Sound", false,
                new ConfigDescription("Play the selected Armor Hit preset with the current volume/pitch settings.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawPreviewArmorHitSoundButton, Order = 685, IsAdvanced = false, StandaloneBrowsable = false }));
            PreviewHeadHitSoundAction = Config.Bind("11. Hit Sound", "Preview Head Hit Sound", false,
                new ConfigDescription("Play the selected Head Hit preset with the current volume/pitch settings.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawPreviewHeadHitSoundButton, Order = 645, IsAdvanced = false, StandaloneBrowsable = false }));
            StopHitSoundPreviewAction = Config.Bind("11. Hit Sound", "Stop Hit Sound Preview", false,
                new ConfigDescription("Stop the currently playing hit-sound sample.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawStopHitSoundPreviewButton, Order = 555, IsAdvanced = false }));

            var killSoundPresets = KillSoundManager.DiscoverSoundOptions();

            KillSoundEnabled = Config.Bind("11. Kill Sound", "Kill Sound Enabled", true,
                new ConfigDescription("Play an ImpactCue kill-confirm sound for your kills. Normal, headshot, and BOSS kills can each use an independent preset.", null, Ui(600)));
            KillSoundMasterVolume = Config.Bind("11. Kill Sound", "Master Volume", 0.75f,
                new ConfigDescription("Overall volume multiplier applied to every kill-sound category.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(590)));

            KillSoundNormalPresetEntry = Config.Bind("11. Kill Sound", "Normal Kill Preset", "Heavy Confirm",
                new ConfigDescription("Built-in preset or Custom WAV / MP3 / OGG used for a normal non-headshot, non-BOSS kill.",
                    new AcceptableValueList<string>(killSoundPresets), Ui(580)));
            KillSoundKillVolume = Config.Bind("11. Kill Sound", "Normal Kill Volume", 0.78f,
                new ConfigDescription("Volume for normal kills before Master Volume is applied.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(570)));

            KillSoundHeadshotEnabled = Config.Bind("11. Kill Sound", "Headshot Kill Sound Enabled", true,
                new ConfigDescription("Use the dedicated headshot preset when the lethal hit is a headshot. If disabled, the Normal Kill preset is used instead.", null, Ui(560)));
            KillSoundHeadshotPresetEntry = Config.Bind("11. Kill Sound", "Headshot Kill Preset", "Sharp Confirm",
                new ConfigDescription("Built-in preset or Custom WAV / MP3 / OGG used when a headshot kills the target.",
                    new AcceptableValueList<string>(killSoundPresets), Ui(550)));
            KillSoundHeadshotVolume = Config.Bind("11. Kill Sound", "Headshot Kill Volume", 0.92f,
                new ConfigDescription("Volume for headshot kills before Master Volume is applied.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(540)));

            KillSoundBossEnabled = Config.Bind("11. Kill Sound", "Boss Kill Sound Enabled", true,
                new ConfigDescription("Use the dedicated BOSS preset for BOSS-class, boss guard/follower, and Black Division kills. BOSS takes priority over Headshot when both apply.", null, Ui(530)));
            KillSoundBossPresetEntry = Config.Bind("11. Kill Sound", "Boss Kill Preset", "Heavy Confirm",
                new ConfigDescription("Built-in preset or Custom WAV / MP3 / OGG used for BOSS/Black Division kills.",
                    new AcceptableValueList<string>(killSoundPresets), Ui(520)));
            KillSoundBossVolume = Config.Bind("11. Kill Sound", "Boss Kill Volume", 1.00f,
                new ConfigDescription("Volume for BOSS/Black Division kills before Master Volume is applied.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(510)));

            KillSoundPitch = Config.Bind("11. Kill Sound", "Base Pitch", 1.00f,
                new ConfigDescription("Global playback pitch applied to all three kill-sound categories.", new AcceptableValueRange<float>(0.60f, 1.50f), Ui(500)));
            KillSoundPitchVariation = Config.Bind("11. Kill Sound", "Random Pitch Variation", 0.025f,
                new ConfigDescription("Small random pitch variation per kill so repeated kills sound less mechanical.", new AcceptableValueRange<float>(0.00f, 0.15f), Ui(490)));
            KillSoundHeadshotPitchOffset = Config.Bind("11. Kill Sound", "Headshot Pitch Offset", 0.08f,
                new ConfigDescription("Optional pitch adjustment added only to headshot-kill sounds. Use 0 to hear the selected preset unchanged.", new AcceptableValueRange<float>(-0.30f, 0.30f), Ui(480)));
            KillSoundBossPitchOffset = Config.Bind("11. Kill Sound", "Boss Pitch Offset", -0.08f,
                new ConfigDescription("Optional pitch adjustment added only to BOSS-kill sounds. Use 0 to hear the selected preset unchanged.", new AcceptableValueRange<float>(-0.30f, 0.30f), Ui(470)));
            KillSoundStereoPan = Config.Bind("11. Kill Sound", "Stereo Pan", 0.00f,
                new ConfigDescription("-1 = left, 0 = center, +1 = right.", new AcceptableValueRange<float>(-1.00f, 1.00f), Ui(460)));
            KillSoundDelay = Config.Bind("11. Kill Sound", "Playback Delay", 0.00f,
                new ConfigDescription("Delay between kill confirmation and sound playback, in seconds.", new AcceptableValueRange<float>(0.00f, 0.50f), Ui(450)));
            KillSoundMinInterval = Config.Bind("11. Kill Sound", "Minimum Interval", 0.035f,
                new ConfigDescription("Minimum time between kill sounds. Helps prevent harsh stacking during rapid multi-kills.", new AcceptableValueRange<float>(0.00f, 0.50f), Ui(440)));
            KillSoundMuteScoped = Config.Bind("11. Kill Sound", "Mute While Scoped", false,
                new ConfigDescription("Suppress kill sounds when the lethal shot was fired while aiming/scoped.", null, Ui(430)));
            PreviewNormalKillSoundAction = Config.Bind("11. Kill Sound", "Preview Normal Sound", false,
                new ConfigDescription("Immediately play the currently selected Normal Kill preset using the current Master/Normal volume and pitch settings. Works even when Kill Sound Enabled is OFF.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawPreviewNormalKillSoundButton, Order = 565, IsAdvanced = false, StandaloneBrowsable = false }));
            PreviewHeadshotKillSoundAction = Config.Bind("11. Kill Sound", "Preview Headshot Sound", false,
                new ConfigDescription("Immediately play the currently selected Headshot Kill preset using the current Master/Headshot volume and pitch settings. Works even when Headshot Kill Sound is OFF.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawPreviewHeadshotKillSoundButton, Order = 535, IsAdvanced = false, StandaloneBrowsable = false }));
            PreviewBossKillSoundAction = Config.Bind("11. Kill Sound", "Preview Boss Sound", false,
                new ConfigDescription("Immediately play the currently selected BOSS Kill preset using the current Master/BOSS volume and pitch settings. Works even when Boss Kill Sound is OFF.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawPreviewBossKillSoundButton, Order = 505, IsAdvanced = false, StandaloneBrowsable = false }));
            StopKillSoundPreviewAction = Config.Bind("11. Kill Sound", "Stop Sound Preview", false,
                new ConfigDescription("Stop the currently playing kill-sound sample.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawStopKillSoundPreviewButton, Order = 495, IsAdvanced = false }));

            KillEffectEnabled = Config.Bind("12. Kill Effect", "Kill Effect Enabled", true,
                new ConfigDescription("Show a short center-screen kill-confirm effect for your kills.", null, Ui(500)));
            KillEffectPresetEntry = Config.Bind("12. Kill Effect", "Effect Preset", KillEffectPreset.CleanPulse,
                new ConfigDescription("Visual preset: CleanPulse, CrossSnap, RadialBurst, DiamondBurst, or StarBurst.", null, Ui(490)));
            KillEffectDuration = Config.Bind("12. Kill Effect", "Duration", 0.34f,
                new ConfigDescription("Kill-effect lifetime in seconds.", new AcceptableValueRange<float>(0.12f, 1.20f), Ui(480)));
            KillEffectSize = Config.Bind("12. Kill Effect", "Size", 1.00f,
                new ConfigDescription("Kill-effect size multiplier.", new AcceptableValueRange<float>(0.50f, 2.00f), Ui(470)));
            KillEffectOpacity = Config.Bind("12. Kill Effect", "Opacity", 0.90f,
                new ConfigDescription("Kill-effect opacity before global HUD opacity is applied.", new AcceptableValueRange<float>(0.10f, 1.00f), Ui(460)));
            KillEffectUsePresetColor = Config.Bind("12. Kill Effect", "Use Preset Color", true,
                new ConfigDescription("Use a tuned color for the selected effect preset. Disable to use Custom Color.", null, Ui(450)));
            KillEffectColor = Config.Bind("12. Kill Effect", "Custom Color", Color.white,
                new ConfigDescription("Custom effect color used when Use Preset Color is disabled.", null, Ui(440)));
            KillEffectGlow = Config.Bind("12. Kill Effect", "Glow Enabled", true,
                new ConfigDescription("Draw a soft glow behind the main kill effect.", null, Ui(430)));
            KillEffectGlowStrength = Config.Bind("12. Kill Effect", "Glow Strength", 0.20f,
                new ConfigDescription("Glow intensity. Kept restrained by default.", new AcceptableValueRange<float>(0.00f, 0.60f), Ui(420)));
            KillEffectScreenFlash = Config.Bind("12. Kill Effect", "Screen Flash Enabled", false,
                new ConfigDescription("Add a very brief full-screen color flash on kill.", null, Ui(410)));
            KillEffectScreenFlashStrength = Config.Bind("12. Kill Effect", "Screen Flash Strength", 0.055f,
                new ConfigDescription("Maximum screen-flash opacity. Keep this low for comfort.", new AcceptableValueRange<float>(0.00f, 0.20f), Ui(400)));
            KillEffectHeadshotAccent = Config.Bind("12. Kill Effect", "Headshot Accent", true,
                new ConfigDescription("Make headshot kill effects slightly sharper and brighter.", null, Ui(390)));
            KillEffectBossAccent = Config.Bind("12. Kill Effect", "Boss Accent", true,
                new ConfigDescription("Use a restrained red accent and stronger pulse for BOSS-class and Black Division kills.", null, Ui(380)));
            KillEffectShowWhileScoped = Config.Bind("12. Kill Effect", "Show While Scoped", true,
                new ConfigDescription("Show the kill effect when the lethal shot was fired while aiming/scoped.", null, Ui(370)));
            KillEffectFollowHitMarker = Config.Bind("12. Kill Effect", "Follow Hit Marker Position", true,
                new ConfigDescription("Place the effect at the configured Hit Marker position. Disable for a separate custom position.", null, Ui(360)));
            KillEffectX = Config.Bind("12. Kill Effect", "Custom X", 0.50f,
                new ConfigDescription("Kill Effect horizontal position slider used when Follow Hit Marker Position is disabled.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(350, "Kill Effect Position X")));
            KillEffectY = Config.Bind("12. Kill Effect", "Custom Y", 0.50f,
                new ConfigDescription("Kill Effect vertical position slider used when Follow Hit Marker Position is disabled.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(340, "Kill Effect Position Y")));
            PreviewKillEffectAction = Config.Bind("12. Kill Effect", "Preview Kill Effect", false,
                new ConfigDescription("Preview the selected kill effect at its configured position.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawPreviewKillEffectButton, Order = 330, IsAdvanced = true, StandaloneBrowsable = false }));

            PlayerStatusHudEnabled = Config.Bind("13. Compact HUD", "Compact HUD Enabled", true,
                new ConfigDescription("Show health, energy, hydration, weight, grenade count, and current weapon ammunition in one compact HUD.", null, Ui(800)));
            PlayerStatusHudPreset = Config.Bind("13. Compact HUD", "Preset", CompactHudPreset.Default,
                new ConfigDescription("Choose the Compact HUD layout preset. Tactical Glass uses a lightweight information cluster. Combat Strip uses a weapon-focused horizontal layout with the live weapon icon, ammunition, fire mode, and grenades.", null, Ui(795)));
            PlayerStatusHudScale = Config.Bind("13. Compact HUD", "Scale", 1.10f,
                new ConfigDescription("Compact HUD size multiplier.", new AcceptableValueRange<float>(HudScaleLimits.TacticalOverallMin, HudScaleLimits.TacticalOverallMax), Ui(790)));
            PlayerStatusHudOpacity = Config.Bind("13. Compact HUD", "Opacity", 0.95f,
                new ConfigDescription("Compact HUD opacity before global HUD opacity.", new AcceptableValueRange<float>(0.20f, 1.00f), Ui(780)));
            StatusIndependentElementLayout = Config.Bind("13. Compact HUD", "Independent Element Layout", false,
                new ConfigDescription("Allow each Compact HUD element in every preset to be moved and scaled independently in HUD Edit Mode. Drag an element to move it; use the mouse wheel over it to resize it.", null,
                    new ConfigurationManagerAttributes
                    {
                        Order = 988,
                        IsAdvanced = false,
                        Browsable = false,
                        StandaloneBrowsable = true,
                        StandaloneMajorCategory = SettingsMajorCategoryId.General,
                        StandaloneSubcategoryId = "general",
                        StandaloneCategoryKey = "01. General",
                        StandaloneSubcategoryLabelKey = "settings.subcategory.general",
                        StandaloneSubcategoryLabel = "General",
                        StandaloneSubcategoryOrder = 10
                    }));
            ResetStatusElementLayoutAction = Config.Bind("13. Compact HUD", "Reset Individual Element Layout", false,
                new ConfigDescription("Reset all independent Tactical HUD element positions and sizes to their defaults.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawResetStatusElementLayoutButton, Order = 778, IsAdvanced = false, Browsable = false, StandaloneBrowsable = true }));

            StatusHealthX = Config.Bind("99. Internal", "Status Health X", 0.0441f, new ConfigDescription("Independent health element X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusHealthY = Config.Bind("99. Internal", "Status Health Y", 0.9085f, new ConfigDescription("Independent health element Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusHealthScale = Config.Bind("99. Internal", "Status Health Scale", 1.00f, new ConfigDescription("Independent health element scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusHealthBarX = Config.Bind("99. Internal", "Status Health Bar X", 0.0441f, new ConfigDescription("Independent health bar X.", new AcceptableValueRange<float>(0f, 1f), HealthHudUi(760, "Health Bar X")));
            StatusHealthBarY = Config.Bind("99. Internal", "Status Health Bar Y", 0.9085f, new ConfigDescription("Independent health bar Y.", new AcceptableValueRange<float>(0f, 1f), HealthHudUi(759, "Health Bar Y")));
            StatusHealthBarScale = Config.Bind("99. Internal", "Status Health Bar Scale", 1.00f, new ConfigDescription("Independent health bar scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HealthHudUi(758, "Health Bar Scale")));
            StatusHealthValueX = Config.Bind("99. Internal", "Status Health Value X", 0.1217f, new ConfigDescription("Independent health value X.", new AcceptableValueRange<float>(0f, 1f), HealthHudUi(750, "Health Value X")));
            StatusHealthValueY = Config.Bind("99. Internal", "Status Health Value Y", 0.9170f, new ConfigDescription("Independent health value Y.", new AcceptableValueRange<float>(0f, 1f), HealthHudUi(749, "Health Value Y")));
            StatusHealthValueScale = Config.Bind("99. Internal", "Status Health Value Scale", 1.00f, new ConfigDescription("Independent health value scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HealthHudUi(748, "Health Value Scale")));
            StatusEnergyX = Config.Bind("99. Internal", "Status Energy X", 0.0447f, new ConfigDescription("Independent energy element X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusEnergyY = Config.Bind("99. Internal", "Status Energy Y", 0.9187f, new ConfigDescription("Independent energy element Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusEnergyScale = Config.Bind("99. Internal", "Status Energy Scale", 1.00f, new ConfigDescription("Independent energy element scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusHydrationX = Config.Bind("99. Internal", "Status Hydration X", 0.0871f, new ConfigDescription("Independent hydration element X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusHydrationY = Config.Bind("99. Internal", "Status Hydration Y", 0.9187f, new ConfigDescription("Independent hydration element Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusHydrationScale = Config.Bind("99. Internal", "Status Hydration Scale", 1.00f, new ConfigDescription("Independent hydration element scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusWeightX = Config.Bind("99. Internal", "Status Weight X", 0.0120f, new ConfigDescription("Independent weight element X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusWeightY = Config.Bind("99. Internal", "Status Weight Y", 0.9054f, new ConfigDescription("Independent weight element Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusWeightScale = Config.Bind("99. Internal", "Status Weight Scale", 1.00f, new ConfigDescription("Independent weight element scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusAmmoX = Config.Bind("99. Internal", "Status Ammo X", 0.0447f, new ConfigDescription("Independent ammo element X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusAmmoY = Config.Bind("99. Internal", "Status Ammo Y", 0.9441f, new ConfigDescription("Independent ammo element Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusAmmoScale = Config.Bind("99. Internal", "Status Ammo Scale", 1.00f, new ConfigDescription("Independent ammo element scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusAmmoCountX = Config.Bind("99. Internal", "Status Ammo Count X", 0.0447f, new ConfigDescription("Independent ammo count X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusAmmoCountY = Config.Bind("99. Internal", "Status Ammo Count Y", 0.9441f, new ConfigDescription("Independent ammo count Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusAmmoCountScale = Config.Bind("99. Internal", "Status Ammo Count Scale", 1.00f, new ConfigDescription("Independent ammo count scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusAmmoTypeX = Config.Bind("99. Internal", "Status Ammo Type X", 0.1088f, new ConfigDescription("Independent ammo type X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusAmmoTypeY = Config.Bind("99. Internal", "Status Ammo Type Y", 0.9441f, new ConfigDescription("Independent ammo type Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusAmmoTypeScale = Config.Bind("99. Internal", "Status Ammo Type Scale", 1.00f, new ConfigDescription("Independent ammo type scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusFireModeX = Config.Bind("99. Internal", "Status Fire Mode X", 0.0968f, new ConfigDescription("Independent fire-mode element X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusFireModeY = Config.Bind("99. Internal", "Status Fire Mode Y", 0.9441f, new ConfigDescription("Independent fire-mode element Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusFireModeScale = Config.Bind("99. Internal", "Status Fire Mode Scale", 1.00f, new ConfigDescription("Independent fire-mode element scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusGrenadeX = Config.Bind("99. Internal", "Status Grenade X", 0.1896f, new ConfigDescription("Independent grenade element X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusGrenadeY = Config.Bind("99. Internal", "Status Grenade Y", 0.9034f, new ConfigDescription("Independent grenade element Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusGrenadeScale = Config.Bind("99. Internal", "Status Grenade Scale", 1.00f, new ConfigDescription("Independent grenade element scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusWeaponNameX = Config.Bind("99. Internal", "Status Weapon Name X", 0.0441f, new ConfigDescription("Independent weapon-name element X.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusWeaponNameY = Config.Bind("99. Internal", "Status Weapon Name Y", 0.8810f, new ConfigDescription("Independent weapon-name element Y.", new AcceptableValueRange<float>(0f, 1f), HiddenUi()));
            StatusWeaponNameScale = Config.Bind("99. Internal", "Status Weapon Name Scale", 1.00f, new ConfigDescription("Independent weapon-name element scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), HiddenUi()));
            StatusHoldBreathX = Config.Bind("99. Internal", "Status Hold Breath X", 0.2020f, new ConfigDescription("Independent hold-breath bar X.", new AcceptableValueRange<float>(0f, 1f), BreathBarUi(740)));
            StatusHoldBreathY = Config.Bind("99. Internal", "Status Hold Breath Y", 0.8830f, new ConfigDescription("Independent hold-breath bar Y.", new AcceptableValueRange<float>(0f, 1f), BreathBarUi(739)));
            StatusHoldBreathScale = Config.Bind("99. Internal", "Status Hold Breath Scale", 1.00f, new ConfigDescription("Independent hold-breath bar scale.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), BreathBarUi(738)));
            StatusHoldBreathOpacity = Config.Bind("99. Internal", "Status Hold Breath Opacity", 1.00f, new ConfigDescription("Independent hold-breath bar opacity.", new AcceptableValueRange<float>(0f, 1f), BreathBarUi(737)));

            StatusShowHealth = Config.Bind("13. Compact HUD", "Show Health", true,
                new ConfigDescription("Master switch for the entire Health HUD.", null, HealthHudUi(800)));
            StatusShowHealthBar = Config.Bind("13. Compact HUD", "Show Health Bar", true,
                new ConfigDescription("Show the health bar in the Health HUD.", null, HealthHudUi(797)));
            StatusShowHealthIcon = Config.Bind("13. Compact HUD", "Show Health Logo", true,
                new ConfigDescription("Show the health logo/icon in the Health HUD.", null, HealthHudUi(795)));
            StatusShowHealthValue = Config.Bind("13. Compact HUD", "Show Health Value", true,
                new ConfigDescription("Show the current numeric health value in the Health HUD.", null, HealthHudUi(772)));
            StatusHealthOnlyWhenReduced = Config.Bind("13. Compact HUD", "Show Only When Health Is Reduced", false,
                new ConfigDescription("When enabled, hide the Health HUD at full health and show it while current health is below maximum, including during healing.", null, HealthHudUi(774)));
            StatusShowEnergy = Config.Bind("13. Compact HUD", "Show Energy", true,
                new ConfigDescription("Show the energy icon and current energy value.", null, Ui(770)));
            StatusShowHydration = Config.Bind("13. Compact HUD", "Show Hydration", true,
                new ConfigDescription("Show the hydration icon and current hydration value.", null, Ui(765)));
            StatusShowWeight = Config.Bind("13. Compact HUD", "Show Weight", true,
                new ConfigDescription("Show a larger weight icon with current carried weight below it.", null, Ui(760)));
            StatusShowAmmo = Config.Bind("13. Compact HUD", "Show Ammo", true,
                new ConfigDescription("Show the current magazine ammunition and magazine-capacity block.", null, Ui(755)));
            AmmoCounterMode = Config.Bind("13. Compact HUD", "Ammo Counter Mode", "Magazine Capacity",
                new ConfigDescription("Choose Magazine Capacity (30/30) or Carried Ammo (30/100). Carried Ammo counts spare rounds of the current weapon caliber in your inventory, including rounds in spare magazines but excluding the equipped magazine. Ammunition types of the same caliber are combined.",
                    new AcceptableValueList<string>("Magazine Capacity", "Carried Ammo"), Ui(755)));
            StatusLowAmmoWarningEnabled = Config.Bind("13. Compact HUD", "Low Ammo Warning", false,
                new ConfigDescription("Turn the Tactical HUD ammo count red when remaining magazine ammunition falls below the configured percentage.", null, Ui(754)));
            StatusLowAmmoWarningThresholdPercent = Config.Bind("13. Compact HUD", "Low Ammo Threshold (%)", 25f,
                new ConfigDescription("Magazine percentage below which the ammo count turns red and the warning sound can play.", new AcceptableValueRange<float>(1f, 100f), Ui(753)));
            StatusLowAmmoWarningSoundEnabled = Config.Bind("13. Compact HUD", "Low Ammo Warning Sound", true,
                new ConfigDescription("Play a short warning sound for every round fired while ammo is below the threshold.", null, Ui(752)));
            StatusLowAmmoWarningVolume = Config.Bind("13. Compact HUD", "Low Ammo Warning Volume", 0.65f,
                new ConfigDescription("Volume of the low-ammo warning sound.", new AcceptableValueRange<float>(0f, 1f), Ui(751)));
            StatusShowFireMode = Config.Bind("13. Compact HUD", "Show Fire Mode", true,
                new ConfigDescription("Show the single-fire/full-auto bullet icon for the selected fire mode.", null, Ui(750)));
            StatusShowGrenade = Config.Bind("13. Compact HUD", "Show Grenade", true,
                new ConfigDescription("Show the grenade tile, grenade count, and held grenade type.", null, Ui(745)));
            StatusShowHoldBreath = Config.Bind("13. Compact HUD", "Show Hold Breath", false,
                new ConfigDescription("Show a Tactical HUD breath bar while the local player is holding breath.", null, BreathBarUi(742)));
            StatusHoldBreathSingleIcon = Config.Bind("13. Compact HUD", "Single Icon Mode", false,
                new ConfigDescription("Show only the lung gauge icon. Disable this to show the lung gauge together with the Breath Bar and numeric value.", null, BreathBarUi(741)));
            StatusHoldBreathOnlyWhenHolding = Config.Bind("13. Compact HUD", "Show Only When Holding Breath", false,
                new ConfigDescription("When enabled, show the Breath Bar only while the local player is actively holding breath. Disable it to keep the Breath Bar visible whenever the Tactical HUD is visible.", null, BreathBarUi(740)));
            StatusShowWeaponName = Config.Bind("13. Compact HUD", "Show Weapon Name", true,
                new ConfigDescription("Show the currently equipped weapon name above the health line.", null, Ui(740)));
            StatusShowMaxHealth = Config.Bind("13. Compact HUD", "Show Maximum Health", false,
                new ConfigDescription("Show total health as current/max instead of current health only.", null, Ui(735)));
            WeaponShowMagazineCapacity = Config.Bind("13. Compact HUD", "Show Magazine Capacity", true,
                new ConfigDescription("When a weapon is equipped, show magazine capacity next to the current magazine ammunition.", null, Ui(730)));
            WeaponShowAmmoType = Config.Bind("13. Compact HUD", "Show Ammo Type", true,
                new ConfigDescription("When a weapon is equipped, show the current ammunition short name or caliber.", null, Ui(720)));
            WeaponShowChamberAmmo = Config.Bind("13. Compact HUD", "Include Chambered Round", false,
                new ConfigDescription("Add the chambered round to the displayed current-ammo count.", null, Ui(710)));
            WeaponUseLeadingZeros = Config.Bind("13. Compact HUD", "Ammo Leading Zeros", false,
                new ConfigDescription("Format ammo values with leading zeros, for example 030 / 030.", null, Ui(700)));
            StatusHealthWarningPercent = Config.Bind("13. Compact HUD", "Low Health Threshold", 0.35f,
                new ConfigDescription("Total HP ratio below which health values use the warning color.", new AcceptableValueRange<float>(0.10f, 0.80f), Ui(690)));
            StatusHydrationWarningValue = Config.Bind("13. Compact HUD", "Low Hydration Threshold", 20f,
                new ConfigDescription("Hydration value below which the hydration indicator uses the warning color.", new AcceptableValueRange<float>(0f, 60f), Ui(680)));
            StatusEnergyWarningValue = Config.Bind("13. Compact HUD", "Low Energy Threshold", 20f,
                new ConfigDescription("Energy value below which the energy indicator uses the warning color.", new AcceptableValueRange<float>(0f, 60f), Ui(670)));
            StatusHealthColor = Config.Bind("13. Compact HUD", "Health Line Color", Color.white,
                new ConfigDescription("Normal health line and health-value color.", null, Ui(660)));
            StatusHealthIconColor = Config.Bind("13. Compact HUD", "Health Icon Color", new Color(0.95f, 0.16f, 0.12f, 1f),
                new ConfigDescription("Health icon color. Default is red.", null, Ui(650)));
            StatusHealthWarningColor = Config.Bind("13. Compact HUD", "Warning Color", new Color(1.00f, 0.26f, 0.22f, 1f),
                new ConfigDescription("Color used for low health values. Hydration and energy warning colors have their own settings.", null, Ui(640)));
            StatusHydrationColor = Config.Bind("13. Compact HUD", "Hydration Color", new Color(0.34f, 0.78f, 1.00f, 1f),
                new ConfigDescription("Hydration icon/value color. Default is light blue.", null, Ui(630)));
            StatusEnergyColor = Config.Bind("13. Compact HUD", "Energy Color", new Color(.36f, .88f, .73f, 1f),
                new ConfigDescription("Energy icon/value color. Default is yellow-orange.", null, Ui(620)));

            BindTacticalHudPresetSettings();

            StaminaHudEnabled = Config.Bind("13.7 Stamina HUD", "Stamina HUD Enabled", false,
                new ConfigDescription("Show an independent ImpactCue stamina HUD. Disabled by default so existing layouts are unchanged.", null, Ui(800)));
            StaminaHudOnlyWhenConsumed = Config.Bind("13.7 Stamina HUD", "Show Only When Stamina Is Used", false,
                new ConfigDescription("When enabled, hide the Stamina HUD at full stamina and show it while stamina is below maximum, including during recovery.", null, Ui(799)));
            StaminaHudShowLabel = Config.Bind("13.7 Stamina HUD", "Show Stamina Label", true,
                new ConfigDescription("Show the STAMINA label above the bar.", null, Ui(795)));
            StaminaHudShowBar = Config.Bind("13.7 Stamina HUD", "Show Stamina Bar", true,
                new ConfigDescription("Show the stamina bar.", null, Ui(790)));
            StaminaHudShowNumber = Config.Bind("13.7 Stamina HUD", "Show Stamina Number", true,
                new ConfigDescription("Show the current stamina value next to the bar.", null, Ui(780)));
            StaminaHudX = Config.Bind("13.7 Stamina HUD", "Screen X", 0.420f,
                new ConfigDescription("Stamina HUD horizontal position. You can also drag it in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(770, "Stamina HUD Position X")));
            StaminaHudY = Config.Bind("13.7 Stamina HUD", "Screen Y", 0.925f,
                new ConfigDescription("Stamina HUD vertical position. You can also drag it in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(760, "Stamina HUD Position Y")));
            StaminaHudScale = Config.Bind("13.7 Stamina HUD", "Scale", 1.00f,
                new ConfigDescription("Stamina HUD size multiplier. In HUD Edit Mode, use the mouse wheel over the element to resize it.", new AcceptableValueRange<float>(0.60f, 1.80f), Ui(750)));
            StaminaHudOpacity = Config.Bind("13.7 Stamina HUD", "Opacity", 0.92f,
                new ConfigDescription("Stamina HUD opacity before global HUD opacity is applied.", new AcceptableValueRange<float>(0.10f, 1.00f), Ui(740)));
            StaminaHudColor = Config.Bind("13.7 Stamina HUD", "Color", Color.white,
                new ConfigDescription("Stamina bar and value color.", null, Ui(730)));

            HideVanillaFireModeText = Config.Bind("13.8 Vanilla HUD", "Hide Vanilla Fire Mode Text", false,
                new ConfigDescription("Suppress Tarkov's original fire-mode text popup so it does not overlap the ImpactCue HUD.", null, Ui(800)));
            HideVanillaAmmoPanel = Config.Bind("13.8 Vanilla HUD", "Hide Vanilla Ammo Panel", false,
                new ConfigDescription("Hide Tarkov's original ammo/status panel when using ImpactCue ammo and fire-mode HUD elements.", null, Ui(790)));

            CurrentWeaponHudEnabled = Config.Bind("13.5 Current Weapon", "Current Weapon Enabled", true,
                new ConfigDescription("Show the currently held weapon as an independent Tactical HUD element. This does not depend on the Compact HUD preset.", null, Ui(800)));
            CurrentWeaponHudShowName = Config.Bind("13.5 Current Weapon", "Show Weapon Name", false,
                new ConfigDescription("Show the current weapon short name beneath its silhouette.", null, Ui(790)));
            CurrentWeaponHudX = Config.Bind("13.5 Current Weapon", "Screen X", 0.775f,
                new ConfigDescription("Current Weapon horizontal position. You can also drag the element in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(780, "Current Weapon Position X")));
            CurrentWeaponHudY = Config.Bind("13.5 Current Weapon", "Screen Y", 0.800f,
                new ConfigDescription("Current Weapon vertical position. You can also drag the element in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), PositionUi(770, "Current Weapon Position Y")));
            CurrentWeaponHudScale = Config.Bind("13.5 Current Weapon", "Scale", 1.00f,
                new ConfigDescription("Current Weapon icon size multiplier. In HUD Edit Mode, use the mouse wheel over the element to resize it.", new AcceptableValueRange<float>(HudScaleLimits.CurrentWeaponMin, HudScaleLimits.CurrentWeaponMax), Ui(760)));
            CurrentWeaponHudOpacity = Config.Bind("13.5 Current Weapon", "Opacity", 0.92f,
                new ConfigDescription("Current Weapon icon opacity before global HUD opacity is applied.", new AcceptableValueRange<float>(0.10f, 1.00f), Ui(750)));
            CurrentWeaponHudColor = Config.Bind("13.5 Current Weapon", "Color", Color.white,
                new ConfigDescription("Tint applied to the current weapon silhouette. White preserves the default monochrome style.", null, Ui(740)));

            MagazineHudEnabled = Config.Bind("13.9 Magazine HUD", "Magazine HUD Enabled", true,
                new ConfigDescription("Show compatible spare magazines for the current weapon.", null, Ui(800)));
            MagazineHudShowFrame = Config.Bind("13.9 Magazine HUD", "Show Frame", false,
                new ConfigDescription("Show the outer border around the Magazine HUD. Disabled by default for a cleaner HUD.", null, Ui(798)));
            MagazineHudShowBackground = Config.Bind("13.9 Magazine HUD", "Show Background", true,
                new ConfigDescription("Show the dark background panel behind the Magazine HUD.", null, Ui(797)));
            MagazineHudBackgroundOpacity = Config.Bind("13.9 Magazine HUD", "Background Opacity", 0.22f,
                new ConfigDescription("Adjust only the dark Magazine HUD background opacity without changing the magazine icons or text.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(796)));
            MagazineHudShowTitle = Config.Bind("13.9 Magazine HUD", "Show Title", true,
                new ConfigDescription("Show the top label, such as MAGS 4.", null, Ui(795)));
            MagazineHudShowNumbers = Config.Bind("13.9 Magazine HUD", "Show Numbers", true,
                new ConfigDescription("Show the ammo count under each magazine icon.", null, Ui(792)));
            MagazineHudShowEquipped = Config.Bind("13.9 Magazine HUD", "Show Equipped Magazine", false,
                new ConfigDescription("Show the installed magazine as an independently movable HUD element. Does not change the spare magazine count.", null, Ui(791)));
            MagazineHudShowLooseAmmo = Config.Bind("13.9 Magazine HUD", "Show Loose Ammo Count", false,
                new ConfigDescription("Show compatible loose rounds as a separately movable number without a text label. Excludes rounds inside magazines and the weapon chamber.", null, Ui(789)));
            MagazineHudEquippedX = Config.Bind("13.9 Magazine HUD", "Equipped Magazine Position X", 0.840f,
                new ConfigDescription("Independent equipped magazine horizontal position. Drag it in HUD CUSTOMIZE to move it separately.", new AcceptableValueRange<float>(0f, 1f), PositionUi(788, "Equipped Magazine Position X")));
            MagazineHudEquippedY = Config.Bind("13.9 Magazine HUD", "Equipped Magazine Position Y", 0.735f,
                new ConfigDescription("Independent equipped magazine vertical position.", new AcceptableValueRange<float>(0f, 1f), PositionUi(787, "Equipped Magazine Position Y")));
            MagazineHudEquippedScale = Config.Bind("13.9 Magazine HUD", "Equipped Magazine Scale", 1f,
                new ConfigDescription("Size of the equipped magazine widget. Use the mouse wheel on it in HUD CUSTOMIZE.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), Ui(786)));
            MagazineHudLooseX = Config.Bind("13.9 Magazine HUD", "Loose Ammo Position X", 0.965f,
                new ConfigDescription("Independent loose ammo count horizontal position. Drag it in HUD CUSTOMIZE to move it separately.", new AcceptableValueRange<float>(0f, 1f), PositionUi(785, "Loose Ammo Position X")));
            MagazineHudLooseY = Config.Bind("13.9 Magazine HUD", "Loose Ammo Position Y", 0.735f,
                new ConfigDescription("Independent loose ammo count vertical position.", new AcceptableValueRange<float>(0f, 1f), PositionUi(784, "Loose Ammo Position Y")));
            MagazineHudLooseScale = Config.Bind("13.9 Magazine HUD", "Loose Ammo Scale", 1f,
                new ConfigDescription("Size of the separate loose ammo number. Use the mouse wheel on it in HUD CUSTOMIZE.", new AcceptableValueRange<float>(HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax), Ui(783)));
            MagazineHudX = Config.Bind("13.9 Magazine HUD", "Screen X", 0.887f,
                new ConfigDescription("Magazine HUD horizontal position. You can also drag it in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(790)));
            MagazineHudY = Config.Bind("13.9 Magazine HUD", "Screen Y", 0.735f,
                new ConfigDescription("Magazine HUD vertical position. You can also drag it in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(780)));
            MagazineHudScale = Config.Bind("13.9 Magazine HUD", "Scale", 1.00f,
                new ConfigDescription("Magazine HUD size multiplier. In HUD Edit Mode, use the mouse wheel over the element to resize it.", new AcceptableValueRange<float>(HudScaleLimits.TacticalOverallMin, HudScaleLimits.TacticalOverallMax), Ui(770)));
            MagazineHudOpacity = Config.Bind("13.9 Magazine HUD", "Opacity", 0.90f,
                new ConfigDescription("Magazine HUD opacity before global HUD opacity is applied.", new AcceptableValueRange<float>(0.10f, 1.00f), Ui(760)));
            MagazineHudTitleOffsetX = Config.Bind("99. Internal", "Magazine HUD Title Offset X", 0f,
                new ConfigDescription("Magazine HUD title offset X.", new AcceptableValueRange<float>(-600f, 600f), HiddenUi()));
            MagazineHudTitleOffsetY = Config.Bind("99. Internal", "Magazine HUD Title Offset Y", 0f,
                new ConfigDescription("Magazine HUD title offset Y.", new AcceptableValueRange<float>(-200f, 200f), HiddenUi()));
            MagazineHudNumbersOffsetX = Config.Bind("99. Internal", "Magazine HUD Numbers Offset X", 0f,
                new ConfigDescription("Magazine HUD number offset X.", new AcceptableValueRange<float>(-600f, 600f), HiddenUi()));
            MagazineHudNumbersOffsetY = Config.Bind("99. Internal", "Magazine HUD Numbers Offset Y", 0f,
                new ConfigDescription("Magazine HUD number offset Y.", new AcceptableValueRange<float>(-200f, 200f), HiddenUi()));
            ResetMagazineHudLayoutAction = Config.Bind("13.9 Magazine HUD", "Reset Magazine HUD Layout", false,
                new ConfigDescription("Reset the Magazine HUD, equipped magazine, loose ammo count, and text offsets to their defaults.", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawResetMagazineHudLayoutButton, Order = 750, IsAdvanced = false, Browsable = false, StandaloneBrowsable = true }));

            CrosshairEnabled = Config.Bind("14. Crosshair", "Crosshair Enabled", false,
                new ConfigDescription("Show the ImpactCue crosshair at screen center. Disabled by default so existing HUD behavior does not change until you enable it.", null, Ui(800)));
            CrosshairPresetEntry = Config.Bind("14. Crosshair", "Preset", CrosshairPreset.ClassicCross,
                new ConfigDescription("Select a built-in preset, Manual shape, or an image from the Crosshairs folder. Thickness, Gap, and Center Dot affect Manual only.", null, Ui(790)));
            CrosshairColor = Config.Bind("14. Crosshair", "Color", Color.white,
                new ConfigDescription("Tint applied to the selected built-in preset, Manual shape, or user image.", null, Ui(780)));
            CrosshairOpacity = Config.Bind("14. Crosshair", "Opacity", 0.96f,
                new ConfigDescription("Crosshair opacity before global HUD opacity.", new AcceptableValueRange<float>(0.05f, 1.00f), Ui(770)));
            CrosshairScale = Config.Bind("14. Crosshair", "Scale", 1.00f,
                new ConfigDescription("Overall crosshair size. Applies to built-in presets, Manual shapes, and user images.", new AcceptableValueRange<float>(CrosshairSizing.MinScale, CrosshairSizing.MaxScale), Ui(760)));
            CrosshairRotation = Config.Bind("14. Crosshair", "Rotation", 0f,
                new ConfigDescription("Rotate the crosshair around screen center in degrees.", new AcceptableValueRange<float>(-180f, 180f), Ui(750)));
            CrosshairOutline = Config.Bind("14. Crosshair", "Outline", true,
                new ConfigDescription("Draw a black visibility outline behind the crosshair.", null, Ui(740)));
            CrosshairOutlineOpacity = Config.Bind("14. Crosshair", "Outline Opacity", 0.78f,
                new ConfigDescription("Opacity of the black crosshair outline.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(730)));
            CrosshairThickness = Config.Bind("14. Crosshair", "Custom Thickness", 2.00f,
                new ConfigDescription("Line thickness used by Manual only, in pixels at 1080p.", new AcceptableValueRange<float>(0.75f, 8.00f), Ui(720)));
            CrosshairGap = Config.Bind("14. Crosshair", "Custom Gap", 8.00f,
                new ConfigDescription("Center gap used by Manual only, in pixels at 1080p.", new AcceptableValueRange<float>(0.00f, 30.00f), Ui(710)));
            CrosshairCenterDot = Config.Bind("14. Crosshair", "Custom Center Dot", false,
                new ConfigDescription("Draw a center dot when Preset is Manual.", null, Ui(700)));
            CrosshairOffsetX = Config.Bind("14. Crosshair", "Screen X Offset", 0f,
                new ConfigDescription("Horizontal crosshair offset from screen center in pixels at 1080p.", new AcceptableValueRange<float>(-500f, 500f), Ui(690)));
            CrosshairOffsetY = Config.Bind("14. Crosshair", "Screen Y Offset", 0f,
                new ConfigDescription("Vertical crosshair offset from screen center in pixels at 1080p.", new AcceptableValueRange<float>(-500f, 500f), Ui(680)));
            CrosshairShowWhileAds = Config.Bind("14. Crosshair", "Show While ADS", true,
                new ConfigDescription("Keep the crosshair visible while aiming down sights when the view is not detected as scoped.", null, Ui(670)));
            CrosshairShowWhileScoped = Config.Bind("14. Crosshair", "Show While Scoped", true,
                new ConfigDescription("Keep the crosshair visible while the local player is detected as scoped.", null, Ui(660)));
            CrosshairEnemyColorChangeEnabled = Config.Bind("14. Crosshair", "Enemy Color Change", false,
                new ConfigDescription("Change the crosshair color while a visible living enemy player is directly under the crosshair.", null, Ui(655)));
            CrosshairEnemyHoverColor = Config.Bind("14. Crosshair", "Enemy Hover Color", Color.red,
                new ConfigDescription("Crosshair color used while Enemy Color Change detects an enemy under the crosshair.", null, Ui(650)));

            CrosshairFavoriteMask = Config.Bind("14. Crosshair", "Favorite Presets", 0,
                new ConfigDescription("Internal bit mask for favorite crosshair presets.", null, HiddenUi()));
            CrosshairImageFile = Config.Bind("14. Crosshair", "Selected Image File", string.Empty,
                new ConfigDescription("Internal file name for the selected image crosshair.", null, HiddenUi()));
            CrosshairCustomSaved = Config.Bind("14. Crosshair", "Saved Custom Valid", false,
                new ConfigDescription("Internal flag indicating that a custom preset snapshot exists.", null, HiddenUi()));
            CrosshairSavedCustomColor = Config.Bind("14. Crosshair", "Saved Custom Color", Color.white,
                new ConfigDescription("Internal saved custom crosshair color.", null, HiddenUi()));
            CrosshairSavedCustomOpacity = Config.Bind("14. Crosshair", "Saved Custom Opacity", 0.96f,
                new ConfigDescription("Internal saved custom crosshair opacity.", null, HiddenUi()));
            CrosshairSavedCustomScale = Config.Bind("14. Crosshair", "Saved Custom Scale", 1.00f,
                new ConfigDescription("Internal saved custom crosshair scale.", null, HiddenUi()));
            CrosshairSavedCustomThickness = Config.Bind("14. Crosshair", "Saved Custom Thickness", 2.00f,
                new ConfigDescription("Internal saved custom crosshair thickness.", null, HiddenUi()));
            CrosshairSavedCustomGap = Config.Bind("14. Crosshair", "Saved Custom Gap", 8.00f,
                new ConfigDescription("Internal saved custom crosshair gap.", null, HiddenUi()));
            CrosshairSavedCustomOutline = Config.Bind("14. Crosshair", "Saved Custom Outline", true,
                new ConfigDescription("Internal saved custom crosshair outline state.", null, HiddenUi()));
            CrosshairSavedCustomOutlineOpacity = Config.Bind("14. Crosshair", "Saved Custom Outline Opacity", 0.78f,
                new ConfigDescription("Internal saved custom crosshair outline opacity.", null, HiddenUi()));
            CrosshairSavedCustomCenterDot = Config.Bind("14. Crosshair", "Saved Custom Center Dot", false,
                new ConfigDescription("Internal saved custom crosshair center-dot state.", null, HiddenUi()));
            CrosshairSavedCustomRotation = Config.Bind("14. Crosshair", "Saved Custom Rotation", 0f,
                new ConfigDescription("Internal saved custom crosshair rotation.", null, HiddenUi()));

            PreviewCrosshairAction = Config.Bind("14. Crosshair", "Preview Crosshair", false,
                new ConfigDescription("Temporarily preview the selected crosshair even when Crosshair Enabled is off.", null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawPreviewCrosshairButton,
                        Order = 150,
                        IsAdvanced = false,
                        Browsable = false,
                        StandaloneBrowsable = true
                    }));
            SaveCustomCrosshairAction = Config.Bind("14. Crosshair", "Save Custom Preset", false,
                new ConfigDescription("Save the current Manual appearance as a reusable preset snapshot.", null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawSaveCustomCrosshairButton,
                        Order = 148,
                        IsAdvanced = false,
                        Browsable = false,
                        StandaloneBrowsable = true
                    }));
            LoadCustomCrosshairAction = Config.Bind("14. Crosshair", "Load Custom Preset", false,
                new ConfigDescription("Restore the saved Manual preset snapshot and select Manual.", null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawLoadCustomCrosshairButton,
                        Order = 146,
                        IsAdvanced = false,
                        Browsable = false,
                        StandaloneBrowsable = true
                    }));
            ResetCrosshairAction = Config.Bind("14. Crosshair", "Reset Crosshair", false,
                new ConfigDescription("Reset all crosshair settings to their defaults.", null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawResetCrosshairButton,
                        Order = 140,
                        IsAdvanced = false,
                        Browsable = false,
                        StandaloneBrowsable = true
                    }));

            RaidCompassEnabled = Config.Bind("15. Raid Compass", "Raid Compass Enabled", true,
                new ConfigDescription("Show a top-center heading tape with markers read from the current raid.", null, Ui(800)));
            CompassKeyRevealEnabled = Config.Bind("15. Raid Compass", "Key Reveal Enabled", false,
                new ConfigDescription("When enabled, hide the Raid Compass until the configured reveal key is pressed. If no key is assigned, the compass remains visible.", null, Ui(799)));
            CompassRevealKey = Config.Bind("15. Raid Compass", "Reveal Key", KeyCode.None,
                new ConfigDescription("Key used to reveal the Raid Compass while Key Reveal Enabled is active.", null, Ui(798)));
            CompassHoldToShow = Config.Bind("15. Raid Compass", "Hold to Show", false,
                new ConfigDescription("OFF: pressing the reveal key shows the compass for Reveal Duration. ON: the compass is visible only while the reveal key is held.", null, Ui(797)));
            CompassRevealDuration = Config.Bind("15. Raid Compass", "Reveal Duration", 3.0f,
                new ConfigDescription("Seconds the Raid Compass remains visible after the reveal key is pressed when Hold to Show is OFF.", new AcceptableValueRange<float>(0.5f, 30.0f), Ui(796)));
            CompassStyle = Config.Bind("15. Raid Compass", "Style", CompassVisualStyle.Classic,
                new ConfigDescription("Choose the raid compass visual design. Classic uses a straight heading tape, Arc uses a curved tactical HUD, and FocusRail keeps the rail minimal while expanding details only for the aimed marker.", null, Ui(795)));
            CompassAutoFlipVerticalLayout = Config.Bind("15. Raid Compass", "Auto Flip Vertical Layout", true,
                new ConfigDescription("Automatically place marker information above the compass when the HUD is moved into the lower part of the screen. Edit-mode dragging updates this immediately.", null, Ui(794)));
            CompassManualInfoSide = Config.Bind("15. Raid Compass", "Manual Info Side", CompassInfoSide.Below,
                new ConfigDescription("Manual marker-information side used only when Auto Flip Vertical Layout is disabled.", null, ManualCompassSideUi(793)));
            CompassFocusFrameStyleSetting = Config.Bind("15. Raid Compass", "Focus Frame Style", CompassFocusFrameStyle.Bracket,
                new ConfigDescription("Focused-marker frame shared by Classic, Arc, and FocusRail: None, Bracket, or Diamond.", null, Ui(792)));
            RaidCompassScale = Config.Bind("15. Raid Compass", "Scale", 1.00f,
                new ConfigDescription("Raid Compass size multiplier.", new AcceptableValueRange<float>(0.60f, 1.50f), Ui(790)));
            RaidCompassOpacity = Config.Bind("15. Raid Compass", "Opacity", 0.92f,
                new ConfigDescription("Raid Compass opacity before global HUD opacity.", new AcceptableValueRange<float>(0.20f, 1.00f), Ui(780)));
            CompassWidth = Config.Bind("15. Raid Compass", "Width", 820f,
                new ConfigDescription("Compass width in pixels at 1080p.", new AcceptableValueRange<float>(360f, 1200f), Ui(770)));
            CompassFieldOfView = Config.Bind("15. Raid Compass", "Heading Span", 180f,
                new ConfigDescription("Total compass heading span in degrees.", new AcceptableValueRange<float>(90f, 270f), Ui(760)));
            CompassShowExtracts = Config.Bind("15. Raid Compass", "Show Extracts", true,
                new ConfigDescription("Read current-raid eligible extraction points and show them on the compass.", null, Ui(750)));
            CompassShowTransits = Config.Bind("15. Raid Compass", "Show Transits", true,
                new ConfigDescription("Read active transit points found in the current raid and show them on the compass.", null, Ui(740)));
            CompassShowQuests = Config.Bind("15. Raid Compass", "Show Quest Objectives", true,
                new ConfigDescription("Show world positions for supported active quest visit/place/find objectives found in the current raid.", null, Ui(730)));
            CompassShowAirdrops = Config.Bind("15. Raid Compass", "Show Airdrops", true,
                new ConfigDescription("Show landed airdrop supply boxes as red dynamic compass markers.", null, Ui(729)));
            CompassShowBtr = Config.Bind("15. Raid Compass", "Show BTR", true,
                new ConfigDescription("Show the active BTR. Green means non-hostile; red means hostile when the runtime state can be resolved.", null, Ui(728)));
            CompassShowTrain = Config.Bind("15. Raid Compass", "Show Armored Train", true,
                new ConfigDescription("Show the Armored Train extraction with a dedicated train marker.", null, Ui(727)));
            CompassShowDistances = Config.Bind("15. Raid Compass", "Show Marker Distance", true,
                new ConfigDescription("Show distance in meters below extract, transit, and quest markers.", null, Ui(720)));
            CompassShowMarkerNames = Config.Bind("15. Raid Compass", "Show Marker Names", true,
                new ConfigDescription("Show the actual current-raid extract/transit/quest name in small text below each marker.", null, Ui(710)));
            CompassQuestMarkerNameSize = Config.Bind("15. Raid Compass", "Quest Marker Name Size", 1.00f,
                new ConfigDescription("Quest marker name text size multiplier.", new AcceptableValueRange<float>(0.60f, 2.00f), Ui(705)));
            CompassExtractMarkerNameSize = Config.Bind("15. Raid Compass", "Extract Marker Name Size", 1.00f,
                new ConfigDescription("Extract marker name text size multiplier.", new AcceptableValueRange<float>(0.60f, 2.00f), Ui(704)));
            CompassTransitMarkerNameSize = Config.Bind("15. Raid Compass", "Transit Marker Name Size", 1.00f,
                new ConfigDescription("Transit marker name text size multiplier.", new AcceptableValueRange<float>(0.60f, 2.00f), Ui(703)));
            CompassArcFocusAngle = Config.Bind("15. Raid Compass", "Arc Focus Angle", 4.0f,
                new ConfigDescription("Arc only: angular window in degrees used to switch the aimed marker from a square to a diamond.", new AcceptableValueRange<float>(1f, 12f), ArcUi(702)));
            CompassArcMarkerSpacing = Config.Bind("15. Raid Compass", "Arc Marker Spacing", 44f,
                new ConfigDescription("Arc only: minimum horizontal spacing between markers in the same lane at 1080p.", new AcceptableValueRange<float>(28f, 80f), ArcUi(701)));
            CompassArcLaneSpacing = Config.Bind("15. Raid Compass", "Arc Lane Spacing", 42f,
                new ConfigDescription("Arc only: vertical spacing between marker lanes at 1080p.", new AcceptableValueRange<float>(28f, 64f), ArcUi(700)));
            CompassFocusRailFocusAngle = Config.Bind("15. Raid Compass", "Focus Rail Focus Angle", 4.0f,
                new ConfigDescription("Focus Rail only: angular window used to select the aimed marker.", new AcceptableValueRange<float>(1f, 12f), FocusRailUi(699)));
            CompassFocusRailLength = Config.Bind("15. Raid Compass", "Focus Rail Length", 700f,
                new ConfigDescription("Focus Rail only: horizontal rail length in pixels at 1080p. The general Width setting remains the outer limit.", new AcceptableValueRange<float>(360f, 1100f), FocusRailUi(698)));
            CompassFocusRailMarkerSpacing = Config.Bind("15. Raid Compass", "Focus Rail Marker Spacing", 46f,
                new ConfigDescription("Focus Rail only: minimum horizontal distance used when grouping nearby markers.", new AcceptableValueRange<float>(24f, 100f), FocusRailUi(697)));
            CompassFocusRailShowDistance = Config.Bind("15. Raid Compass", "Focus Rail Show Distance", true,
                new ConfigDescription("Focus Rail only: show marker distances when the global marker-distance option is enabled.", null, FocusRailUi(696)));
            CompassFocusRailShowFocusName = Config.Bind("15. Raid Compass", "Focus Rail Show Focus Name", true,
                new ConfigDescription("Focus Rail only: show the focused marker name in the center detail panel.", null, FocusRailUi(695)));
            CompassFocusRailShowVerticalDelta = Config.Bind("15. Raid Compass", "Focus Rail Show Vertical Delta", true,
                new ConfigDescription("Focus Rail only: show an up/down height difference for the focused marker.", null, FocusRailUi(694)));
            CompassFocusRailStackNearbyMarkers = Config.Bind("15. Raid Compass", "Focus Rail Stack Nearby Markers", true,
                new ConfigDescription("Focus Rail only: combine markers that are very close on the rail and show a stack count.", null, FocusRailUi(693)));
            CompassFocusRailShowEdgeIndicators = Config.Bind("15. Raid Compass", "Focus Rail Show Edge Indicators", true,
                new ConfigDescription("Focus Rail only: keep one direction indicator at each rail edge for markers outside the visible heading span.", null, FocusRailUi(692)));
            CompassMaxMarkers = Config.Bind("15. Raid Compass", "Maximum Visible Markers", 8,
                new ConfigDescription("Maximum markers drawn inside the visible heading span. Nearest markers are preferred.", new AcceptableValueRange<int>(1, 16), Ui(690)));
            CompassRefreshInterval = Config.Bind("15. Raid Compass", "Marker Refresh Interval", 6.0f,
                new ConfigDescription("Seconds between cached compass snapshot refreshes. Quest markers rebuild only when quest state changes; extracts are cached per raid and transits refresh only when runtime or scene data changes.", new AcceptableValueRange<float>(2f, 15f), Ui(680, true)));
            CompassColor = Config.Bind("15. Raid Compass", "Compass Color", Color.white,
                new ConfigDescription("Heading line, ticks, cardinal labels, and center pointer color.", null, Ui(670)));
            CompassExtractColor = Config.Bind("15. Raid Compass", "Extract Color", new Color(0.35f, 0.92f, 0.32f, 1f),
                new ConfigDescription("Current-raid extraction marker color.", null, Ui(660)));
            CompassTransitColor = Config.Bind("15. Raid Compass", "Transit Color", new Color(0.22f, 0.70f, 1.00f, 1f),
                new ConfigDescription("Transit marker color.", null, Ui(650)));
            CompassQuestColor = Config.Bind("15. Raid Compass", "Quest Color", new Color(1.00f, 0.80f, 0.18f, 1f),
                new ConfigDescription("Active quest objective marker color.", null, Ui(640)));

            RaidLocationBannerEnabled = Config.Bind("16. Raid Start", "Location Banner Enabled", false,
                new ConfigDescription("Show the location name and optional quest/boss information at the top of the screen when a raid begins.", null, Ui(500)));
            RaidLocationBannerDuration = Config.Bind("16. Raid Start", "Location Banner Duration", 4.0f,
                new ConfigDescription("How long the location information remains visible after the raid begins.", new AcceptableValueRange<float>(1.0f, 10.0f), Ui(490)));
            RaidLocationBannerX = Config.Bind("16. Raid Start", "Location Banner X", 0.50f,
                new ConfigDescription("Horizontal center position of the location information HUD. You can also drag it in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(485)));
            RaidLocationBannerY = Config.Bind("16. Raid Start", "Location Banner Y", 0.050f,
                new ConfigDescription("Vertical top position of the location information HUD. You can also drag it in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(482)));
            RaidLocationBannerScale = Config.Bind("16. Raid Start", "Location Banner Scale", 1.00f,
                new ConfigDescription("Size multiplier for the location information HUD. You can also use the mouse wheel over it in HUD Edit Mode.", new AcceptableValueRange<float>(0.60f, 1.60f), Ui(480)));
            RaidLocationBannerOpacity = Config.Bind("16. Raid Start", "Location Banner Opacity", 0.95f,
                new ConfigDescription("Opacity of the location information HUD before global HUD opacity.", new AcceptableValueRange<float>(0.20f, 1.00f), Ui(470)));
            RaidLocationBannerColor = Config.Bind("16. Raid Start", "Location Name Color", Color.white,
                new ConfigDescription("Color used for the location name.", null, Ui(460)));
            RaidLocationQuestDisplayEnabled = Config.Bind("16. Raid Start", "Quest Display Enabled", true,
                new ConfigDescription("Show the quest icon below the location name. The quest count appears next to it when enabled.", null, Ui(450)));
            RaidLocationQuestCountEnabled = Config.Bind("16. Raid Start", "Quest Count Enabled", true,
                new ConfigDescription("Show the number of active quests explicitly assigned to the current location.", null, Ui(445)));
            RaidLocationBossDisplayEnabled = Config.Bind("16. Raid Start", "Boss Display Enabled", true,
                new ConfigDescription("Show the boss star icon below the location name. The boss count appears next to it when enabled.", null, Ui(440)));
            RaidLocationBossCountEnabled = Config.Bind("16. Raid Start", "Boss Count Enabled", true,
                new ConfigDescription("Show the number of currently alive bosses detected in the raid.", null, Ui(435)));

            BtrPassengerHudEnabled = Config.Bind("17. BTR Passenger HUD", "BTR Passenger HUD Enabled", false,
                new ConfigDescription("Show the dedicated BTR passenger HUD while the local player is seated inside the BTR.", null, Ui(500)));
            BtrPassengerHudX = Config.Bind("17. BTR Passenger HUD", "Screen X", 0.50f,
                new ConfigDescription("Horizontal center position of the BTR passenger HUD. You can also drag it in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(490)));
            BtrPassengerHudY = Config.Bind("17. BTR Passenger HUD", "Screen Y", 0.785f,
                new ConfigDescription("Vertical top position of the BTR passenger HUD. You can also drag it in HUD Edit Mode.", new AcceptableValueRange<float>(0.00f, 1.00f), Ui(480)));
            BtrPassengerHudScale = Config.Bind("17. BTR Passenger HUD", "Scale", 1.00f,
                new ConfigDescription("Size multiplier for the BTR passenger HUD. You can also use the mouse wheel over it in HUD Edit Mode.", new AcceptableValueRange<float>(0.60f, 1.60f), Ui(470)));
            BtrPassengerHudOpacity = Config.Bind("17. BTR Passenger HUD", "Opacity", 0.92f,
                new ConfigDescription("Opacity of the BTR passenger HUD before global HUD opacity.", new AcceptableValueRange<float>(0.20f, 1.00f), Ui(460)));

            BindHudSupplementSettings();

            UiMainWindowX = Config.Bind("00. Internal UI", "Main Window X", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiMainWindowY = Config.Bind("00. Internal UI", "Main Window Y", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiMainWindowWidth = Config.Bind("00. Internal UI", "Main Window Width", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiMainWindowHeight = Config.Bind("00. Internal UI", "Main Window Height", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiSidebarWidth = Config.Bind("00. Internal UI", "Sidebar Width", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiValueColumnWidth = Config.Bind("00. Internal UI", "Value Column Width", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiHudPanelX = Config.Bind("00. Internal UI", "HUD Live Panel X", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiHudPanelY = Config.Bind("00. Internal UI", "HUD Live Panel Y", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiHudPanelWidth = Config.Bind("00. Internal UI", "HUD Live Panel Width", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiHudPanelHeight = Config.Bind("00. Internal UI", "HUD Live Panel Height", -1f,
                new ConfigDescription("Internal standalone settings layout state.", null, HiddenUi()));
            UiInterfaceTint = Config.Bind("00. Internal UI", "Interface Tint", new Color(0.10f, 0.14f, 0.18f, 1f),
                new ConfigDescription("Built-in settings background tint. The renderer keeps the result dark enough for readable text.", null, HiddenUi()));
            UiReduceMotion = Config.Bind("00. Internal UI", "Reduce Menu Motion", false,
                new ConfigDescription("Reduce movement in the settings menu.", null, HiddenUi()));
            UiFontScale = Config.Bind("00. Internal UI", "Interface Font Scale", 1.00f,
                new ConfigDescription("Built-in settings text scale.", new AcceptableValueRange<float>(0.75f, 1.30f), HiddenUi()));
            UiFontName = Config.Bind("00. Internal UI", "Interface Font", "Default",
                new ConfigDescription("OS font family used by the built-in settings UI. Default uses Unity's current UI font.", null, HiddenUi()));
            UiNavigationPlacement = Config.Bind("00. Internal UI", "Navigation Placement", "Left",
                new ConfigDescription(
                    "Dock position for the standalone F10 category navigation.",
                    new AcceptableValueList<string>("Left", "Top", "Right", "Bottom"),
                    HiddenUi()));
            UiFavoriteSettings = Config.Bind("00. Internal UI", "Favorite Settings", string.Empty,
                new ConfigDescription("Internal standalone settings favorite list.", null, HiddenUi()));

            if (PlayerStatusHudPreset != null)
                PlayerStatusHudPreset.SettingChanged += OnPlayerStatusHudPresetChanged;
            if (CompassStyle != null)
                CompassStyle.SettingChanged += OnCompassStyleChanged;
            if (CompassAutoFlipVerticalLayout != null)
                CompassAutoFlipVerticalLayout.SettingChanged += OnCompassAutoFlipVerticalLayoutChanged;
            UpdateCompassStyleSettingVisibility(false);
            UpdateCompassLayoutSettingVisibility(false);
            UpdateTacticalHudPresetSettingVisibility();
        }

        private void OnCompassStyleChanged(object sender, EventArgs args)
        {
            UpdateCompassStyleSettingVisibility(true);
        }

        private void OnPlayerStatusHudPresetChanged(object sender, EventArgs args)
        {
            ApplyPlayerStatusHudPreset(PlayerStatusHudPreset != null ? PlayerStatusHudPreset.Value : CompactHudPreset.Default);
            UpdateTacticalHudPresetSettingVisibility();
            StandaloneSettingsWindow.MarkLayoutDirty();
        }

        private void OnDeveloperToolsChanged(object sender, EventArgs args)
        {
            UpdateDeveloperToolsSettingVisibility(true);
            HudPerformanceDiagnostics.Reset();
        }

        private void OnCompassAutoFlipVerticalLayoutChanged(object sender, EventArgs args)
        {
            UpdateCompassLayoutSettingVisibility(true);
        }

        private static void UpdateCompassLayoutSettingVisibility(bool rebuildConfigurationManager)
        {
            var autoFlip = CompassAutoFlipVerticalLayout == null || CompassAutoFlipVerticalLayout.Value;
            SetConfigBrowsable(CompassManualInfoSide, !autoFlip);
        }

        private static void UpdateDeveloperToolsSettingVisibility(bool rebuildConfigurationManager)
        {
            var visible = DeveloperToolsEnabled != null && DeveloperToolsEnabled.Value;
            SetConfigBrowsable(DebugLogging, visible);
            SetConfigBrowsable(DumpRuntimeAuditAction, visible);

            if (!visible)
            {
                if (DebugLogging != null && DebugLogging.Value)
                    DebugLogging.Value = false;
                if (DumpRuntimeAuditAction != null && DumpRuntimeAuditAction.Value)
                    DumpRuntimeAuditAction.Value = false;
            }
        }

        private static void UpdateCompassStyleSettingVisibility(bool rebuildConfigurationManager)
        {
            var arcVisible = CompassStyle != null && CompassStyle.Value == CompassVisualStyle.Arc;
            SetConfigBrowsable(CompassArcFocusAngle, arcVisible);
            SetConfigBrowsable(CompassArcMarkerSpacing, arcVisible);
            SetConfigBrowsable(CompassArcLaneSpacing, arcVisible);

            var focusRailVisible = CompassStyle != null && CompassStyle.Value == CompassVisualStyle.FocusRail;
            SetConfigBrowsable(CompassFocusRailFocusAngle, focusRailVisible);
            SetConfigBrowsable(CompassFocusRailLength, focusRailVisible);
            SetConfigBrowsable(CompassFocusRailMarkerSpacing, focusRailVisible);
            SetConfigBrowsable(CompassFocusRailShowDistance, focusRailVisible);
            SetConfigBrowsable(CompassFocusRailShowFocusName, focusRailVisible);
            SetConfigBrowsable(CompassFocusRailShowVerticalDelta, focusRailVisible);
            SetConfigBrowsable(CompassFocusRailStackNearbyMarkers, focusRailVisible);
            SetConfigBrowsable(CompassFocusRailShowEdgeIndicators, focusRailVisible);
        }

        private static string _pendingHudSettingsSearch;

        internal static void RequestHudSettingsNavigation(string search)
        {
            if (string.IsNullOrWhiteSpace(search) || HudClickToSettingsEnabled == null || !HudClickToSettingsEnabled.Value)
                return;

            _pendingHudSettingsSearch = search.Trim();
        }

        internal static void ProcessPendingHudSettingsNavigation()
        {
            var search = _pendingHudSettingsSearch;
            if (string.IsNullOrEmpty(search))
                return;

            _pendingHudSettingsSearch = null;

            StandaloneSettingsWindow.OpenHudEditorPanel(search);
        }

        private void UnbindConfigurationEvents()
        {
            if (InterfaceLanguage != null)
                InterfaceLanguage.SettingChanged -= OnInterfaceLanguageChanged;
            if (FeedAnchorX != null)
                FeedAnchorX.SettingChanged -= OnKillFeedAbsolutePositionChanged;
            if (FeedAnchorY != null)
                FeedAnchorY.SettingChanged -= OnKillFeedAbsolutePositionChanged;
            if (DeveloperToolsEnabled != null)
                DeveloperToolsEnabled.SettingChanged -= OnDeveloperToolsChanged;
            if (PlayerStatusHudPreset != null)
                PlayerStatusHudPreset.SettingChanged -= OnPlayerStatusHudPresetChanged;
            if (CompassStyle != null)
                CompassStyle.SettingChanged -= OnCompassStyleChanged;
            if (CompassAutoFlipVerticalLayout != null)
                CompassAutoFlipVerticalLayout.SettingChanged -= OnCompassAutoFlipVerticalLayoutChanged;
        }

        private static string[] DiscoverKillFeedFontOptions()
        {
            var values = new List<string> { "Default" };
            try
            {
                var installed = Font.GetOSInstalledFontNames();
                if (installed != null)
                {
                    Array.Sort(installed, StringComparer.OrdinalIgnoreCase);
                    for (var i = 0; i < installed.Length; i++)
                    {
                        var name = installed[i];
                        if (!string.IsNullOrWhiteSpace(name) &&
                            !values.Exists(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
                            values.Add(name);
                    }
                }
            }
            catch { }
            return values.ToArray();
        }

        private static void SetConfigBrowsable(ConfigEntryBase entry, bool visible)
        {
            if (entry == null || entry.Description == null || entry.Description.Tags == null)
                return;

            var tags = entry.Description.Tags;
            for (var i = 0; i < tags.Length; i++)
            {
                if (tags[i] is ConfigurationManagerAttributes attributes)
                {
                    if (attributes.StandaloneBrowsable == visible && attributes.Browsable == false)
                        return;

                    attributes.StandaloneBrowsable = visible;
                    attributes.Browsable = false;
                    StandaloneSettingsWindow.MarkLayoutDirty();
                    return;
                }
            }
        }
    }
}
