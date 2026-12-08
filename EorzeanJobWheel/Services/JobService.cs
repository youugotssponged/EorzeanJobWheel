using Dalamud.Plugin.Services;
using EorzeanJobWheel.Models;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets;
using System.Collections.Generic;

namespace EorzeanJobWheel.Services;

public sealed unsafe class JobService
{
    private const uint JobIconOffset = 62100;

    // BaseParam row for Intelligence, the main stat of every caster
    private const byte IntelligenceStat = 4;

    private readonly IPluginLog _log;
    private readonly List<JobEntry> _jobs = [];
    private readonly Dictionary<uint, int> _levels = [];

    public IReadOnlyList<JobEntry> Jobs => _jobs;

    public JobService(IDataManager dataManager, IPluginLog log)
    {
        _log = log;
        LoadJobs(dataManager);
    }

    private void LoadJobs(IDataManager dataManager)
    {
        foreach (var row in dataManager.GetExcelSheet<ClassJob>())
        {
            var name = row.Name.ToString();
            if (string.IsNullOrWhiteSpace(name) || row.ExpArrayIndex < 0)
            {
                continue;
            }

            // Base classes (Conjurer etc.) have no JobIndex. Limited jobs may not either, but are kept.
            var isJob = row.JobIndex > 0 || row.IsLimitedJob;
            var isCrafterOrGatherer = row.DohDolJobIndex >= 0;
            if (!isJob || isCrafterOrGatherer)
            {
                continue;
            }

            _jobs.Add(new JobEntry(
                row.RowId,
                char.ToUpperInvariant(name[0]) + name[1..],
                ToRole(row.Role, row.PrimaryStat),
                JobIconOffset + row.RowId,
                row.ExpArrayIndex,
                row.UIPriority,
                row.IsLimitedJob));
        }

        // The game's own display order: tanks, healers, melee, physical ranged, casters
        _jobs.Sort((a, b) => a.UiPriority.CompareTo(b.UiPriority));

        _log.Information("Loaded {Count} jobs", _jobs.Count);
    }

    // The Role column uses 3 for all ranged DPS, so casters are told apart by their main stat
    private static JobRole ToRole(byte role, byte primaryStat) => role switch
    {
        1 => JobRole.Tank,
        2 => JobRole.Melee,
        3 => primaryStat == IntelligenceStat ? JobRole.MagicalRanged : JobRole.PhysicalRanged,
        4 => JobRole.Healer,
        _ => JobRole.None,
    };

    public void RefreshLevels()
    {
        _levels.Clear();

        var playerState = PlayerState.Instance();
        if (playerState == null || !playerState->IsLoaded)
        {
            return;
        }

        var levels = playerState->ClassJobLevels;
        foreach (var job in _jobs)
        {
            if (job.ExpIndex >= levels.Length)
            {
                _log.Warning("ExpIndex {Index} out of range for {Name}", job.ExpIndex, job.Name);
                continue;
            }

            _levels[job.Id] = levels[job.ExpIndex];
        }
    }

    public int GetLevel(uint jobId) => _levels.GetValueOrDefault(jobId);

    public bool IsUnlocked(uint jobId) => GetLevel(jobId) > 0;

    public List<JobEntry> GetWheelJobs(Configuration config)
    {
        return _jobs.FindAll(job =>
            config.IsJobEnabled(job.Id)
            && (config.IncludeLimitedJobs || !job.IsLimited)
            && (!config.OnlyUnlockedJobs || IsUnlocked(job.Id)));
    }
}
