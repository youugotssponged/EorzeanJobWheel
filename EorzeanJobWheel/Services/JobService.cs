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

                bool isCombat = row.JobIndex > 0;
                bool isCrafterGatherer = row.DohDolJobIndex >= 0;

                // Skip non-combat jobs including limited
                // Base jobs (i.e. Conjuror base of White Mage) is not included either
                if (!isCombat || isCrafterGatherer || row.IsLimitedJob)
                {
                    continue;
                }

                var newEntry = new JobEntry(
                    row.RowId,
                    name,
                    row.Abbreviation.ToString(),
                    ServiceHelpers.ToRole(row.Role),
                    _jobIconOffsetId + row.RowId,
                    isCombat,
                    row.ExpArrayIndex
                );

                _jobs.Add(newEntry);
            }

            // Sort by -> Combat, role, name
            _jobs.Sort((a, b) =>
            {
                var c = b.IsCombat.CompareTo(a.IsCombat);
                
                if (c != 0) 
                { 
                    return c; 
                }
                
                c = a.Role.CompareTo(b.Role);
                return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
            });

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
    }
}
