using Dalamud.Interface.Textures;
using EorzeanJobWheel.Models;
using System.Numerics;

namespace EorzeanJobWheel.Windows;

internal static class UiHelpers
{
    public static Vector4 RoleColor(JobRole role) => role switch
    {
        JobRole.Tank => new Vector4(0.25f, 0.42f, 0.80f, 1f),
        JobRole.Healer => new Vector4(0.28f, 0.62f, 0.30f, 1f),
        JobRole.Melee or JobRole.PhysicalRanged or JobRole.MagicalRanged => new Vector4(0.72f, 0.26f, 0.26f, 1f),
        _ => new Vector4(0.5f, 0.5f, 0.5f, 1f),
    };

    public static string RoleName(JobRole role) => role switch
    {
        JobRole.Tank => "Tanks",
        JobRole.Healer => "Healers",
        JobRole.Melee => "Melee DPS",
        JobRole.PhysicalRanged => "Physical Ranged DPS",
        JobRole.MagicalRanged => "Magical Ranged DPS",
        _ => "Other",
    };

    public static ISharedImmediateTexture JobIcon(JobEntry job)
        => Plugin.TextureProvider.GetFromGameIcon(new GameIconLookup(job.IconId));
}
