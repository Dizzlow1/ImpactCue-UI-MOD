using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        private static void DrawRuntimeAuditButton(ConfigEntryBase entry)
        {
            if (DeveloperToolsEnabled == null || !DeveloperToolsEnabled.Value)
                return;

            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("runtime_audit.dump", "DUMP RUNTIME AUDIT"),
                    StandaloneSettingsWindow.ActionButtonKind.Standard,
                    38f,
                    "runtime:audit"))
                return;

            RaidRuntimeData.WriteAuditNow();
            SettingsUiDiagnostics.LogSnapshot();
            HudPerformanceDiagnostics.LogSnapshot();
            if (entry != null)
                entry.BoxedValue = false;
        }
    }
}
