using Dalamud.Configuration;
using EorzeanJobWheel.Models;
using System;
using System.Collections.Generic;

namespace EorzeanJobWheel;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    // Stored as disabled rather than enabled so jobs added in future patches start on the wheel
    public HashSet<uint> DisabledJobIds { get; set; } = [];

    public bool OnlyUnlockedJobs { get; set; } = true;
    public bool IncludeLimitedJobs { get; set; }
    public bool AutoEquipGearset { get; set; } = true;

    // Seconds of full-speed spinning before the wheel slows into its teeter
    public float SpinDuration { get; set; } = 5f;

    public bool TeeterEnabled { get; set; } = true;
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

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
