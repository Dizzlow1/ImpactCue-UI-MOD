using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        internal static ConfigEntry<string> InterfaceLanguage;
        internal static ConfigEntry<KeyCode> StandaloneSettingsHotkey;
        internal static ConfigEntry<bool> ImpactCueEnabled;
        internal static ConfigEntry<bool> HudPositionEditMode;
        internal static ConfigEntry<bool> HudClickToSettingsEnabled;
        internal static ConfigEntry<float> GlobalHudScale;
        internal static ConfigEntry<float> GlobalHudOpacity;
        internal static ConfigEntry<bool> HudTextOutlineEnabled;
        internal static ConfigEntry<Color> HudTextOutlineColor;
        internal static ConfigEntry<float> HudTextOutlineThickness;
        internal static ConfigEntry<bool> HudImageOutlineEnabled;
        internal static ConfigEntry<Color> HudImageOutlineColor;
        internal static ConfigEntry<float> HudImageOutlineThickness;
        internal static ConfigEntry<bool> HideHudWhenInventoryOpen;
        internal static ConfigEntry<bool> PatchNotesInfo;

        internal static ConfigEntry<bool> EnableHitMarker;
        internal static ConfigEntry<bool> ShowHitMarkerWhileAiming;
        internal static ConfigEntry<Color> HitMarkerColor;
        internal static ConfigEntry<MarkerStyleMode> HitMarkerStyle;
        internal static ConfigEntry<float> HitDuration;
        internal static ConfigEntry<float> MarkerScale;
        internal static ConfigEntry<float> MarkerThickness;
        internal static ConfigEntry<float> MarkerGap;
        internal static ConfigEntry<bool> UseKillMarkerColor;
        internal static ConfigEntry<Color> KillMarkerColor;
        internal static ConfigEntry<bool> UseHeadshotMarkerColor;
        internal static ConfigEntry<Color> HeadshotHitMarkerColor;
        internal static ConfigEntry<bool> ArmorHitIconEnabled;
        internal static ConfigEntry<bool> PenetratedArmorHitIconEnabled;
        internal static ConfigEntry<bool> BlockedArmorHitIconEnabled;
        internal static ConfigEntry<float> ArmorHitIconScale;
        internal static ConfigEntry<float> ArmorHitIconOpacity;
        internal static ConfigEntry<float> ArmorHitIconDuration;
        internal static ConfigEntry<float> ArmorHitIconMotionStrength;
        internal static ConfigEntry<float> ArmorHitIconSustainWindow;
        internal static ConfigEntry<float> ArmorHitIconOffsetX;
        internal static ConfigEntry<float> ArmorHitIconOffsetY;
        internal static ConfigEntry<Color> ArmorHitIconColor;
        internal static ConfigEntry<Color> ArmorHitIconBlockedColor;

        internal static ConfigEntry<bool> ShowDamageNumber;
        internal static ConfigEntry<Color> DamageColor;
        internal static ConfigEntry<Color> HeadshotDamageColor;
        internal static ConfigEntry<float> DamageFloatDuration;
        internal static ConfigEntry<float> DamageFloatRise;
        internal static ConfigEntry<float> DamageScale;
        internal static ConfigEntry<bool> DamageFadeOut;
        internal static ConfigEntry<bool> DamageShowDecimal;
        internal static ConfigEntry<bool> CombineRapidHits;
        internal static ConfigEntry<float> DamageMergeWindow;
        internal static ConfigEntry<bool> PreventDamageOverlap;
        internal static ConfigEntry<DamageSpreadPattern> DamageSpreadMode;
        internal static ConfigEntry<float> DamageMinimumSeparation;
        internal static ConfigEntry<float> DamageMaximumOffset;

        internal static ConfigEntry<bool> EnableKillFeed;
        internal static ConfigEntry<bool> OwnKillsOnly;
        internal static ConfigEntry<float> FeedDuration;
        internal static ConfigEntry<int> MaxFeedEntries;
        internal static ConfigEntry<float> FeedScale;
        internal static ConfigEntry<float> FeedFadeDuration;
        internal static ConfigEntry<Color> KillerNameColor;
        internal static ConfigEntry<Color> VictimNameColor;
        internal static ConfigEntry<bool> ColorVictimNameByFaction;
        internal static ConfigEntry<Color> VictimUsecColor;
        internal static ConfigEntry<Color> VictimBearColor;
        internal static ConfigEntry<Color> VictimScavColor;
        internal static ConfigEntry<Color> VictimBossColor;
        internal static ConfigEntry<Color> VictimFollowerColor;
        internal static ConfigEntry<Color> VictimRogueColor;
        internal static ConfigEntry<Color> VictimRaiderColor;
        internal static ConfigEntry<Color> VictimCultistColor;
        internal static ConfigEntry<Color> DistanceColor;
        internal static ConfigEntry<Color> WeaponNameColor;
        internal static ConfigEntry<Color> HeadshotColor;
        internal static ConfigEntry<string> KillFeedFontFamily;

        internal static ConfigEntry<KillFeedAnchorPreset> FeedAnchorPreset;
        internal static ConfigEntry<float> FeedOffsetX;
        internal static ConfigEntry<float> FeedOffsetY;
        internal static ConfigEntry<KillFeedHeaderMode> FeedHeaderMode;
        internal static ConfigEntry<float> FeedHeaderSpacing;
        internal static ConfigEntry<float> FeedEntrySpacing;
        internal static ConfigEntry<float> FeedElementSpacing;
        internal static ConfigEntry<bool> FeedIndependentElementLayout;
        internal static ConfigEntry<bool> ResetFeedElementLayoutAction;

        internal static ConfigEntry<float> FeedKillerIconOffsetX;
        internal static ConfigEntry<float> FeedKillerIconOffsetY;
        internal static ConfigEntry<float> FeedKillerIconScale;
        internal static ConfigEntry<float> FeedKillerNameOffsetX;
        internal static ConfigEntry<float> FeedKillerNameOffsetY;
        internal static ConfigEntry<float> FeedKillerNameScale;
        internal static ConfigEntry<float> FeedWeaponOffsetX;
        internal static ConfigEntry<float> FeedWeaponOffsetY;
        internal static ConfigEntry<float> FeedWeaponScale;
        internal static ConfigEntry<float> FeedVictimIconOffsetX;
        internal static ConfigEntry<float> FeedVictimIconOffsetY;
        internal static ConfigEntry<float> FeedVictimIconScale;
        internal static ConfigEntry<float> FeedVictimNameOffsetX;
        internal static ConfigEntry<float> FeedVictimNameOffsetY;
        internal static ConfigEntry<float> FeedVictimNameScale;
        internal static ConfigEntry<float> FeedDistanceOffsetX;
        internal static ConfigEntry<float> FeedDistanceOffsetY;
        internal static ConfigEntry<float> FeedDistanceScale;
        internal static ConfigEntry<float> FeedHeadshotOffsetX;
        internal static ConfigEntry<float> FeedHeadshotOffsetY;
        internal static ConfigEntry<float> FeedHeadshotScale;

        internal static ConfigEntry<bool> UseKillFeedSafeArea;
        internal static ConfigEntry<float> SafeMarginTop;
        internal static ConfigEntry<float> SafeMarginBottom;
        internal static ConfigEntry<float> SafeMarginLeft;
        internal static ConfigEntry<float> SafeMarginRight;

        internal static ConfigEntry<KillFeedAnimationPreset> FeedAnimationPreset;
        internal static ConfigEntry<float> FeedAnimationSpeed;
        internal static ConfigEntry<float> FeedTextCharacterInterval;
        internal static ConfigEntry<float> FeedTextElementStagger;
        internal static ConfigEntry<float> FeedTextSlideDistance;
        internal static ConfigEntry<KillFeedRowStackAnimation> FeedRowStackAnimation;
        internal static ConfigEntry<VictimHighlightStyle> VictimHighlight;
        internal static ConfigEntry<float> VictimPulseStrength;
        internal static ConfigEntry<int> VictimPulseCount;
        internal static ConfigEntry<float> VictimHighlightDuration;
        internal static ConfigEntry<float> VictimFlickerSpeed;

        internal static ConfigEntry<bool> ShowKillerName;
        internal static ConfigEntry<bool> ShowVictimName;
        internal static ConfigEntry<bool> ShowWeaponName;
        internal static ConfigEntry<bool> ShowDistance;
        internal static ConfigEntry<bool> ShowFeedHeadshotMarker;
        internal static ConfigEntry<bool> ShowFactionIcon;
        internal static ConfigEntry<Color> FactionIconColor;
        internal static ConfigEntry<float> FactionIconSize;
        internal static ConfigEntry<float> FactionIconOpacity;
        internal static ConfigEntry<bool> ShowBossIcon;
        internal static ConfigEntry<Color> BossIconColor;
        internal static ConfigEntry<float> BossIconOpacity;
        internal static ConfigEntry<bool> BossIconGlow;
        internal static ConfigEntry<float> BossIconGlowStrength;
        internal static ConfigEntry<bool> OwnKillLogoEnabled;
        internal static ConfigEntry<OwnKillLogoPreset> OwnKillLogoPresetEntry;
        internal static ConfigEntry<string> OwnKillLogoFile;
        internal static ConfigEntry<float> OwnKillLogoOpacity;
        internal static ConfigEntry<Color> OwnKillLogoColor;

        internal static ConfigEntry<bool> ShowWeaponIcon;
        internal static ConfigEntry<WeaponIconPlacement> WeaponIconPlacementEntry;
        internal static ConfigEntry<float> WeaponIconHeight;
        internal static ConfigEntry<float> WeaponIconGap;
        internal static ConfigEntry<float> WeaponIconOpacity;
        internal static ConfigEntry<Color> WeaponIconColor;

        internal static ConfigEntry<bool> FeedBackdropEnabled;
        internal static ConfigEntry<float> FeedBackdropOpacity;
        internal static ConfigEntry<Color> FeedBackdropColor;

        internal static ConfigEntry<float> FeedAnchorX;
        internal static ConfigEntry<float> FeedAnchorY;
        internal static ConfigEntry<float> HitMarkerX;
        internal static ConfigEntry<float> HitMarkerY;
        internal static ConfigEntry<float> DamageAnchorX;
        internal static ConfigEntry<float> DamageAnchorY;
        internal static ConfigEntry<bool> HudCenterSnap;
        internal static ConfigEntry<float> HudSnapDistance;
        internal static ConfigEntry<bool> HudSafeAreaSnap;
        internal static ConfigEntry<bool> HudEditorCenterCrosshair;
        internal static ConfigEntry<bool> HudEditorGrid;
        internal static ConfigEntry<float> HudEditorGridSpacing;
        internal static ConfigEntry<bool> HudEditorGuideLines;
        internal static ConfigEntry<bool> ResetKillFeedPositionAction;
        internal static ConfigEntry<bool> ResetHitMarkerPositionAction;
        internal static ConfigEntry<bool> ResetDamagePositionAction;
        internal static ConfigEntry<bool> ResetHudPositionsAction;

        internal static ConfigEntry<int> MaxActiveDamageNumbers;
        internal static ConfigEntry<bool> UiAnimationFpsIndependent;
        internal static ConfigEntry<bool> DeveloperToolsEnabled;
        internal static ConfigEntry<bool> DebugLogging;
        internal static ConfigEntry<bool> DumpRuntimeAuditAction;

        internal static ConfigEntry<bool> HitSoundEnabled;
        internal static ConfigEntry<float> HitSoundMasterVolume;
        internal static ConfigEntry<bool> HitSoundBodyEnabled;
        internal static ConfigEntry<string> HitSoundBodyPresetEntry;
        internal static ConfigEntry<float> HitSoundBodyVolume;
        internal static ConfigEntry<float> HitSoundBodyPitchOffset;
        internal static ConfigEntry<bool> HitSoundArmorEnabled;
        internal static ConfigEntry<string> HitSoundArmorPresetEntry;
        internal static ConfigEntry<float> HitSoundArmorVolume;
        internal static ConfigEntry<float> HitSoundArmorPitchOffset;
        internal static ConfigEntry<bool> HitSoundHeadEnabled;
        internal static ConfigEntry<string> HitSoundHeadPresetEntry;
        internal static ConfigEntry<float> HitSoundHeadVolume;
        internal static ConfigEntry<float> HitSoundPitch;
        internal static ConfigEntry<float> HitSoundPitchVariation;
        internal static ConfigEntry<float> HitSoundHeadPitchOffset;
        internal static ConfigEntry<float> HitSoundStereoPan;
        internal static ConfigEntry<float> HitSoundDelay;
        internal static ConfigEntry<float> HitSoundMinInterval;
        internal static ConfigEntry<bool> HitSoundMuteScoped;
        internal static ConfigEntry<bool> PreviewBodyHitSoundAction;
        internal static ConfigEntry<bool> PreviewArmorHitSoundAction;
        internal static ConfigEntry<bool> PreviewHeadHitSoundAction;
        internal static ConfigEntry<bool> StopHitSoundPreviewAction;

        internal static ConfigEntry<bool> KillSoundEnabled;
        internal static ConfigEntry<string> KillSoundNormalPresetEntry;
        internal static ConfigEntry<string> KillSoundHeadshotPresetEntry;
        internal static ConfigEntry<string> KillSoundBossPresetEntry;
        internal static ConfigEntry<float> KillSoundMasterVolume;
        internal static ConfigEntry<float> KillSoundKillVolume;
        internal static ConfigEntry<bool> KillSoundHeadshotEnabled;
        internal static ConfigEntry<float> KillSoundHeadshotVolume;
        internal static ConfigEntry<bool> KillSoundBossEnabled;
        internal static ConfigEntry<float> KillSoundBossVolume;
        internal static ConfigEntry<float> KillSoundPitch;
        internal static ConfigEntry<float> KillSoundPitchVariation;
        internal static ConfigEntry<float> KillSoundHeadshotPitchOffset;
        internal static ConfigEntry<float> KillSoundBossPitchOffset;
        internal static ConfigEntry<float> KillSoundStereoPan;
        internal static ConfigEntry<float> KillSoundDelay;
        internal static ConfigEntry<float> KillSoundMinInterval;
        internal static ConfigEntry<bool> KillSoundMuteScoped;
internal static ConfigEntry<bool> PreviewNormalKillSoundAction;
        internal static ConfigEntry<bool> PreviewHeadshotKillSoundAction;
        internal static ConfigEntry<bool> PreviewBossKillSoundAction;
        internal static ConfigEntry<bool> StopKillSoundPreviewAction;

        internal static ConfigEntry<bool> KillEffectEnabled;
        internal static ConfigEntry<KillEffectPreset> KillEffectPresetEntry;
        internal static ConfigEntry<float> KillEffectDuration;
        internal static ConfigEntry<float> KillEffectSize;
        internal static ConfigEntry<float> KillEffectOpacity;
        internal static ConfigEntry<bool> KillEffectUsePresetColor;
        internal static ConfigEntry<Color> KillEffectColor;
        internal static ConfigEntry<bool> KillEffectGlow;
        internal static ConfigEntry<float> KillEffectGlowStrength;
        internal static ConfigEntry<bool> KillEffectScreenFlash;
        internal static ConfigEntry<float> KillEffectScreenFlashStrength;
        internal static ConfigEntry<bool> KillEffectHeadshotAccent;
        internal static ConfigEntry<bool> KillEffectBossAccent;
        internal static ConfigEntry<bool> KillEffectShowWhileScoped;
        internal static ConfigEntry<bool> KillEffectFollowHitMarker;
        internal static ConfigEntry<float> KillEffectX;
        internal static ConfigEntry<float> KillEffectY;
        internal static ConfigEntry<bool> PreviewKillEffectAction;

        internal static ConfigEntry<bool> PlayerStatusHudEnabled;
        internal static ConfigEntry<CompactHudPreset> PlayerStatusHudPreset;
        internal static ConfigEntry<float> PlayerStatusHudScale;
        internal static ConfigEntry<float> PlayerStatusHudOpacity;
        internal static ConfigEntry<bool> StatusIndependentElementLayout;
        internal static ConfigEntry<bool> ResetStatusElementLayoutAction;

        internal static ConfigEntry<float> StatusHealthX;
        internal static ConfigEntry<float> StatusHealthY;
        internal static ConfigEntry<float> StatusHealthScale;
        internal static ConfigEntry<float> StatusHealthBarX;
        internal static ConfigEntry<float> StatusHealthBarY;
        internal static ConfigEntry<float> StatusHealthBarScale;
        internal static ConfigEntry<float> StatusHealthValueX;
        internal static ConfigEntry<float> StatusHealthValueY;
        internal static ConfigEntry<float> StatusHealthValueScale;
        internal static ConfigEntry<float> StatusEnergyX;
        internal static ConfigEntry<float> StatusEnergyY;
        internal static ConfigEntry<float> StatusEnergyScale;
        internal static ConfigEntry<float> StatusHydrationX;
        internal static ConfigEntry<float> StatusHydrationY;
        internal static ConfigEntry<float> StatusHydrationScale;
        internal static ConfigEntry<float> StatusWeightX;
        internal static ConfigEntry<float> StatusWeightY;
        internal static ConfigEntry<float> StatusWeightScale;
        internal static ConfigEntry<float> StatusAmmoX;
        internal static ConfigEntry<float> StatusAmmoY;
        internal static ConfigEntry<float> StatusAmmoScale;
        internal static ConfigEntry<float> StatusAmmoCountX;
        internal static ConfigEntry<float> StatusAmmoCountY;
        internal static ConfigEntry<float> StatusAmmoCountScale;
        internal static ConfigEntry<float> StatusAmmoTypeX;
        internal static ConfigEntry<float> StatusAmmoTypeY;
        internal static ConfigEntry<float> StatusAmmoTypeScale;
        internal static ConfigEntry<float> StatusFireModeX;
        internal static ConfigEntry<float> StatusFireModeY;
        internal static ConfigEntry<float> StatusFireModeScale;
        internal static ConfigEntry<float> StatusGrenadeX;
        internal static ConfigEntry<float> StatusGrenadeY;
        internal static ConfigEntry<float> StatusGrenadeScale;
        internal static ConfigEntry<float> StatusWeaponNameX;
        internal static ConfigEntry<float> StatusWeaponNameY;
        internal static ConfigEntry<float> StatusWeaponNameScale;
        internal static ConfigEntry<float> StatusHoldBreathX;
        internal static ConfigEntry<float> StatusHoldBreathY;
        internal static ConfigEntry<float> StatusHoldBreathScale;
        internal static ConfigEntry<float> StatusHoldBreathOpacity;
        internal static ConfigEntry<bool> StatusShowHealth;
        internal static ConfigEntry<bool> StatusShowHealthBar;
        internal static ConfigEntry<bool> StatusShowHealthIcon;
        internal static ConfigEntry<bool> StatusShowHealthValue;
        internal static ConfigEntry<bool> StatusHealthOnlyWhenReduced;
        internal static ConfigEntry<bool> StatusShowAmmo;
        internal static ConfigEntry<bool> StatusShowFireMode;
        internal static ConfigEntry<bool> StatusShowGrenade;
        internal static ConfigEntry<bool> StatusShowHoldBreath;
        internal static ConfigEntry<bool> StatusHoldBreathSingleIcon;
        internal static ConfigEntry<bool> StatusHoldBreathOnlyWhenHolding;
        internal static ConfigEntry<string> AmmoCounterMode;
        internal static ConfigEntry<bool> StatusLowAmmoWarningEnabled;
        internal static ConfigEntry<float> StatusLowAmmoWarningThresholdPercent;
        internal static ConfigEntry<bool> StatusLowAmmoWarningSoundEnabled;
        internal static ConfigEntry<float> StatusLowAmmoWarningVolume;
        internal static ConfigEntry<bool> StatusShowMaxHealth;
        internal static ConfigEntry<bool> StatusShowWeight;
        internal static ConfigEntry<bool> StatusShowHydration;
        internal static ConfigEntry<bool> StatusShowEnergy;
        internal static ConfigEntry<bool> StatusShowWeaponName;
        internal static ConfigEntry<float> StatusHealthWarningPercent;
        internal static ConfigEntry<float> StatusHydrationWarningValue;
        internal static ConfigEntry<float> StatusEnergyWarningValue;
        internal static ConfigEntry<Color> StatusHealthColor;
        internal static ConfigEntry<Color> StatusHealthIconColor;
        internal static ConfigEntry<Color> StatusHealthWarningColor;
        internal static ConfigEntry<Color> StatusHydrationColor;
        internal static ConfigEntry<Color> StatusEnergyColor;

        internal static ConfigEntry<bool> StaminaHudEnabled;
        internal static ConfigEntry<bool> StaminaHudOnlyWhenConsumed;
        internal static ConfigEntry<bool> StaminaHudShowLabel;
        internal static ConfigEntry<bool> StaminaHudShowBar;
        internal static ConfigEntry<bool> StaminaHudShowNumber;
        internal static ConfigEntry<float> StaminaHudX;
        internal static ConfigEntry<float> StaminaHudY;
        internal static ConfigEntry<float> StaminaHudScale;
        internal static ConfigEntry<float> StaminaHudOpacity;
        internal static ConfigEntry<Color> StaminaHudColor;

        internal static ConfigEntry<bool> HideVanillaFireModeText;
        internal static ConfigEntry<bool> HideVanillaAmmoPanel;

        internal static ConfigEntry<bool> CurrentWeaponHudEnabled;
        internal static ConfigEntry<bool> CurrentWeaponHudShowName;
        internal static ConfigEntry<float> CurrentWeaponHudX;
        internal static ConfigEntry<float> CurrentWeaponHudY;
        internal static ConfigEntry<float> CurrentWeaponHudScale;
        internal static ConfigEntry<float> CurrentWeaponHudOpacity;
        internal static ConfigEntry<Color> CurrentWeaponHudColor;

        internal static ConfigEntry<bool> MagazineHudEnabled;
        internal static ConfigEntry<bool> MagazineHudShowFrame;
        internal static ConfigEntry<bool> MagazineHudShowBackground;
        internal static ConfigEntry<float> MagazineHudBackgroundOpacity;
        internal static ConfigEntry<bool> MagazineHudShowTitle;
        internal static ConfigEntry<bool> MagazineHudShowNumbers;
        internal static ConfigEntry<bool> MagazineHudShowEquipped;
        internal static ConfigEntry<bool> MagazineHudShowLooseAmmo;
        internal static ConfigEntry<float> MagazineHudEquippedX;
        internal static ConfigEntry<float> MagazineHudEquippedY;
        internal static ConfigEntry<float> MagazineHudEquippedScale;
        internal static ConfigEntry<float> MagazineHudLooseX;
        internal static ConfigEntry<float> MagazineHudLooseY;
        internal static ConfigEntry<float> MagazineHudLooseScale;
        internal static ConfigEntry<float> MagazineHudX;
        internal static ConfigEntry<float> MagazineHudY;
        internal static ConfigEntry<float> MagazineHudScale;
        internal static ConfigEntry<float> MagazineHudOpacity;
        internal static ConfigEntry<float> MagazineHudTitleOffsetX;
        internal static ConfigEntry<float> MagazineHudTitleOffsetY;
        internal static ConfigEntry<float> MagazineHudNumbersOffsetX;
        internal static ConfigEntry<float> MagazineHudNumbersOffsetY;
        internal static ConfigEntry<bool> ResetMagazineHudLayoutAction;

        internal static ConfigEntry<bool> WeaponShowMagazineCapacity;
        internal static ConfigEntry<bool> WeaponShowAmmoType;
        internal static ConfigEntry<bool> WeaponShowChamberAmmo;
        internal static ConfigEntry<bool> WeaponUseLeadingZeros;

        internal static ConfigEntry<bool> CrosshairEnabled;
        internal static ConfigEntry<CrosshairPreset> CrosshairPresetEntry;
        internal static ConfigEntry<Color> CrosshairColor;
        internal static ConfigEntry<float> CrosshairOpacity;
        internal static ConfigEntry<float> CrosshairScale;
        internal static ConfigEntry<float> CrosshairThickness;
        internal static ConfigEntry<float> CrosshairGap;
        internal static ConfigEntry<bool> CrosshairOutline;
        internal static ConfigEntry<float> CrosshairOutlineOpacity;
        internal static ConfigEntry<bool> CrosshairCenterDot;
        internal static ConfigEntry<float> CrosshairRotation;
        internal static ConfigEntry<float> CrosshairOffsetX;
        internal static ConfigEntry<float> CrosshairOffsetY;
        internal static ConfigEntry<bool> CrosshairShowWhileAds;
        internal static ConfigEntry<bool> CrosshairShowWhileScoped;
        internal static ConfigEntry<bool> CrosshairEnemyColorChangeEnabled;
        internal static ConfigEntry<Color> CrosshairEnemyHoverColor;
        internal static ConfigEntry<int> CrosshairFavoriteMask;
        internal static ConfigEntry<string> CrosshairImageFile;
        internal static ConfigEntry<bool> CrosshairCustomSaved;
        internal static ConfigEntry<Color> CrosshairSavedCustomColor;
        internal static ConfigEntry<float> CrosshairSavedCustomOpacity;
        internal static ConfigEntry<float> CrosshairSavedCustomScale;
        internal static ConfigEntry<float> CrosshairSavedCustomThickness;
        internal static ConfigEntry<float> CrosshairSavedCustomGap;
        internal static ConfigEntry<bool> CrosshairSavedCustomOutline;
        internal static ConfigEntry<float> CrosshairSavedCustomOutlineOpacity;
        internal static ConfigEntry<bool> CrosshairSavedCustomCenterDot;
        internal static ConfigEntry<float> CrosshairSavedCustomRotation;
        internal static ConfigEntry<bool> PreviewCrosshairAction;
        internal static ConfigEntry<bool> SaveCustomCrosshairAction;
        internal static ConfigEntry<bool> LoadCustomCrosshairAction;
        internal static ConfigEntry<bool> ResetCrosshairAction;

        internal static ConfigEntry<bool> RaidCompassEnabled;
        internal static ConfigEntry<bool> CompassKeyRevealEnabled;
        internal static ConfigEntry<bool> CompassHoldToShow;
        internal static ConfigEntry<KeyCode> CompassRevealKey;
        internal static ConfigEntry<float> CompassRevealDuration;
        internal static ConfigEntry<CompassVisualStyle> CompassStyle;
        internal static ConfigEntry<bool> CompassAutoFlipVerticalLayout;
        internal static ConfigEntry<CompassInfoSide> CompassManualInfoSide;
        internal static ConfigEntry<CompassFocusFrameStyle> CompassFocusFrameStyleSetting;
        internal static ConfigEntry<float> RaidCompassScale;
        internal static ConfigEntry<float> RaidCompassOpacity;
        internal static ConfigEntry<float> CompassWidth;
        internal static ConfigEntry<float> CompassFieldOfView;
        internal static ConfigEntry<bool> CompassShowExtracts;
        internal static ConfigEntry<bool> CompassShowTransits;
        internal static ConfigEntry<bool> CompassShowQuests;
        internal static ConfigEntry<bool> CompassShowAirdrops;
        internal static ConfigEntry<bool> CompassShowBtr;
        internal static ConfigEntry<bool> CompassShowTrain;
        internal static ConfigEntry<bool> CompassShowDistances;
        internal static ConfigEntry<bool> CompassShowMarkerNames;
        internal static ConfigEntry<float> CompassQuestMarkerNameSize;
        internal static ConfigEntry<float> CompassExtractMarkerNameSize;
        internal static ConfigEntry<float> CompassTransitMarkerNameSize;
        internal static ConfigEntry<float> CompassArcFocusAngle;
        internal static ConfigEntry<float> CompassArcMarkerSpacing;
        internal static ConfigEntry<float> CompassArcLaneSpacing;
        internal static ConfigEntry<float> CompassFocusRailFocusAngle;
        internal static ConfigEntry<float> CompassFocusRailLength;
        internal static ConfigEntry<float> CompassFocusRailMarkerSpacing;
        internal static ConfigEntry<bool> CompassFocusRailShowDistance;
        internal static ConfigEntry<bool> CompassFocusRailShowFocusName;
        internal static ConfigEntry<bool> CompassFocusRailShowVerticalDelta;
        internal static ConfigEntry<bool> CompassFocusRailStackNearbyMarkers;
        internal static ConfigEntry<bool> CompassFocusRailShowEdgeIndicators;
        internal static ConfigEntry<int> CompassMaxMarkers;
        internal static ConfigEntry<float> CompassRefreshInterval;
        internal static ConfigEntry<Color> CompassColor;
        internal static ConfigEntry<Color> CompassExtractColor;
        internal static ConfigEntry<Color> CompassTransitColor;
        internal static ConfigEntry<Color> CompassQuestColor;

        internal static ConfigEntry<bool> RaidLocationBannerEnabled;
        internal static ConfigEntry<float> RaidLocationBannerDuration;
        internal static ConfigEntry<float> RaidLocationBannerX;
        internal static ConfigEntry<float> RaidLocationBannerY;
        internal static ConfigEntry<float> RaidLocationBannerScale;
        internal static ConfigEntry<float> RaidLocationBannerOpacity;
        internal static ConfigEntry<Color> RaidLocationBannerColor;
        internal static ConfigEntry<bool> RaidLocationQuestDisplayEnabled;
        internal static ConfigEntry<bool> RaidLocationQuestCountEnabled;
        internal static ConfigEntry<bool> RaidLocationBossDisplayEnabled;
        internal static ConfigEntry<bool> RaidLocationBossCountEnabled;

        internal static ConfigEntry<bool> BtrPassengerHudEnabled;
        internal static ConfigEntry<float> BtrPassengerHudX;
        internal static ConfigEntry<float> BtrPassengerHudY;
        internal static ConfigEntry<float> BtrPassengerHudScale;
        internal static ConfigEntry<float> BtrPassengerHudOpacity;

        internal static ConfigEntry<float> PlayerStatusHudX;
        internal static ConfigEntry<float> PlayerStatusHudY;
        internal static ConfigEntry<float> RaidCompassX;
        internal static ConfigEntry<float> RaidCompassY;
        internal static ConfigEntry<bool> ResetPlayerStatusPositionAction;
        internal static ConfigEntry<bool> ResetRaidCompassPositionAction;

        internal static ConfigEntry<float> UiMainWindowX;
        internal static ConfigEntry<float> UiMainWindowY;
        internal static ConfigEntry<float> UiMainWindowWidth;
        internal static ConfigEntry<float> UiMainWindowHeight;
        internal static ConfigEntry<float> UiSidebarWidth;
        internal static ConfigEntry<float> UiValueColumnWidth;
        internal static ConfigEntry<float> UiHudPanelX;
        internal static ConfigEntry<float> UiHudPanelY;
        internal static ConfigEntry<float> UiHudPanelWidth;
        internal static ConfigEntry<float> UiHudPanelHeight;
        internal static ConfigEntry<Color> UiInterfaceTint;
        internal static ConfigEntry<float> UiFontScale;
        internal static ConfigEntry<bool> UiReduceMotion;
        internal static ConfigEntry<string> UiFontName;
        internal static ConfigEntry<string> UiNavigationPlacement;
        internal static ConfigEntry<string> UiFavoriteSettings;

        private sealed class ConfigurationManagerAttributes
        {
            public Action<ConfigEntryBase> CustomDrawer;
            public string Category;
            public string Description;
            public string DispName;
            public int? Order;
            public bool? IsAdvanced;
            public bool? Browsable = false;
            public bool? StandaloneBrowsable = true;
            public SettingsMajorCategoryId? StandaloneMajorCategory = null;
            public string StandaloneSubcategoryId = null;
            public string StandaloneCategoryKey = null;
            public string StandaloneSubcategoryLabelKey = null;
            public string StandaloneSubcategoryLabel = null;
            public int? StandaloneSubcategoryOrder = null;
        }

        private static ConfigurationManagerAttributes Ui(int order, bool advanced = false)
        {
            return new ConfigurationManagerAttributes
            {
                Order = order,
                IsAdvanced = advanced,
                Browsable = false,
                StandaloneBrowsable = true
            };
        }

        private static ConfigurationManagerAttributes HiddenUi()
        {
            return new ConfigurationManagerAttributes
            {
                Browsable = false,
                StandaloneBrowsable = false,
                IsAdvanced = true,
                Order = -10000
            };
        }

        private static ConfigurationManagerAttributes HealthHudUi(int order, string displayName = null)
        {
            return new ConfigurationManagerAttributes
            {
                Order = order,
                IsAdvanced = false,
                Browsable = false,
                StandaloneBrowsable = true,
                StandaloneMajorCategory = SettingsMajorCategoryId.TacticalHud,
                StandaloneSubcategoryId = "health",
                StandaloneCategoryKey = "13. Compact HUD",
                StandaloneSubcategoryLabelKey = "hud.health.label",
                StandaloneSubcategoryLabel = "Health",
                StandaloneSubcategoryOrder = 22,
                DispName = displayName
            };
        }

        private static ConfigurationManagerAttributes BreathBarUi(int order)
        {
            return new ConfigurationManagerAttributes
            {
                Order = order,
                IsAdvanced = false,
                Browsable = false,
                StandaloneBrowsable = true,
                StandaloneMajorCategory = SettingsMajorCategoryId.TacticalHud,
                StandaloneSubcategoryId = "breath_bar",
                StandaloneCategoryKey = "13. Compact HUD",
                StandaloneSubcategoryLabelKey = "hud.hold_breath.label",
                StandaloneSubcategoryLabel = "Breath Bar",
                StandaloneSubcategoryOrder = 25
            };
        }

        private static ConfigurationManagerAttributes PositionUi(int order, string displayName)
        {
            return new ConfigurationManagerAttributes
            {
                Order = order,
                IsAdvanced = false,
                Browsable = false,
                StandaloneBrowsable = true
            };
        }

        private static ConfigurationManagerAttributes ManualCompassSideUi(int order, bool advanced = false)
        {
            return new ConfigurationManagerAttributes
            {
                Order = order,
                IsAdvanced = advanced,
                Browsable = false,
                StandaloneBrowsable = CompassAutoFlipVerticalLayout != null && !CompassAutoFlipVerticalLayout.Value
            };
        }

        private static ConfigurationManagerAttributes ArcUi(int order, bool advanced = false)
        {
            return new ConfigurationManagerAttributes
            {
                Order = order,
                IsAdvanced = advanced,
                Browsable = false,
                StandaloneBrowsable = CompassStyle != null && CompassStyle.Value == CompassVisualStyle.Arc
            };
        }

        private static ConfigurationManagerAttributes FocusRailUi(int order, bool advanced = false)
        {
            return new ConfigurationManagerAttributes
            {
                Order = order,
                IsAdvanced = advanced,
                Browsable = false,
                StandaloneBrowsable = CompassStyle != null && CompassStyle.Value == CompassVisualStyle.FocusRail
            };
        }
    }
}
