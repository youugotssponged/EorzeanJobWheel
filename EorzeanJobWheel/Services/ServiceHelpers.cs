using EorzeanJobWheel.Models;

namespace EorzeanJobWheel.Services
{
    public static class ServiceHelpers
    {
        public static string Capitalize(string name)
        {
            return char.ToUpperInvariant(name[0]) + name[1..];
        }

        public static JobRole ToRole(byte role) => role switch
        {
            1 => JobRole.Tank,
            2 => JobRole.Melee,
            3 => JobRole.Ranged,
            4 => JobRole.Healer,
            _ => JobRole.None,
        };
    }
}
