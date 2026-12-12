namespace DaybreakDamageTracker.Common.Bosses;

internal sealed class BossDescriptor
{
    public string Key { get; set; } = string.Empty;
    public string EncounterGroupKey { get; set; } = string.Empty;
    public string DisplayNameLocalizationKey { get; set; } = string.Empty;
    public int DisplayNameNpcType { get; set; } = -1;
    public string DisplayName { get; set; } = string.Empty;
    public int PortraitNpcType { get; set; }
    public HashSet<int> BodyNpcTypes { get; set; } = [];
    public HashSet<int> ControllerNpcTypes { get; set; } = [];
    public HashSet<int> KeepAliveNpcTypes { get; set; } = [];
    public HashSet<int> FinalNpcTypes { get; set; } = [];
    public HashSet<int> ExcludedBodyNpcTypes { get; set; } = [];
    public Func<bool>? Downed { get; set; }
    public bool FinishOnBodyDeathWhenNoParticipants { get; set; }
    public bool ContinueAfterPartyWipe { get; set; }
    public bool ForceAutomaticFinalization { get; set; }
    public bool HasExplicitServerOverride { get; set; }
    public bool AllowGroupedDisappearanceBoundary { get; set; }

    public BossDescriptor Clone() => new()
    {
        Key = Key,
        EncounterGroupKey = EncounterGroupKey,
        DisplayNameLocalizationKey = DisplayNameLocalizationKey,
        DisplayNameNpcType = DisplayNameNpcType,
        DisplayName = DisplayName,
        PortraitNpcType = PortraitNpcType,
        BodyNpcTypes = [.. BodyNpcTypes],
        ControllerNpcTypes = [.. ControllerNpcTypes],
        KeepAliveNpcTypes = [.. KeepAliveNpcTypes],
        FinalNpcTypes = [.. FinalNpcTypes],
        ExcludedBodyNpcTypes = [.. ExcludedBodyNpcTypes],
        Downed = Downed,
        FinishOnBodyDeathWhenNoParticipants = FinishOnBodyDeathWhenNoParticipants,
        ContinueAfterPartyWipe = ContinueAfterPartyWipe,
        ForceAutomaticFinalization = ForceAutomaticFinalization,
        HasExplicitServerOverride = HasExplicitServerOverride,
        AllowGroupedDisappearanceBoundary = AllowGroupedDisappearanceBoundary
    };

    internal static bool ManagesNpcType(BossDescriptor descriptor, int npcType)
        => descriptor.BodyNpcTypes.Contains(npcType) ||
           descriptor.ControllerNpcTypes.Contains(npcType) ||
           descriptor.ExcludedBodyNpcTypes.Contains(npcType) ||
           descriptor.KeepAliveNpcTypes.Contains(npcType) ||
           descriptor.FinalNpcTypes.Contains(npcType);
}
