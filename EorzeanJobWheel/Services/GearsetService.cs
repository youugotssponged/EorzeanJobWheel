using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace EorzeanJobWheel.Services;

public enum EquipResult
{
    Equipped,
    NoGearset,
    Blocked,
}

public sealed unsafe class GearsetService
{
    private readonly IFramework _framework;
    private readonly ICondition _condition;

    public GearsetService(IFramework framework, ICondition condition)
    {
        _framework = framework;
        _condition = condition;
    }

    /// <summary>
    /// The highest item level gearset for the job, or -1 if there is none.
    /// </summary>
    public int FindGearsetForJob(uint jobId)
    {
        var module = RaptureGearsetModule.Instance();
        if (module == null)
        {
            return -1;
        }

        var bestId = -1;
        var bestItemLevel = -1;

        for (var i = 0; i < module->Entries.Length; i++)
        {
            if (!module->IsValidGearset(i))
            {
                continue;
            }

            ref var entry = ref module->Entries[i];
            if (entry.ClassJob == jobId && entry.ItemLevel > bestItemLevel)
            {
                bestItemLevel = entry.ItemLevel;
                bestId = entry.Id;
            }
        }

        return bestId;
    }

    public EquipResult EquipJob(uint jobId)
    {
        if (!CanChangeGearset())
        {
            return EquipResult.Blocked;
        }

        var gearsetId = FindGearsetForJob(jobId);
        if (gearsetId < 0)
        {
            return EquipResult.NoGearset;
        }

        _framework.RunOnFrameworkThread(() => RaptureGearsetModule.Instance()->EquipGearset(gearsetId));
        return EquipResult.Equipped;
    }

    // The game refuses gearset changes in these states
    private bool CanChangeGearset()
    {
        return !(_condition[ConditionFlag.InCombat]
            || _condition[ConditionFlag.Casting]
            || _condition[ConditionFlag.BoundByDuty]
            || _condition[ConditionFlag.OccupiedInCutSceneEvent]
            || _condition[ConditionFlag.BetweenAreas]
            || _condition[ConditionFlag.Crafting]
            || _condition[ConditionFlag.Gathering]);
    }
}
