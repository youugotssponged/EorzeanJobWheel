using System;
using System.Collections.Generic;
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

public class MainWindow : Window, IDisposable
{
    private const string ChatPrefix = "[Job Wheel]";

    private readonly Plugin plugin;
    private readonly JobService jobService;
    private readonly GearsetService gearsetService;
    private readonly WheelSpinner spinner = new();

    // The jobs on the wheel. Frozen while spinning so settings changes can't move the segments.
    private List<JobEntry> wheelJobs = [];

    // Shuffled job order from the Jumble button, or null for the game's order
    private List<uint>? jumbledOrder;
    private readonly Random random = new();

    private JobEntry? landedJob;
    private string statusMessage = string.Empty;
    private Vector4 statusColor = ImGuiColors.DalamudWhite;

    // Pointer "flick" each time a segment edge passes under it
    private int lastPointerIndex = -1;
    private float pointerKick;

    public MainWindow(Plugin plugin)
        : base("Eorzean Job Wheel###EorzeanJobWheelMain", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(320, 420),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };

        Size = new Vector2(420, 520);
        SizeCondition = ImGuiCond.FirstUseEver;

        this.plugin = plugin;
        jobService = plugin.JobService;
        gearsetService = plugin.GearsetService;
        spinner.Landed += OnLanded;
    }

    public void Dispose()
    {
        spinner.Landed -= OnLanded;
    }

    public override void OnOpen() => jobService.RefreshLevels();

    public override void Draw()
    {
        var deltaTime = ImGui.GetIO().DeltaTime;
        spinner.Update(deltaTime);
        pointerKick = MathF.Max(0f, pointerKick - (deltaTime * 7f));

        if (!spinner.IsSpinning)
        {
            wheelJobs = jobService.GetWheelJobs(plugin.Configuration);
            ApplyJumbledOrder();
        }

        DrawHeader();

        var footerHeight = (ImGui.GetFrameHeightWithSpacing() * 2) + ImGui.GetStyle().ItemSpacing.Y;
        var avail = ImGui.GetContentRegionAvail();
        var wheelSize = MathF.Max(50f, MathF.Min(avail.X, avail.Y - footerHeight));

        // Centre the wheel horizontally
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((avail.X - wheelSize) / 2f));
        var origin = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(wheelSize, wheelSize));

        if (wheelJobs.Count == 0)
        {
            DrawEmptyWheel(origin, wheelSize);
        }
        else
        {
            DrawWheel(origin, wheelSize);
        }

        DrawFooter();
    }

    private void DrawHeader()
    {
        // While spinning, show the job under the pointer to build anticipation
        string text;
        if (spinner.IsSpinning && wheelJobs.Count > 0)
        {
            text = wheelJobs[spinner.CurrentIndex(wheelJobs.Count)].Name;
        }
        else if (landedJob != null)
        {
            text = $"{landedJob.Name}!";
        }
        else
        {
            text = "Spin the wheel!";
        }

        ImGui.SetWindowFontScale(1.5f);
        var textWidth = ImGui.CalcTextSize(text).X;
        ImGui.SetCursorPosX((ImGui.GetWindowContentRegionMax().X - textWidth) / 2f);
        ImGui.Text(text);
        ImGui.SetWindowFontScale(1f);
    }

    private void DrawFooter()
    {
        var canSpin = !spinner.IsSpinning && wheelJobs.Count > 0;

        using (ImRaii.Disabled(!canSpin))
        {
            if (ImGui.Button("Spin", new Vector2(120 * ImGuiHelpers.GlobalScale, 0)))
            {
                ClearResult();
                lastPointerIndex = -1;

                // Pick up any level-ups since the window opened
                jobService.RefreshLevels();
                wheelJobs = jobService.GetWheelJobs(plugin.Configuration);
                ApplyJumbledOrder();
                spinner.Spin(wheelJobs.Count, plugin.Configuration.SpinDuration, plugin.Configuration.TeeterEnabled, plugin.Configuration.Tension);
            }
        }

        ImGui.SameLine();
        using (ImRaii.Disabled(spinner.IsSpinning || wheelJobs.Count < 3))
        {
            if (ImGui.Button("Jumble"))
            {
                Jumble();
            }

            if (jumbledOrder != null)
            {
                ImGui.SameLine();
                if (ImGui.Button("Reset order"))
                {
                    jumbledOrder = null;
                    ClearResult();
                }
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled) && jumbledOrder == null)
        {
            ImGui.SetTooltip("Shuffle the order of the jobs on the wheel");
        }

        ImGui.SameLine();
        if (ImGui.Button("Settings"))
        {
            plugin.ToggleConfigUi();
        }

        ImGui.SameLine();
        ImGui.TextColored(ImGuiColors.DalamudGrey, $"{wheelJobs.Count} jobs");

        if (!string.IsNullOrEmpty(statusMessage))
        {
            ImGui.TextColored(statusColor, statusMessage);
        }
        else if (wheelJobs.Count == 0)
        {
            var message = Plugin.ClientState.IsLoggedIn
                ? "No jobs are enabled. Pick some in Settings."
                : "Log in to a character to see your jobs.";
            ImGui.TextColored(ImGuiColors.DalamudYellow, message);
        }
    }

    private void DrawEmptyWheel(Vector2 origin, float size)
    {
        var drawList = ImGui.GetWindowDrawList();
        var center = origin + new Vector2(size / 2f);
        var grey = ImGui.GetColorU32(ImGuiColors.DalamudGrey3);
        drawList.AddCircle(center, (size / 2f) - 4f, grey, 64, 2f);
    }

    private void DrawWheel(Vector2 origin, float size)
    {
        var drawList = ImGui.GetWindowDrawList();
        var count = wheelJobs.Count;
        var center = origin + new Vector2(size / 2f);
        var radius = (size / 2f) - (14f * ImGuiHelpers.GlobalScale);
        var segAngle = MathF.Tau / count;
        var position = spinner.Position;
        var current = spinner.CurrentIndex(count);

        if (spinner.IsSpinning && current != lastPointerIndex)
        {
            if (lastPointerIndex != -1)
            {
                pointerKick = 1f;
            }

            lastPointerIndex = current;
        }

        var edgeColor = ImGui.GetColorU32(new Vector4(0.08f, 0.08f, 0.1f, 1f));
        var settled = !spinner.IsSpinning && landedJob != null;

        // Segments
        for (var i = 0; i < count; i++)
        {
            var job = wheelJobs[i];
            var a0 = (-MathF.PI / 2f) + ((i - position) * segAngle);
            var a1 = a0 + segAngle;

            var color = UiHelpers.RoleColor(job.Role);
            if (i % 2 == 1)
            {
                color = Shade(color, 0.8f);
            }

            if (i == current)
            {
                color = settled ? Shade(color, 1.6f) : Shade(color, 1.3f);
            }
            else if (settled)
            {
                color = Shade(color, 0.55f);
            }

            var col = ImGui.GetColorU32(color);
            if (count == 1)
            {
                drawList.AddCircleFilled(center, radius, col, 64);
            }
            else
            {
                drawList.PathLineTo(center);
                drawList.PathArcTo(center, radius, a0, a1, Math.Max(4, 64 / count));
                drawList.PathFillConvex(col);
                drawList.AddLine(center, center + Polar(a0, radius), edgeColor, 2f);
            }

            // Icon
            var mid = (a0 + a1) / 2f;
            var chord = 2f * radius * 0.7f * MathF.Sin(MathF.Min(segAngle, MathF.PI) / 2f);
            var iconSize = MathF.Min(radius * 0.24f, chord * 0.85f);
            var iconCenter = center + Polar(mid, radius * 0.72f);
            var icon = UiHelpers.JobIcon(job).GetWrapOrEmpty();
            var half = new Vector2(iconSize / 2f);
            drawList.AddImage(icon.Handle, iconCenter - half, iconCenter + half);
        }

        // Rim and hub
        drawList.AddCircle(center, radius, edgeColor, 96, 4f);
        drawList.AddCircleFilled(center, radius * 0.12f, edgeColor, 32);
        drawList.AddCircle(center, radius * 0.12f, ImGui.GetColorU32(ImGuiColors.DalamudGrey), 32, 2f);

        DrawPointer(drawList, center, radius);
    }

    private void DrawPointer(ImDrawListPtr drawList, Vector2 center, float radius)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var pivot = center - new Vector2(0, radius + (10f * scale));
        var length = 30f * scale;
        var halfWidth = 11f * scale;

        // The segments move leftwards past the top, so each edge flicks the pointer left
        var angle = pointerKick * 0.45f;

        var tip = pivot + Rotate(new Vector2(0, length), angle);
        var left = pivot + Rotate(new Vector2(-halfWidth, 0), angle);
        var right = pivot + Rotate(new Vector2(halfWidth, 0), angle);

        drawList.AddTriangleFilled(left, right, tip, ImGui.GetColorU32(ImGuiColors.DalamudWhite));
        drawList.AddTriangle(left, right, tip, ImGui.GetColorU32(new Vector4(0, 0, 0, 1)), 2f);
        drawList.AddCircleFilled(pivot, 4f * scale, ImGui.GetColorU32(ImGuiColors.DalamudGrey));
    }

    private void OnLanded(int index)
    {
        if (index < 0 || index >= wheelJobs.Count)
        {
            return;
        }

        landedJob = wheelJobs[index];
        Plugin.Chat.Print($"{ChatPrefix} The wheel has chosen: {landedJob.Name}!");

        if (!plugin.Configuration.AutoEquipGearset)
        {
            SetStatus($"Landed on {landedJob.Name}.", ImGuiColors.DalamudWhite);
            return;
        }

        switch (gearsetService.EquipJob(landedJob.Id))
        {
            case EquipResult.Equipped:
                SetStatus($"Switched to your {landedJob.Name} gearset.", ImGuiColors.HealerGreen);
                break;
            case EquipResult.NoGearset:
                SetStatus($"No gearset saved for {landedJob.Name}.", ImGuiColors.DalamudYellow);
                Plugin.Chat.PrintError($"{ChatPrefix} You have no gearset for {landedJob.Name}.");
                break;
            case EquipResult.Blocked:
                SetStatus("Can't change gearset right now (combat, duty, etc.).", ImGuiColors.DalamudYellow);
                break;
            default:
                SetStatus("Couldn't change gearset. See /xllog.", ImGuiColors.DalamudRed);
                break;
        }
    }

    private void Jumble()
    {
        var before = wheelJobs.ConvertAll(j => j.Id);
        var order = new List<uint>(before);

        // Shuffle until it actually looks different
        do
        {
            random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(order));
        }
        while (order.SequenceEqual(before));

        jumbledOrder = order;
        ClearResult();
        ApplyJumbledOrder();
    }

    // Sorts the wheel into the jumbled order. Jobs enabled since the jumble go on the end.
    private void ApplyJumbledOrder()
    {
        if (jumbledOrder == null)
        {
            return;
        }

        foreach (var job in wheelJobs)
        {
            if (!jumbledOrder.Contains(job.Id))
            {
                jumbledOrder.Add(job.Id);
            }
        }

        wheelJobs.Sort((a, b) => jumbledOrder.IndexOf(a.Id).CompareTo(jumbledOrder.IndexOf(b.Id)));
    }

    // The highlighted winner would point at the wrong job once the order changes
    private void ClearResult()
    {
        landedJob = null;
        statusMessage = string.Empty;
    }

    private void SetStatus(string message, Vector4 color)
    {
        statusMessage = message;
        statusColor = color;
    }

    private static Vector2 Polar(float angle, float radius) => new(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);

    private static Vector2 Rotate(Vector2 v, float angle)
    {
        var c = MathF.Cos(angle);
        var s = MathF.Sin(angle);
        return new Vector2((v.X * c) - (v.Y * s), (v.X * s) + (v.Y * c));
    }

    private static Vector4 Shade(Vector4 c, float factor)
        => new(MathF.Min(1f, c.X * factor), MathF.Min(1f, c.Y * factor), MathF.Min(1f, c.Z * factor), c.W);
}
