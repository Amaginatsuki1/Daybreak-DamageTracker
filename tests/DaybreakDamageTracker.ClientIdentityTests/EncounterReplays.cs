using DaybreakDamageTracker.Client;
using DaybreakDamageTracker.Common.Bosses;
using DaybreakDamageTracker.Common.Config;
using DaybreakDamageTracker.Common.Data;
using DaybreakDamageTracker.Common.Networking;
using DaybreakDamageTracker.Common.NPCs;
using DaybreakDamageTracker.Common.Systems;

internal static class EncounterReplays
{
    public static readonly (string Name, Action Run)[] Cases =
    [
        ("a settled parent's child cannot count as an independent sibling's body", NestedChild),
        ("configured adds stay with their original summon, fresh instances still count", RepeatSummon),
        ("a new Boss's private DoT stays behind its Armed packet", DotOrder),
        ("private DoT boundaries respect the per-tick budget across many notifications", DotBudget),
        ("server policy changes refresh projected history without erasing private sources", History),
        ("presentation refresh cannot reveal contributor-only history to spectators", Observer),
        ("a stricter recipient policy removes a spectator's visible history", RestrictAudience)
    ];

    private static void StartServer()
    {
        Main.netMode = NetmodeID.Server;
        Main.dedServ = true;
        foreach (Player player in Main.player)
            player.active = player.whoAmI == 0;
        ServerConfigService.Current = new();
        DamageTrackingGlobalNpc.ResetSpawnSerials();
        ServerResultHistory.Clear();
        DamageNetwork.Reset();
        ModPacket.Sent.Clear();
    }

    private static NPC Spawn(int slot, int type, NPC? parent = null)
    {
        NPC npc = new() { whoAmI = slot, type = type, boss = type != 40 };
        Main.npc[slot] = npc;
        npc.GetGlobalNPC<DamageTrackingGlobalNpc>().OnSpawn(npc, new EntitySource_Parent((object?)parent ?? new object()));
        return npc;
    }

    private static BossDescriptor Descriptor(string key, int type) => new()
    {
        Key = key, EncounterGroupKey = key, DisplayName = key,
        BodyNpcTypes = [type], ControllerNpcTypes = [type], KeepAliveNpcTypes = [type]
    };

    private static void NestedChild()
    {
        StartServer();
        bool downed = false;
        BossDescriptor a = Descriptor("A", 10), b = Descriptor("B", 20);
        a.Downed = () => downed;
        NPC parent = Spawn(1, 10), independent = Spawn(2, 20);
        EncounterSession session = new(1, [a, b]) { State = EncounterState.Fighting };
        session.RefreshSpawnedNpcRelationships([a, b]);
        session.RefreshParticipantWindow(1, 3);
        session.RecordPlayerDamage(0, session.CaptureTarget(true, independent), 20);
        NPC child = Spawn(3, 20, parent);
        session.MarkNpcSpawned(child);
        session.RefreshSpawnedNpcRelationships([a, b]);
        session.RefreshParticipantWindow(2, 3);
        TargetSnapshot initial = session.CaptureTarget(true, child);
        Equal("A", session.GetUniqueAssociatedBossKey(initial));
        session.RecordPlayerDamage(0, initial, 5);
        parent.life = 0;
        session.MarkNpcKilled(parent);
        parent.active = false;
        downed = true;
        session.RefreshParticipantWindow(5, 3);
        Equal(5L, session.DrainResolvedResults(5).Single().TeamDamage);
        Equal(false, session.HasUniqueAssociatedBoss(session.CaptureTarget(true, child)));
        session.RefreshSpawnedNpcRelationships([b]);
        session.RefreshParticipantWindow(6, 3);
        session.RecordPlayerDamage(0, session.CaptureTarget(true, child), 80);
        session.RecordUnattributedDamage(session.CaptureTarget(true, child), 7);
        independent.active = false;
        var descriptors = new List<BossDescriptor> { b };
        session.RemoveFullySuppressedDescriptors(descriptors);
        Equal(0, descriptors.Count);
        Equal(false, session.HasActiveParticipantNpc());
        NPC replacement = Spawn(3, 20);
        session.MarkNpcSpawned(replacement);
        Equal("B", session.GetUniqueAssociatedBossKey(session.CaptureTarget(true, replacement)));
        session.CompleteUnresolved(EncounterOutcome.Manual);
        PublicResultSnapshot result = session.DrainResolvedResults(7).Single();
        Equal(20L, result.TeamDamage);
        Equal(20L, result.Players.Single().Damage);
        Equal(20L, result.BossBodyDamage);
    }

    private static void RepeatSummon()
    {
        StartServer();
        BossDescriptor a = Descriptor("A", 10), b = Descriptor("B", 30);
        a.HasExplicitServerOverride = true;
        a.ExcludedBodyNpcTypes = [40];
        a.FinalNpcTypes = [10];
        NPC parent = Spawn(1, 10);
        Spawn(2, 30);
        NPC old = Spawn(3, 40, parent);
        EncounterSession session = new(1, [a, b]) { State = EncounterState.Fighting };
        session.RefreshSpawnedNpcRelationships([a, b]);
        session.RefreshParticipantWindow(1, 3);
        session.RecordPlayerDamage(0, session.CaptureTarget(true, old), 5);
        session.MarkNpcKilled(parent);
        parent.active = false;
        session.RefreshParticipantWindow(5, 3);
        PublicResultSnapshot first = session.DrainResolvedResults(5).Single();
        Equal(5L, first.TeamDamage);
        Equal(true, first.Bosses.Single().AssociatedNpcInstances.Any(i => i.NpcIndex == 3));
        session.RefreshSpawnedNpcRelationships([b]);
        NPC next = Spawn(1, 10);
        session.MarkNpcSpawned(next);
        session.Merge(a);
        NPC fresh = Spawn(4, 40, next);
        session.MarkNpcSpawned(fresh);
        session.RefreshSpawnedNpcRelationships([a, b]);
        session.RefreshParticipantWindow(8, 3);
        session.RecordPlayerDamage(0, session.CaptureTarget(true, old), 80);
        session.RecordPlayerDamage(0, session.CaptureTarget(true, fresh), 7);
        session.RecordPlayerDamage(0, session.CaptureTarget(true, next), 20);
        session.MarkNpcKilled(next);
        next.active = false;
        session.RefreshParticipantWindow(13, 3);
        PublicResultSnapshot second = session.DrainResolvedResults(13).Single();
        Equal(2, second.BossOccurrence);
        Equal(27L, second.TeamDamage);
        Equal(27L, second.Players.Single().Damage);
        Equal(20L, second.BossBodyDamage);
    }

    private static PublicResultSnapshot Result(BossPresentation boss, int damage) => new()
    {
        EncounterId = 1, Bosses = [boss], DurationTicks = 3600, TeamDamage = damage,
        Players = [new() { Damage = damage }], Outcome = EncounterOutcome.Victory,
        RecipientDamage = { [new EncounterPlayerKey(0, 1)] = damage }
    };

    private static void Dot(string key, int slot, int damage)
        => DamageNetwork.SendPrivateDotDamage(new DotDamageOwner(new(0, 1), string.Empty), slot,
            new TargetSnapshot(true, 20, -1, new(slot, slot + 70), key), 24, damage,
            new DamageRootKey(DamageRootKind.Item, slot));

    private static void Deliver(int recipient = 0)
    {
        Main.netMode = NetmodeID.MultiplayerClient;
        Main.dedServ = false;
        foreach (var packet in ModPacket.Sent.Where(value => value.Recipient == recipient))
        {
            using BinaryReader reader = new(new MemoryStream(packet.Bytes));
            DamageNetwork.HandlePacket(reader, 255);
            Equal(reader.BaseStream.Length, reader.BaseStream.Position);
        }
        ModPacket.Sent.Clear();
        Main.netMode = NetmodeID.Server;
        Main.dedServ = true;
    }

    private static void DotOrder()
    {
        StartServer();
        BossPresentation a = new() { Key = "A" }, b = new() { Key = "B" };
        DamageNetwork.SendEncounterArmed(1, [a]);
        DamageNetwork.SendEncounterStarted(1);
        Dot("A", 11, 10);
        DamageNetwork.SendEncounterArmed(1, [a, b]);
        Dot("B", 12, 10);
        DamageNetwork.SendResultToConfiguredRecipients(Result(a, 10));
        DamageNetwork.SendResultToConfiguredRecipients(Result(b, 10));
        DamageNetwork.FlushProjectileProvenance();
        Deliver();
        Equal(2, ClientResultHistory.Entries.Count);
        Equal(new DamageRootKey(DamageRootKind.Item, 12), ClientResultHistory.Latest!.PrivateSources.Roots.Single().Key);
        Equal(10L, ClientResultHistory.Entries[1].PrivateSources.ClassifiedTotal);
    }

    private static void DotBudget()
    {
        StartServer();
        for (int i = 0; i < 35; i++)
        {
            Dot("A", 11, 1);
            DamageNetwork.SendEncounterStarted(1);
        }
        DamageNetwork.FlushProjectileProvenance();
        Equal(64, ModPacket.Sent.Count);
        DamageNetwork.FlushProjectileProvenance();
        Equal(70, ModPacket.Sent.Count);
        for (int i = 0; i < 70; i++)
            Equal(i % 2 == 0 ? DamagePacketType.PrivateDotDamage : DamagePacketType.EncounterStarted,
                (DamagePacketType)ModPacket.Sent[i].Bytes[0]);
    }

    private static void History()
    {
        StartServer();
        BossPresentation a = new() { Key = "A" };
        ServerConfigService.Current.Presentation = new() { ShowDuration = false, ShowRanking = false };
        DamageNetwork.BroadcastPresentation();
        DamageNetwork.SendEncounterArmed(1, [a]);
        Dot("A", 11, 55);
        PublicResultSnapshot result = Result(a, 55);
        ServerResultHistory.Add(result, 10);
        DamageNetwork.SendResultToConfiguredRecipients(result);
        DamageNetwork.FlushProjectileProvenance();
        Deliver();
        ClientHistoryEntry old = ClientResultHistory.Latest!;
        List<ClientHistoryEntry> visible = [old];
        Equal(0L, old.Public.DurationTicks);
        Equal(0, old.Public.Players.Count);
        ServerConfigService.Current.Presentation = new();
        DamageNetwork.BroadcastPresentation();
        Deliver();
        ClientHistoryEntry current = ClientResultHistory.Latest!;
        Equal(3600L, current.Public.DurationTicks);
        Equal(55L, current.Public.Players.Single().Damage);
        Equal(true, ReferenceEquals(old.PrivateSources, current.PrivateSources));
        Equal(55L, current.PrivateSources.ClassifiedTotal);
        ClientResultHistory.RefreshVisibleEntries(visible);
        Equal(current, visible.Single());
        ClientRuntime.OnHistorySyncBegin(7, 0);
        ClientResultHistory.RefreshVisibleEntries(visible);
        Equal(0, visible.Count);
    }

    private static void Observer()
    {
        StartServer();
        Main.player[1].active = true;
        ServerConfigService.Current.Recipients = ResultRecipients.Contributors;
        BossPresentation a = new() { Key = "A" };
        DamageNetwork.SendEncounterArmed(1, [a]);
        Dot("A", 11, 55);
        PublicResultSnapshot result = Result(a, 55);
        ServerResultHistory.Add(result, 10);
        DamageNetwork.SendResultToConfiguredRecipients(result);
        DamageNetwork.FlushProjectileProvenance();
        ServerConfigService.Current.Recipients = ResultRecipients.AllActivePlayers;
        DamageNetwork.BroadcastPresentation();
        var types = ModPacket.Sent.Where(packet => packet.Recipient == 1)
            .Select(packet => (DamagePacketType)packet.Bytes[0]).ToList();
        Equal(true, types.Contains(DamagePacketType.BossClosed));
        Equal(false, types.Any(type => type is DamagePacketType.PrivateDotDamage or
            DamagePacketType.PublicResult or DamagePacketType.HistorySyncEntry));
        Deliver(1);
        Equal(0, ClientResultHistory.Entries.Count);
    }

    private static void RestrictAudience()
    {
        StartServer();
        Main.player[1].active = true;
        var hud = new DaybreakDamageTracker.Client.UI.DamageResultHudSystem();
        ClientRuntime.RegisterHud(hud);
        try
        {
            BossPresentation a = new() { Key = "A" };
            PublicResultSnapshot result = Result(a, 55);
            ServerResultHistory.Add(result, 10);
            DamageNetwork.SendResultToConfiguredRecipients(result);
            Deliver(1);
            Equal(true, hud.IsVisible);
            Equal(1, ClientResultHistory.Entries.Count);
            ServerConfigService.Current.Recipients = ResultRecipients.Contributors;
            DamageNetwork.BroadcastPresentation();
            Deliver(1);
            Equal(0, ClientResultHistory.Entries.Count);
            Equal(false, hud.IsVisible);
        }
        finally
        {
            ClientRuntime.UnregisterHud(hud);
        }
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"Expected {expected}, received {actual}.");
    }
}
