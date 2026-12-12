using DaybreakDamageTracker.Client;
using DaybreakDamageTracker.Common.Data;
using DaybreakDamageTracker.Common.Systems;

namespace Terraria.ModLoader
{
    public static class ProjectileLoader { public const int ProjectileCount = 3000; }
    public static class BuffLoader { public const int BuffCount = 1000; }

    public sealed class ModPacket : BinaryWriter
    {
        public ModPacket() : base(new MemoryStream()) { }
        public static readonly List<(int Recipient, byte[] Bytes)> Sent = [];
        public void Send(int recipient = -1)
            => Sent.Add((recipient, ((MemoryStream)BaseStream).ToArray()));
    }
}

namespace Terraria.ID
{
    public static class ProjectileID { public const int None = 0; }
}

namespace DaybreakDamageTracker
{
    internal sealed class DaybreakDamageTrackerMod
    {
        public static readonly DaybreakDamageTrackerMod Instance = new();
        public DaybreakDamageTrackerMod Logger => this;
        public void Info(string message) { }
        public void Warn(string message) => throw new Exception(message);
        public void Error(string message) => throw new Exception(message);
        public ModPacket GetPacket() => new();
    }
}

namespace DaybreakDamageTracker.Common.Projectiles
{
    internal static class ProjectileProvenanceRegistry
    {
        public static void ReceiveOwnerOnly(int owner, int identity, int type, DamageRootKey root) { }
    }
}

namespace DaybreakDamageTracker.Common.Config
{
    internal static class ServerConfigEditAuthorization
    {
        public static void RevokeConnection(EncounterPlayerKey connection) { }
    }
    internal sealed class ServerConfigService
    {
        public static ServerConfigService Current = new();
        public PresentationSettings Presentation = new();
        public ResultRecipients Recipients = ResultRecipients.AllActivePlayers;
    }
}

namespace DaybreakDamageTracker.Common.Systems
{
    internal static class PlayerConnectionRegistry
    {
        public static void Update() { }
        public static EncounterPlayerKey GetCurrent(int slot) => new(slot, 1);
        public static bool IsCurrent(EncounterPlayerKey key)
            => key.Generation == 1 && Main.player[key.PlayerIndex].active;
        public static void FlushPendingDisconnects(Action<EncounterPlayerKey> onDisconnect) { }
    }

    internal static class DotDamageSystem
    {
        // Network replays supply a known server root. Local debuff inference is outside this fixture.
        public static void ReceivePrivateDamage(int slot, long serial, int type, int rootType, int buff,
            int damage, DamageRootKey? root, string owner)
            => ClientRuntime.RecordPrivateDamage(new TargetSnapshot(true, type, rootType, new(slot, serial), owner),
                root!.Value, new DamageLeafKey(DamageLeafKind.Debuff, buff), damage);
    }
}

namespace Newtonsoft.Json
{
    internal sealed class JsonConverterAttribute : Attribute
    {
        public JsonConverterAttribute(Type converterType) { }
    }
}

namespace Newtonsoft.Json.Converters
{
    internal sealed class StringEnumConverter { }
}
