using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        private static void DrawPreviewFleshHitSoundButton(ConfigEntryBase entry)
        {
            var preset = HitSoundBodyPresetEntry != null ? HitSoundBodyPresetEntry.Value : "Bright Pop";
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.body_hit_sound", "PLAY FLESH HIT SAMPLE") + " - " + preset,
                    StandaloneSettingsWindow.ActionButtonKind.Preview, 40f, "preview:body-hit"))
                return;

            HitSoundManager.Preview(HitSoundVariant.Flesh);
            entry.BoxedValue = false;
        }

        private static void DrawPreviewArmorHitSoundButton(ConfigEntryBase entry)
        {
            var preset = HitSoundArmorPresetEntry != null ? HitSoundArmorPresetEntry.Value : "Pulse Strike";
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.armor_hit_sound", "PLAY ARMOR HIT SAMPLE") + " - " + preset,
                    StandaloneSettingsWindow.ActionButtonKind.Preview, 40f, "preview:armor-hit"))
                return;

            HitSoundManager.Preview(HitSoundVariant.Armor);
            entry.BoxedValue = false;
        }

        private static void DrawPreviewHeadHitSoundButton(ConfigEntryBase entry)
        {
            var preset = HitSoundHeadPresetEntry != null ? HitSoundHeadPresetEntry.Value : "Sharp Confirm";
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.head_hit_sound", "PLAY HEAD HIT SAMPLE") + " - " + preset,
                    StandaloneSettingsWindow.ActionButtonKind.Preview, 40f, "preview:head-hit"))
                return;

            HitSoundManager.Preview(HitSoundVariant.Head);
            entry.BoxedValue = false;
        }

        private static void DrawStopHitSoundPreviewButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.stop_hit_sound", "STOP HIT SOUND SAMPLE"),
                    StandaloneSettingsWindow.ActionButtonKind.Stop, 38f, "preview:stop-hit"))
                return;

            HitSoundManager.StopPreview();
            entry.BoxedValue = false;
        }

        private static void DrawPreviewNormalKillSoundButton(ConfigEntryBase entry)
        {
            var preset = KillSoundNormalPresetEntry != null ? KillSoundNormalPresetEntry.Value : "Heavy Confirm";
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.normal_sound", "PLAY NORMAL SAMPLE") + " - " + preset,
                    StandaloneSettingsWindow.ActionButtonKind.Preview, 40f, "preview:kill-normal"))
                return;

            KillSoundManager.Preview(KillSoundVariant.Normal);
            entry.BoxedValue = false;
        }

        private static void DrawPreviewHeadshotKillSoundButton(ConfigEntryBase entry)
        {
            var preset = KillSoundHeadshotPresetEntry != null ? KillSoundHeadshotPresetEntry.Value : "Sharp Confirm";
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.headshot_sound", "PLAY HEADSHOT SAMPLE") + " - " + preset,
                    StandaloneSettingsWindow.ActionButtonKind.Preview, 40f, "preview:kill-headshot"))
                return;

            KillSoundManager.Preview(KillSoundVariant.Headshot);
            entry.BoxedValue = false;
        }

        private static void DrawPreviewBossKillSoundButton(ConfigEntryBase entry)
        {
            var preset = KillSoundBossPresetEntry != null ? KillSoundBossPresetEntry.Value : "Heavy Confirm";
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.boss_sound", "PLAY BOSS SAMPLE") + " - " + preset,
                    StandaloneSettingsWindow.ActionButtonKind.Preview, 40f, "preview:kill-boss"))
                return;

            KillSoundManager.Preview(KillSoundVariant.Boss);
            entry.BoxedValue = false;
        }

        private static void DrawStopKillSoundPreviewButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.stop_sound", "STOP SOUND SAMPLE"),
                    StandaloneSettingsWindow.ActionButtonKind.Stop, 38f, "preview:stop-kill"))
                return;

            KillSoundManager.StopPreview();
            entry.BoxedValue = false;
        }

        private static void DrawPreviewKillEffectButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.kill_effect", "PREVIEW KILL EFFECT"),
                    StandaloneSettingsWindow.ActionButtonKind.Preview, 40f, "preview:kill-effect"))
                return;

            CombatRuntime.PreviewKillEffect();
            StandaloneSettingsWindow.ShowKillEffectPreviewOverlay();
            entry.BoxedValue = false;
        }
    }
}
