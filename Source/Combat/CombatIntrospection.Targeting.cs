using EFT;

namespace Dizzlow.ImpactCue
{
    internal static partial class CombatIntrospection
    {
        internal static bool IsAlivePlayer(Player player)
        {
            if (player == null)
                return false;

            try
            {
                var controller = player.HealthController;
                return controller != null && controller.IsAlive;
            }
            catch
            {
                return false;
            }
        }

        internal static bool AreSameGroup(Player left, Player right)
        {
            if (left == null || right == null)
                return false;

            var leftGroup = GetPlayerGroupId(left);
            if (string.IsNullOrWhiteSpace(leftGroup))
                return false;

            var rightGroup = GetPlayerGroupId(right);
            return !string.IsNullOrWhiteSpace(rightGroup) &&
                   string.Equals(leftGroup, rightGroup, System.StringComparison.OrdinalIgnoreCase);
        }

        private static string GetPlayerGroupId(Player player)
        {
            try
            {
                var profile = ReadMember(player, "Profile");
                var info = ReadMember(profile, "Info");
                var group = ReadString(info, "GroupId", "GroupID", "TeamId", "TeamID", "SquadId", "SquadID");
                if (!string.IsNullOrWhiteSpace(group))
                    return group.Trim();

                group = ReadString(profile, "GroupId", "GroupID", "TeamId", "TeamID", "SquadId", "SquadID");
                return string.IsNullOrWhiteSpace(group) ? string.Empty : group.Trim();
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
