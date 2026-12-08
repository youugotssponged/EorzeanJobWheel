using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using EorzeanJobWheel.Models;
using EorzeanJobWheel.Services;

namespace EorzeanJobWheel.Windows;

public class ConfigWindow : Window, IDisposable
{
    private static readonly string[] TensionNames = ["Calm", "Normal", "Dramatic"];

    private readonly Configuration configuration;
    private readonly JobService jobService;

    public ConfigWindow(Plugin plugin) : base("Eorzean Job Wheel Settings###EorzeanJobWheelConfig")
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(320, 400),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };

        Size = new Vector2(360, 600);
        SizeCondition = ImGuiCond.FirstUseEver;

        configuration = plugin.Configuration;
        jobService = plugin.JobService;
    }

    public void Dispose() { }

    public override void OnOpen() => jobService.RefreshLevels();

    public override void Draw()
    {
        DrawGeneralSettings();

        ImGui.Separator();
        ImGui.Text("Jobs on the wheel");

        if (!Plugin.ClientState.IsLoggedIn)
        {
            ImGui.TextColored(ImGuiColors.DalamudYellow, "Log in to a character to see job levels.");
        }

        if (ImGui.Button("Enable all"))
        {
            SetAll(_ => true);
        }

        ImGui.SameLine();
        if (ImGui.Button("Disable all"))
        {
            SetAll(_ => false);
        }

        ImGui.SameLine();
        if (ImGui.Button("Refresh levels"))
        {
            jobService.RefreshLevels();
        }

        using var child = ImRaii.Child("JobList", Vector2.Zero, true);
        if (!child.Success)
        {
            return;
        }

        foreach (var group in jobService.Jobs.Where(j => !j.IsLimited).GroupBy(j => j.Role))
        {
            DrawJobGroup(group.Key.ToString(), UiHelpers.RoleName(group.Key), UiHelpers.RoleColor(group.Key), group.ToList());
        }

        var limited = jobService.Jobs.Where(j => j.IsLimited).ToList();
        if (limited.Count > 0)
        {
            // Still shown when switched off, so players can see what the toggle adds
            using (ImRaii.Disabled(!configuration.IncludeLimitedJobs))
            {
                DrawJobGroup("Limited", "Limited Jobs", new Vector4(0.6f, 0.45f, 0.75f, 1f), limited);
            }
        }
    }

    private void DrawGeneralSettings()
    {
        var onlyUnlocked = configuration.OnlyUnlockedJobs;
        if (ImGui.Checkbox("Only include unlocked jobs", ref onlyUnlocked))
        {
            configuration.OnlyUnlockedJobs = onlyUnlocked;
            configuration.Save();
        }

        var includeLimited = configuration.IncludeLimitedJobs;
        if (ImGui.Checkbox("Include limited jobs (Blue Mage)", ref includeLimited))
        {
            configuration.IncludeLimitedJobs = includeLimited;
            configuration.Save();
        }

        var autoEquip = configuration.AutoEquipGearset;
        if (ImGui.Checkbox("Switch to the job's gearset when the wheel stops", ref autoEquip))
        {
            configuration.AutoEquipGearset = autoEquip;
            configuration.Save();
        }

        var duration = configuration.SpinDuration;
        ImGui.SetNextItemWidth(150 * ImGuiHelpers.GlobalScale);
        if (ImGui.SliderFloat("Spin time (seconds)", ref duration, 2f, 12f, "%.1f"))
        {
            configuration.SpinDuration = duration;
            configuration.Save();
        }

        var teeter = configuration.TeeterEnabled;
        if (ImGui.Checkbox("Teeter on the edge before stopping", ref teeter))
        {
            configuration.TeeterEnabled = teeter;
            configuration.Save();
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("The wheel crawls up to the edge of a job and either tips over or holds on.\nOff: the wheel just slows down and stops.");
        }

        using (ImRaii.Disabled(!configuration.TeeterEnabled))
        using (ImRaii.PushIndent(20f))
        {
            var tension = (int)configuration.Tension;
            ImGui.SetNextItemWidth(150 * ImGuiHelpers.GlobalScale);
            if (ImGui.Combo("Tension", ref tension, TensionNames, TensionNames.Length))
            {
                configuration.Tension = (Tension)tension;
                configuration.Save();
            }

            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            {
                ImGui.SetTooltip("Calm: short pauses, rarely rocks back.\nNormal: the default.\nDramatic: long, unpredictable pauses and can rock back twice.");
            }
        }
    }

    private void DrawJobGroup(string groupId, string title, Vector4 color, System.Collections.Generic.List<JobEntry> jobs)
    {
        using var id = ImRaii.PushId(groupId);

        // Header checkbox toggles the whole role
        var allOn = jobs.All(j => configuration.IsJobEnabled(j.Id));
        if (ImGui.Checkbox("##role", ref allOn))
        {
            foreach (var job in jobs)
            {
                configuration.SetJobEnabled(job.Id, allOn);
            }

            configuration.Save();
        }

        ImGui.SameLine();
        using (ImRaii.PushColor(ImGuiCol.Text, color * 1.3f))
        {
            ImGui.Text(title);
        }

        using var indent = ImRaii.PushIndent(20f);
        var iconSize = new Vector2(24, 24) * ImGuiHelpers.GlobalScale;

        foreach (var job in jobs)
        {
            using var jobId = ImRaii.PushId((int)job.Id);

            var enabled = configuration.IsJobEnabled(job.Id);
            if (ImGui.Checkbox("##enabled", ref enabled))
            {
                configuration.SetJobEnabled(job.Id, enabled);
                configuration.Save();
            }

            ImGui.SameLine();
            var icon = UiHelpers.JobIcon(job).GetWrapOrEmpty();
            ImGui.Image(icon.Handle, iconSize);

            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.Text(job.Name);

            // Level text, right-aligned in a fixed column
            ImGui.SameLine(240 * ImGuiHelpers.GlobalScale);
            var level = jobService.GetLevel(job.Id);
            if (level > 0)
            {
                ImGui.Text($"Lv {level}");
            }
            else
            {
                ImGui.TextColored(ImGuiColors.DalamudGrey3, "Locked");
            }
        }

        ImGui.Spacing();
    }

    private void SetAll(Func<JobEntry, bool> enabled)
    {
        foreach (var job in jobService.Jobs)
        {
            configuration.SetJobEnabled(job.Id, enabled(job));
        }

        configuration.Save();
    }
}
