using StoneshardMP.Memory;
using StoneshardMP.Net.Packets;

namespace StoneshardMP.Features.Combat;

/// <summary>Player to player: one player's attack, shot, spell or skill hit another player's stand-in (their game resolves
/// it against the stand-in, which carries their real defensive stats), and the damage it did - already after armour and
/// resistances - goes to their game (FriendlyFire), where it comes off their real character.</summary>
public readonly record struct PlayerHitPacket(float Damage) : IPacket
{
    public const byte PacketId = 75;

    public byte Id => PacketId;

    public void Write(ref SpanReadWrite writer) => writer.Write(Damage);

    public static PlayerHitPacket Read(ref SpanReadWrite reader) => new(Damage: reader.Read<float>());
}
