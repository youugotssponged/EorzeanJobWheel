using Dalamud.Configuration;
using EorzeanJobWheel.Models;
using System;
using System.Collections.Generic;

namespace EorzeanJobWheel;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    // Jobs the user has switched off. Stored as "disabled" rather than "enabled"
    // so that jobs added in future patches show up on the wheel by default.
    public HashSet<uint> DisabledJobIds { get; set; } = [];

    // Leave jobs the character hasn't unlocked off the wheel
    public bool OnlyUnlockedJobs { get; set; } = true;

    // Put limited jobs (Blue Mage) on the wheel
    public bool IncludeLimitedJobs { get; set; } = false;

    // Switch to the job's gearset when the wheel stops
    public bool AutoEquipGearset { get; set; } = true;

    // Seconds the wheel spins before it starts teetering on the last segment
    public float SpinDuration { get; set; } = 5f;

    // Teeter on the edge of a job before stopping, to build tension
    public bool TeeterEnabled { get; set; } = true;

    // How long and how often the wheel hesitates during the teeter
    public Tension Tension { get; set; } = Tension.Normal;

    public bool IsJobEnabled(uint jobId) => !DisabledJobIds.Contains(jobId);

    public void SetJobEnabled(uint jobId, bool enabled)
    {
        if (enabled)
        {
            DisabledJobIds.Remove(jobId);
        }
        else
        {
            DisabledJobIds.Add(jobId);
        }
    }

    // The below exists just to make saving less cumbersome
    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
