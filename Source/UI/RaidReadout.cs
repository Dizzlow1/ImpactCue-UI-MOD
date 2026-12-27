using System;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal static class RaidReadout
{
    private static int _kills, _shots;
    private static int _lastKills = -1, _lastShots = -1;
    private static float _nextBuffs;
    internal static bool Hidden { get; private set; }
    internal static float IncomingUntil { get; private set; }
    internal static Vector3 Source { get; private set; }
    internal static string Buffs { get; private set; } = "";
    internal static string Counters { get; private set; } = "";

    internal static void Reset()
    {
        _kills = _shots = 0;
        _lastKills = _lastShots = -1;
        _nextBuffs = IncomingUntil = 0f;
        Buffs = Counters = "";
        Hidden = false;
    }

    internal static void Killed() => _kills++;
    internal static void Fired() => _shots++;

    internal static void Incoming(Vector3 direction)
    {
        Source = -direction;
        IncomingUntil = Time.unscaledTime + 1f;
    }

    internal static void Poll()
    {
        var hotkey = Plugin.HudToggleKey.Value;
        if (hotkey != KeyCode.None && hotkey != Plugin.StandaloneSettingsHotkey.Value &&
            !HudEditInputBlocker.Active && Input.GetKeyDown(hotkey))
            Hidden = !Hidden;

        var kills = Plugin.ShowRaidKills.Value ? _kills : -1;
        var shots = Plugin.ShowShots.Value ? _shots : -1;
        if (kills != _lastKills || shots != _lastShots)
        {
            _lastKills = kills;
            _lastShots = shots;
            Counters = Format(kills, shots);
        }
        if (!Plugin.ShowBuffs.Value || Hidden)
        {
            Buffs = "";
            return;
        }
        var now = Time.unscaledTime;
        if (now < _nextBuffs) return;
        _nextBuffs = now + 1f;
        Buffs = "";
        try
        {
            var effects = HudTelemetryRuntime.ArmorHudPlayer?.ActiveHealthController?.ActiveBuffsNames();
            if (effects == null || effects.Length == 0) return;
            var labels = new System.Collections.Generic.List<string>(effects.Length);
            foreach (var name in effects)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                var text = CombatIntrospection.LocalizeHudText(name);
                labels.Add(string.IsNullOrWhiteSpace(text) ? name : text);
            }
            Buffs = string.Join("  /  ", labels);
        }
        catch (Exception ex) { Plugin.Debug("Buffs: " + ex.Message); }
    }

    internal static string Format(int kills, int shots)
    {
        var text = kills >= 0 ? $"KILLS  {kills}" : "";
        if (shots >= 0)
            text += (text.Length > 0 ? "     " : "") + $"SHOTS  {shots}";
        return text;
    }
}

internal static partial class ImpactGui
{
    private static GUIStyle _statsStyle;

    private static void DrawRaidReadout(bool editing, bool previewing)
    {
        if (!Plugin.IncomingDirection.Value && !Plugin.ShowRaidKills.Value && !Plugin.ShowShots.Value && !Plugin.ShowBuffs.Value) return;
        if (!previewing && !HudTelemetryRuntime.CanRenderTacticalHudNow) return;
        if (Plugin.IncomingDirection.Value && (previewing || Time.unscaledTime < RaidReadout.IncomingUntil))
        {
            var camera = CrosshairTargetDetector.ResolveCamera();
            if (previewing || camera != null)
            {
                var local = previewing ? new Vector3(-1, 0, 1) : camera.transform.InverseTransformDirection(RaidReadout.Source);
                var angle = ImpactCore.Bearing(local.x, local.z);
                if (float.IsFinite(angle))
                {
                    var radius = Mathf.Clamp(Screen.height * 0.13f, 58f, 320f);
                    var pivot = new Vector2(Screen.width * .5f, Screen.height * .5f);
                    var fade = previewing ? 1f : Mathf.Clamp01((RaidReadout.IncomingUntil - Time.unscaledTime) * 3f);
                    for (var i = -4; i <= 4; i++)
                    {
                        var a = angle + i * 4f;
                        var offset = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), -Mathf.Cos(a * Mathf.Deg2Rad));
                        var color = WithAlpha(new Color(1f, .38f, .18f), fade * (1f - Mathf.Abs(i) * .14f));
                        DrawRotatedBar(pivot + offset * radius, radius * .075f, Mathf.Max(3f, radius * .03f), a, color);
                    }
                }
            }
        }
        if (!Plugin.ShowRaidKills.Value && !Plugin.ShowShots.Value && !Plugin.ShowBuffs.Value) return;
        var text = previewing ? RaidReadout.Format(Plugin.ShowRaidKills.Value ? 4 : -1, Plugin.ShowShots.Value ? 76 : -1) : RaidReadout.Counters;
        var effects = previewing && Plugin.ShowBuffs.Value ? "Propital  /  SJ6" : RaidReadout.Buffs;
        if (text.Length == 0 && effects.Length == 0) return;

        var s = GetScreenScale() * Plugin.GlobalHudScale.Value * Plugin.StatsScale.Value;
        _statsStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, clipping = TextClipping.Clip,
            wordWrap = false, richText = false
        };
        _statsStyle.fontSize = Mathf.RoundToInt(14f * s);
        MeasureContent.text = text;
        var w = _statsStyle.CalcSize(MeasureContent).x;
        MeasureContent.text = effects;
        w = Mathf.Min(Screen.width * .48f, Mathf.Max(w, _statsStyle.CalcSize(MeasureContent).x) + 28f * s);
        var height = (text.Length > 0 && effects.Length > 0 ? 52f : 30f) * s;
        var x = Mathf.Min(Screen.width * Plugin.StatsX.Value, Screen.width - w);
        var y = Mathf.Min(Screen.height * Plugin.StatsY.Value, Screen.height - height);
        var bounds = new Rect(x, y, w, height);
        DrawSolid(bounds, WithAlpha(new Color(.045f, .055f, .06f), .78f));
        DrawSolid(new Rect(x, y, 3f * s, height), WithAlpha(new Color(.99f, .72f, .32f), 1f));
        var row = new Rect(x + 12f * s, y + 3f * s, w - 16f * s, 24f * s);
        if (text.Length > 0)
        {
            DrawLabelWithShadow(row, text, _statsStyle, WithAlpha(Color.white, 1f), 1f, s);
            row.y += 22f * s;
        }
        if (effects.Length > 0)
            DrawLabelWithShadow(row, effects, _statsStyle, WithAlpha(new Color(.57f, .94f, .78f), 1f), 1f, s);
        if (editing)
        {
            HandleRaidStatsDrag(bounds);
            DrawEditOutline(bounds, s);
        }
    }
}
