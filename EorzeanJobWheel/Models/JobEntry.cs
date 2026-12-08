namespace EorzeanJobWheel.Models;

public sealed record JobEntry(
    uint Id,
    string Name,
    JobRole Role,
    uint IconId,
    int ExpIndex,
    byte UiPriority,
    bool IsLimited);
