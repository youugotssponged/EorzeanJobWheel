namespace EorzeanJobWheel.Models;

public sealed record JobEntry(
    uint Id,
    string Name,
    string Abbreviation,
    JobRole Role,
    uint IconId,
    bool IsCombat,
    int ExpIndex,
    byte UiPriority, // The game's own display order (character window, gearset list)
    bool IsLimited   // Limited jobs such as Blue Mage
);
