using System.Reflection;
using CommonAssets.Scripts.Game;
using EFT;
using EFT.Airdrop;
using EFT.Interactive;
using EFT.UI;
using SPTushonka.Reflection.Patching;
using static Dizzlow.ImpactCue.ImpactPatch;

namespace Dizzlow.ImpactCue;

internal static class RaidRuntimePatcher
{
    internal static void Apply()
    {
        HudTelemetryRuntime.SetGameWorldStartedHookAvailable(Install<ImpactCueRaidStart>(typeof(GameWorld), "OnGameStarted"));
        Install<ImpactCueRaidEnd>(typeof(GameWorld), nameof(GameWorld.Dispose));
        HudTelemetryRuntime.SetBattleUiShowHookAvailable(Install<ImpactCueBattleScreen>(typeof(EftBattleUIScreen), "Show", typeof(GamePlayerOwner)));
        HudTelemetryRuntime.SetAirdropLandingHookAvailable(Install<ImpactCueLanding>(typeof(ClientAirDrop), "CloseParachute"));
        HudTelemetryRuntime.SetTransitTimerUiHookAvailable(Install<ImpactCueTransit>(typeof(ExtractionTimersPanel), "SetTransits"));
        Install<ImpactCueTrigger>(typeof(TriggerWithId), "Awake");
        Install<ImpactCueTrigger>(typeof(ExperienceTrigger), "Awake");
        Install<ImpactCueExits>(typeof(ExfiltrationController), "InitAllExfiltrationPoints");
        Install<ImpactCuePanels>(typeof(EftBattleUIScreen), "UpdatePanelsVisibility");
        Install<ImpactCueFireMode>(typeof(EftBattleUIScreen), "ShowFireMode");
    }

    private sealed class ImpactCueRaidStart : ImpactPatch
    {
        [PatchPostfix]
        private static void Postfix(GameWorld __instance) => HudTelemetryRuntime.NotifyGameWorldStarted(__instance);
    }

    private sealed class ImpactCueRaidEnd : ImpactPatch
    {
        [PatchPrefix]
        private static void Prefix(GameWorld __instance)
        {
            try { HudTelemetryRuntime.NotifyGameWorldDisposing(__instance); }
            catch (System.Exception ex) { Plugin.Log?.LogWarning("Raid cleanup: " + ex.Message); }
        }
    }

    private sealed class ImpactCueBattleScreen : ImpactPatch
    {
        [PatchPostfix]
        private static void Postfix(object __instance) => HudTelemetryRuntime.NotifyBattleUiShown(__instance);
    }

    private sealed class ImpactCuePanels : ImpactPatch
    {
        [PatchPostfix]
        private static void Postfix(object __instance)
        {
            VanillaHudController.Bind(__instance);
        }
    }

    private sealed class ImpactCueFireMode : ImpactPatch
    {
        [PatchPrefix]
        private static bool Prefix() => RaidReadout.Hidden || !Plugin.ImpactCueEnabled.Value || !Plugin.HideVanillaFireModeText.Value;
    }

    private sealed class ImpactCueLanding : ImpactPatch
    {
        [PatchPostfix]
        private static void Postfix(ClientAirDrop __instance) =>
            HudTelemetryRuntime.NotifyAirdropLanded((object)__instance?._syncObject ?? __instance);
    }

    private sealed class ImpactCueTrigger : ImpactPatch
    {
        [PatchPostfix]
        private static void Postfix(TriggerWithId __instance) => HudTelemetryRuntime.NotifyQuestTriggerRegistered(__instance);
    }

    private sealed class ImpactCueTransit : ImpactPatch
    {
        [PatchPostfix]
        private static void Postfix(Il2CppSystem.Collections.Generic.IEnumerable<TransitPoint> __0, bool __1) =>
            HudTelemetryRuntime.NotifyTransitTimerPoints(__0, __1);
    }

    private sealed class ImpactCueExits : ImpactPatch
    {
        [PatchPostfix]
        private static void Postfix(ExfiltrationController __instance, MethodBase __originalMethod) =>
            RaidRuntimeData.CaptureAfterExfilInitialization(__instance, __originalMethod);
    }
}
