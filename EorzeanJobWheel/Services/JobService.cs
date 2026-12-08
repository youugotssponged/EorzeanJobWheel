using Dalamud.Plugin.Services;
using EorzeanJobWheel.Models;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets;
using System;
using System.Collections.Generic;

namespace EorzeanJobWheel.Services
{
    public sealed unsafe class JobService
    {
        private readonly IDataManager _dataManager;
        private readonly IPluginLog _pluginLog;

        private readonly List<JobEntry> _jobs = [];
        private readonly Dictionary<uint, int> _levels = []; // <jobId, level>

        private const int _jobIconOffsetId = 62100;

        public IReadOnlyList<JobEntry> Jobs => _jobs;

        public JobService(IDataManager dataManager, IPluginLog pluginLog)
        {
            _dataManager = dataManager;
            _pluginLog = pluginLog;

            // Load once at startup as the level is only for visual info 
            LoadJobs();
        }

        private void LoadJobs()
        {
            var jobSheet = _dataManager.GetExcelSheet<ClassJob>();

            foreach (var row in jobSheet)
            {
                var name = row.Name.ToString();

                if (string.IsNullOrWhiteSpace(name) || row.ExpArrayIndex < 0)
                {
                    continue;
                }

                name = ServiceHelpers.Capitalize(name);

                // Limited jobs (Blue Mage) are kept and filtered later by a setting.
                // They may not have a JobIndex, so they count as combat jobs regardless.
                bool isLimited = row.IsLimitedJob;
                bool isCombat = row.JobIndex > 0 || isLimited;
                bool isCrafterGatherer = row.DohDolJobIndex >= 0;

                // Skip crafters, gatherers and base classes (i.e. Conjurer, base of White Mage)
                if (!isCombat || isCrafterGatherer)
                {
                    continue;
                }

                var newEntry = new JobEntry(
                    row.RowId,
                    name,
                    row.Abbreviation.ToString(),
                    ServiceHelpers.ToRole(row.Role, row.PrimaryStat),
                    _jobIconOffsetId + row.RowId,
                    isCombat,
                    row.ExpArrayIndex,
                    row.UIPriority,
                    isLimited
                );

                _jobs.Add(newEntry);
            }

            // Same order as in game: tanks, healers, melee, physical ranged, casters,
            // and within each role the order the jobs were added (PLD, WAR, DRK, GNB...)
            _jobs.Sort((a, b) => a.UiPriority.CompareTo(b.UiPriority));

            _pluginLog.Information("JobService loaded {Count} jobs", _jobs.Count);
        }

        public void RefreshLevels()
        {
            _levels.Clear();

            try
            {
                PlayerState* pstate = PlayerState.Instance();
                if (pstate == null || !pstate->IsLoaded)
                {
                    return;
                }

                var arr = pstate->ClassJobLevels;
                foreach (var job in _jobs)
                {
                    if (job.ExpIndex < 0 || job.ExpIndex >= arr.Length)
                    {
                        _pluginLog.Warning("ExpIndex {Idx} out of range for {Name}", job.ExpIndex, job.Name);
                        continue;
                    }

                    _levels[job.Id] = arr[job.ExpIndex];
                }
            }
            catch (Exception ex)
            {
                _pluginLog.Error(ex, "RefreshLevels failed");
            }
        }

        public int GetLevel(uint jobId)
        { 
           return _levels.TryGetValue(jobId, out var lv) ? lv : 0;
        }

        public bool IsUnlocked(uint jobId)
        {
            return GetLevel(jobId) > 0;
        }

        /// <summary>
        /// Jobs that belong on the wheel with the current settings.
        /// </summary>
        public List<JobEntry> GetWheelJobs(Configuration config)
        {
            var result = new List<JobEntry>();
            foreach (var job in _jobs)
            {
                if (!config.IsJobEnabled(job.Id))
                {
                    continue;
                }

                if (job.IsLimited && !config.IncludeLimitedJobs)
                {
                    continue;
                }

                if (config.OnlyUnlockedJobs && !IsUnlocked(job.Id))
                {
                    continue;
                }

                result.Add(job);
            }

            return result;
        }
    }
}
