namespace Dizzlow.ImpactCue
{
    internal sealed class CombatIdentity
    {
        internal static readonly CombatIdentity Unknown = new CombatIdentity();

        public ImpactFaction Faction = ImpactFaction.Unknown;
        public ImpactBoss Boss = ImpactBoss.None;
        public string RoleName = string.Empty;
        public int RoleValue = int.MinValue;
        public string AssetHint = string.Empty;
        public bool IsFollower;

        public bool IsBoss => Boss != ImpactBoss.None;
        public bool IsPmc => Faction == ImpactFaction.USEC || Faction == ImpactFaction.BEAR;
    }
}
