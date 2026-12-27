using BepInEx;
using BepInEx.Unity.IL2CPP;
using BepInEx.Logging;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("com.sptushonka.core")]
    public sealed partial class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.dizzlow.impactcue";
        public const string PluginName = "ImpactCue-UI-MOD";
        public const string PluginVersion = "2.0.5";

        internal new static ManualLogSource Log;
        private ManualLogSource Logger => base.Log;
        internal ImpactCueBehaviour Host;
        internal GameObject gameObject => Host.gameObject;
        internal static Plugin Instance;

        public override void Load()
        {
            if (ImpactCore.HandRatio(1f, 2f, 0f) != 0.5f)
                throw new System.InvalidOperationException("ImpactCue.Core version mismatch");
            Instance = this;
            Log = Logger;
            Host = AddComponent<ImpactCueBehaviour>();
            Host.enabled = false;

            FactionIconResolver.Initialize();
            BossIconResolver.Initialize();
            OwnKillLogoManager.Initialize();
            CustomFactionIconManager.Initialize();
            ImpactGui.PreloadTacticalIcons();

            KillSoundManager.EnsureCustomSoundDirectory();
            var configSnapshot = ReadUpgradeSnapshot(Config.ConfigFilePath);
            var saveOnChange = Config.SaveOnConfigSet;
            Config.SaveOnConfigSet = false;
            try
            {
                BindConfiguration();
                HudPerformanceDiagnostics.Reset();
                BindArmorZoneHud();
                ArmorZoneHud.LoadTextures();
                WeaponIconRegistry.Initialize();
                InitializeLocalization();
                MigrateLegacyConfig(configSnapshot);
                Config.Save();
            }
            finally
            {
                Config.SaveOnConfigSet = saveOnChange;
            }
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
            CombatPatcher.Apply();
            RaidRuntimePatcher.Apply();
            HudEditInputBlocker.Apply();
            FikaCompatibility.Initialize();
            ModulePatch.Summarise("ImpactCue");

            Host.enabled = true;
            Logger.LogInfo($"ImpactCue {PluginVersion} loaded.");
        }

        internal void Update()
        {
            UpdateExternalConfigSync();
            StandaloneSettingsWindow.PollHotkey();
            RaidReadout.Poll();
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

        internal void LateUpdate()
        {
            HudEditInputBlocker.LateUpdate();
        }

        internal void OnDestroy()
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
            ImpactPatch.Release();
            Instance = null;
            Log = null;
        }

        internal void OnGUI()
        {
            StandaloneSettingsWindow.HandleHotkeyEvent();
            StandaloneSettingsWindow.HandleNumericInputEvent();
            using (HudPerformanceDiagnostics.MeasureDraw(HudPerformanceDiagnostics.Metric.HudDrawTotal))
                ImpactGui.Draw();
            StandaloneSettingsWindow.Draw();
        }
    }

    public sealed class ImpactCueBehaviour : MonoBehaviour
    {
        public ImpactCueBehaviour(System.IntPtr pointer) : base(pointer) { }
        private void Update() => Plugin.Instance?.Update();
        private void LateUpdate() => Plugin.Instance?.LateUpdate();
        private void OnGUI() => Plugin.Instance?.OnGUI();
        private void OnDestroy() => Plugin.Instance?.OnDestroy();
    }
}
