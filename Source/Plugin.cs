using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.dizzlow.impactcue";
        public const string PluginName = "ImpactCue-UI-MOD";
        public const string PluginVersion = "2.0.3";

        internal static ManualLogSource Log;
        internal static Plugin Instance;

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            FactionIconResolver.Initialize();
            BossIconResolver.Initialize();
            OwnKillLogoManager.Initialize();
            CustomFactionIconManager.Initialize();
            ImpactGui.PreloadTacticalIcons();
            Logger.LogInfo("Faction icon validation active: strict USEC/BEAR/SCAV matching with bounded per-raid discovery.");

            KillSoundManager.EnsureCustomSoundDirectory();
            var configSnapshot = NormalizeLegacyPresetNamesAndReadConfigSnapshot();
            BindConfiguration();
            HudPerformanceDiagnostics.Reset();
            BindArmorZoneHud();
            ArmorZoneHud.LoadTextures();
            WeaponIconRegistry.Initialize();
            InitializeLocalization();
            MigrateLegacyConfig(configSnapshot);
            InitializeExternalConfigSync();
            ImpactGui.PreloadCrosshairResources();
            ExternalCrosshairManager.Initialize();
            OwnKillLogoManager.PreloadConfiguredTexture();
            CustomFactionIconManager.PreloadConfiguredTextures();
            ExternalCrosshairManager.PreloadConfiguredTexture();

            KillSoundManager.Initialize(gameObject);
            HitSoundManager.Initialize(gameObject);
            LowAmmoWarningManager.Initialize(gameObject);
            KillSoundManager.PreloadConfiguredPresets();
            HitSoundManager.PreloadConfiguredPresets();
            CombatRuntime.Reset();
            HudTelemetryRuntime.Reset();
            RaidRuntimeData.Reset();
            _harmony = new Harmony(PluginGuid);
            CombatPatcher.Apply(_harmony);
            RaidRuntimePatcher.Apply(_harmony);
            HudEditInputBlocker.Apply(_harmony);
            FikaCompatibility.Initialize(_harmony);

            Logger.LogInfo("ImpactCue 2.0.3 loaded. Armor/flesh hit audio, combat feedback, tactical HUD, and raid compass are active.");
        }

        private void Update()
        {
            UpdateExternalConfigSync();
            StandaloneSettingsWindow.PollHotkey();
            HudEditInputBlocker.Update();
            ProcessPendingHudSettingsNavigation();
            UpdateRaidCompassKeyReveal();
            KillSoundManager.Update();
            HitSoundManager.Update();
            using (HudPerformanceDiagnostics.MeasureUpdate(HudPerformanceDiagnostics.Metric.FikaUpdate))
                FikaCompatibility.Update();
            using (HudPerformanceDiagnostics.MeasureUpdate(HudPerformanceDiagnostics.Metric.TelemetryUpdate))
                HudTelemetryRuntime.Update();
            using (HudPerformanceDiagnostics.MeasureUpdate(HudPerformanceDiagnostics.Metric.LowAmmoWarningUpdate))
                LowAmmoWarningManager.Update();
            using (HudPerformanceDiagnostics.MeasureUpdate(HudPerformanceDiagnostics.Metric.ArmorZoneUpdate))
                ArmorZoneHud.Update();
            using (HudPerformanceDiagnostics.MeasureUpdate(HudPerformanceDiagnostics.Metric.FactionDiscoveryUpdate))
                FactionIconResolver.UpdateDiscovery();
        }

        private void LateUpdate()
        {
            HudEditInputBlocker.LateUpdate();
        }

        private void OnDestroy()
        {
            HudPerformanceDiagnostics.Reset();
            CombatRuntime.Reset();
            ArmorHitIconRenderer.Shutdown();
            ArmorZoneHud.Shutdown();
            ImpactGui.ReleaseCrosshairResources();
            ImpactGui.ReleaseTacticalIconResources();
            ImpactGui.ReleaseRaidCompassResources();
            ImpactGui.ReleaseBtrPassengerHudResources();
            ImpactGui.ReleaseRaidLocationBannerResources();
            TargetIdentityIcons.Shutdown();
            WeaponIconRegistry.Shutdown();
            OwnKillLogoManager.Shutdown();
            CustomFactionIconManager.Shutdown();
            ImpactGui.ReleaseKillFeedFontResources();
            ImpactGui.ReleaseStripTextures();
            BossIconResolver.Shutdown();
            FactionIconResolver.Shutdown();
            ExternalCrosshairManager.Release();
            StandaloneSettingsWindow.Shutdown();
            HudEditInputBlocker.Shutdown();
            UnbindConfigurationEvents();
            HudTelemetryRuntime.Reset();
            RaidRuntimeData.Reset();
            LowAmmoWarningManager.Shutdown();
            HitSoundManager.Shutdown();
            KillSoundManager.Shutdown();
            FikaCompatibility.Shutdown();
            LocalizationManager.Shutdown();
            try { _harmony?.UnpatchSelf(); } catch { }
            _harmony = null;
            Instance = null;
            Log = null;
        }

        private void OnGUI()
        {
            StandaloneSettingsWindow.HandleHotkeyEvent();
            StandaloneSettingsWindow.HandleNumericInputEvent();
            using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.HudDrawTotal))
                ImpactGui.Draw();
            StandaloneSettingsWindow.Draw();
        }
    }
}
