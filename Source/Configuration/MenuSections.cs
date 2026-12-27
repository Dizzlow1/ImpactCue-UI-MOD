namespace Dizzlow.ImpactCue;

internal static class MenuSections
{
    internal static readonly SettingsMajorCategoryId[] Order =
    {
        SettingsMajorCategoryId.Favorites,
        SettingsMajorCategoryId.General,
        SettingsMajorCategoryId.Combat,
        SettingsMajorCategoryId.KillFeed,
        SettingsMajorCategoryId.Audio,
        SettingsMajorCategoryId.TacticalHud,
        SettingsMajorCategoryId.Advanced,
    };

    internal static int Index(SettingsMajorCategoryId id)
    {
        var slot = System.Array.IndexOf(Order, id);
        return slot < 0 ? Order.Length : slot;
    }

    internal static string Aliases(string tab)
    {
        if (string.IsNullOrEmpty(tab)) return string.Empty;
        if (tab.StartsWith("crosshair_", System.StringComparison.Ordinal)) return "クロスヘア 照準 レティクル crosshair";
        if (tab.StartsWith("compass_", System.StringComparison.Ordinal)) return "レイドコンパス 方角 方位 ナビ compass";
        if (tab.StartsWith("kill_feed", System.StringComparison.Ordinal)) return "キルフィード キルログ 討伐 kill feed";
        return tab switch
        {
            "hud_general" or "hud_appearance" or "hud_elements" or "default_hud" or "health" =>
                "体力 HP 残弾 タクティカルHUD コンパクトHUD Tactical HUD Compact HUD",
            "magazine_hud" => "予備弾 バラ弾 マガジン MAGS",
            "armor_zones" => "装甲 耐久 プレート アーマー状態",
            "raid_stats" => "射撃数 弾数 キル数 発射数 バフ",
            "hud_position" => "位置 配置 編集 移動 ガイド グリッド",
            _ => string.Empty
        };
    }

    internal static SettingsMajorCategoryId Route(SettingsMajorCategoryId major, string tab)
    {
        if (tab == "raid_stats") return SettingsMajorCategoryId.General;
        return major switch
        {
            SettingsMajorCategoryId.Equipment or SettingsMajorCategoryId.Compass or
            SettingsMajorCategoryId.Crosshair or SettingsMajorCategoryId.Raid => SettingsMajorCategoryId.TacticalHud,
            _ => major
        };
    }
}
