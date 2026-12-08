using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using System;

namespace EorzeanJobWheel.Services
{
    public enum EquipResult
    {
        Equipped,
        NoGearset,
        Blocked,
        Failed,
    }

    public sealed unsafe class GearsetService
    {
        private readonly IFramework _framework;
        private readonly ICondition _condition;
        private readonly IPluginLog _pluginLog;

        public GearsetService(IFramework framework, ICondition condition, IPluginLog pluginLog)
        {
            _framework = framework;
            _condition = condition;
            _pluginLog = pluginLog;
        }

        /// <summary>
        /// Finds the gearset for the job with the highest item level.
        /// Returns -1 when the player has no gearset for that job.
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
                if (entry.ClassJob != jobId)
                {
                    continue;
                }

                if (entry.ItemLevel > bestItemLevel)
                {
                    bestItemLevel = entry.ItemLevel;
                    bestId = entry.Id;
                }
            }

            return bestId;
        }

        /// <summary>
        /// The game refuses to change gearsets in these states, so don't try.
        /// </summary>
        public bool CanSwapNow()
        {
            return !(_condition[ConditionFlag.InCombat]
                || _condition[ConditionFlag.Casting]
                || _condition[ConditionFlag.BoundByDuty]
                || _condition[ConditionFlag.OccupiedInCutSceneEvent]
                || _condition[ConditionFlag.BetweenAreas]
                || _condition[ConditionFlag.Crafting]
                || _condition[ConditionFlag.Gathering]);
        }

        public EquipResult EquipJob(uint jobId)
        {
            if (!CanSwapNow())
            {
                return EquipResult.Blocked;
            }

            var gearsetId = FindGearsetForJob(jobId);
            if (gearsetId < 0)
            {
                return EquipResult.NoGearset;
            }

            try
            {
                // Gearset changes must happen on the game's main thread
                _framework.RunOnFrameworkThread(() =>
                {
                    var module = RaptureGearsetModule.Instance();
                    if (module != null)
                    {
                        module->EquipGearset(gearsetId);
                    }
                });

                return EquipResult.Equipped;
            }
            catch (Exception ex)
            {
                _pluginLog.Error(ex, "Failed to equip gearset {Id} for job {Job}", gearsetId, jobId);
                return EquipResult.Failed;
            }
        }
    }
}
