using System;

namespace Dizzlow.ImpactCue
{
    internal enum CustomFactionIconKind
    {
        None, PMC, USEC, BEAR, Scav, Guard, Boss
    }

    internal static class CustomFactionIconPolicy
    {
        internal static CustomFactionIconKind GetKind(ImpactFaction faction, ImpactBoss boss, string role, bool isFollower)
        {
            if (faction == ImpactFaction.USEC)
                return CustomFactionIconKind.USEC;
            if (faction == ImpactFaction.BEAR)
                return CustomFactionIconKind.BEAR;

            if (boss != ImpactBoss.None && boss != ImpactBoss.Generic)
                return CustomFactionIconKind.Boss;

            role = role != null ? role.Trim() : string.Empty;
            if (faction == ImpactFaction.Guard || isFollower ||
                role.StartsWith("FOLLOWER", StringComparison.OrdinalIgnoreCase) ||
                role.IndexOf("GUARD", StringComparison.OrdinalIgnoreCase) >= 0 ||
                string.Equals(role, "BOSSBOARSNIPER", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(role, "TAGILLAHELPERAGRO", StringComparison.OrdinalIgnoreCase))
                return CustomFactionIconKind.Guard;
            if (boss != ImpactBoss.None)
                return CustomFactionIconKind.Boss;

            switch (faction)
            {
                case ImpactFaction.Scav:
                case ImpactFaction.Raider:
                case ImpactFaction.Rogue:
                case ImpactFaction.Cultist:
                case ImpactFaction.Smuggler:
                case ImpactFaction.Zombie:
                case ImpactFaction.Santa:
                    return CustomFactionIconKind.Scav;
                default:
                    return CustomFactionIconKind.None;
            }
        }

        internal static bool IsBossStyle(CustomFactionIconKind kind)
        {
            return kind == CustomFactionIconKind.Guard || kind == CustomFactionIconKind.Boss;
        }

        internal static bool IsSafePngFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) ||
                !fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                fileName.IndexOfAny(new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' }) >= 0)
                return false;
            for (var i = 0; i < fileName.Length; i++)
                if (char.IsControl(fileName[i]))
                    return false;
            return true;
        }

        internal static bool TryReadPngDimensions(byte[] data, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (data == null || data.Length < 33 ||
                data[0] != 0x89 || data[1] != 0x50 || data[2] != 0x4e || data[3] != 0x47 ||
                data[4] != 0x0d || data[5] != 0x0a || data[6] != 0x1a || data[7] != 0x0a ||
                data[8] != 0 || data[9] != 0 || data[10] != 0 || data[11] != 13 ||
                data[12] != 0x49 || data[13] != 0x48 || data[14] != 0x44 || data[15] != 0x52)
                return false;
            width = ReadBigEndianInt32(data, 16);
            height = ReadBigEndianInt32(data, 20);
            return width >= 2 && height >= 2 && width <= 2048 && height <= 2048;
        }

        private static int ReadBigEndianInt32(byte[] data, int offset)
        {
            return (int)(((uint)data[offset] << 24) | ((uint)data[offset + 1] << 16) |
                         ((uint)data[offset + 2] << 8) | data[offset + 3]);
        }
    }
}
