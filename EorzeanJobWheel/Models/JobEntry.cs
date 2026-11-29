namespace EorzeanJobWheel.Models;

public sealed record JobEntry(
    uint Id,
    string Name,
    string Abbreviation,
    JobRole Role,
    uint IconId,
    bool IsCombat,
    int ExpIndex
);
