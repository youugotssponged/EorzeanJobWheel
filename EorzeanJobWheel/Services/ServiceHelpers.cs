using EorzeanJobWheel.Models;

namespace EorzeanJobWheel.Services
{
    public static class ServiceHelpers
    {
        // BaseParam row for Intelligence, the main stat of every caster
        private const byte IntelligenceStat = 4;

        public static string Capitalize(string name)
        {
            return char.ToUpperInvariant(name[0]) + name[1..];
        }

        /// <summary>
        /// The game's Role column uses 3 for all ranged DPS, so casters are told apart by their main stat.
        /// </summary>
        public static JobRole ToRole(byte role, byte primaryStat) => role switch
        {
            1 => JobRole.Tank,
            2 => JobRole.Melee,
            3 => primaryStat == IntelligenceStat ? JobRole.MagicalRanged : JobRole.PhysicalRanged,
            4 => JobRole.Healer,
            _ => JobRole.None,
        };
    }
}
