namespace Dizzlow.ImpactCue
{
    internal enum MarkerStyleMode
    {
        ClassicX,
        Cross,
        Corner,
        Minimal
    }

    internal enum ImpactFaction
    {
        Unknown,
        USEC,
        BEAR,
        Scav,
        Raider,
        Rogue,
        Cultist,
        Guard,
        BlackDivision,
        UNTAR,
        RUAF,
        ISB,
        Remnant,
        Smuggler,
        Peacekeeper,
        Skier,
        Zombie,
        BTR,
        Santa,
        Event,
        Custom
    }

    internal enum ImpactBoss
    {
        None,
        Generic,
        Reshala,
        Glukhar,
        Killa,
        VengefulKilla,
        Knight,
        Shturman,
        Kollontay,
        Partisan,
        Sanitar,
        Tagilla,
        ShadowTagilla,
        SantaClaus,
        Zryachiy,
        Kaban,
        BigPipe,
        Birdeye,
        CultistPriest,
        Cultist,
        BlackDivisionBoss,
        Wedge
    }

    internal enum KillFeedAnimationPreset
    {
        Clean,
        Slide,
        SlidePulse,
        Lift,
        Snap,
        ReverseSlide,
        Drop,
        Shock,
        Stagger,
        Typewriter,
        SlideType,
        DigitalScan,
        SegmentPop,
        MechanicalTick,
        KeyboardBurst,
        None,
        PulseKeys,
        WordRelay,
        CaretTrack,
        QuickRewrite,
        ProjectileType,
        ScrambleResolve,
        DirectionalSplit,
        CharacterCascade,
        ImpactStamp
    }

    internal enum KillFeedRowStackAnimation
    {
        Off,
        StackPush,
        SmoothPush,
        SnapPush
    }

    internal enum WeaponIconPlacement
    {
        BeforeWeaponName,
        AfterWeaponName
    }

    internal enum OwnKillLogoPreset
    {
        Diamond,
        Shield,
        Target,
        Cross,
        CustomImage
    }

    internal enum DamageSpreadPattern
    {
        Smart,
        Alternating,
        Vertical,
        None
    }

    internal enum KillFeedAnchorPreset
    {
        Custom,
        TopLeft,
        TopCenter,
        TopRight,
        BottomLeft,
        BottomCenter,
        BottomRight
    }

    internal enum KillFeedHeaderMode
    {
        Hidden,
        EditModeOnly,
        Always
    }

    internal enum VictimHighlightStyle
    {
        None,
        Pulse,
        Flash,
        Flicker,
        BracketBlink
    }
    internal enum KillSoundPreset
    {
        HeavyConfirm,
        PulseStrike,
        SharpConfirm,
        BrightPop,
        ApexStyle1,
        ApexStyle2,
        ApexStyle3,
        ApexStyle4,
        ValorantStyle1,
        ValorantStyle2,
        FortniteStyle1,
        AmongUsStyle1,
        CODStyle1,
        BattlefieldStyle1
    }

    internal enum CrosshairPreset
    {
        PrecisionDot,
        ClassicCross,
        Bracket,
        ThreeDot,
        XStyle,
        MicroX,
        RingCross,
        PrecisionRing,
        CircleDot,
        CrossCircle,
        BracketDot,
        PrecisionArc,
        TacticalBracket,
        DoubleRingCross,
        Custom,
        UserImage
    }

    internal enum KillEffectPreset
    {
        CleanPulse,
        CrossSnap,
        RadialBurst,
        DiamondBurst,
        StarBurst
    }

    internal enum CompactHudPreset
    {
        Default,
        TacticalGlass,
        CombatStrip
    }

}
