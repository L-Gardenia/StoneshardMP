using StoneForge;
using StoneshardMP.Memory;
using StoneshardMP.Net.Packets;

namespace StoneshardMP.Features.Combat;

/// <summary>Player to player: a movement spell (Planar Exchange) swapped this player's stand-in with the caster, so this
/// player's real character is moved to the cell their stand-in went to.</summary>
public readonly record struct PlayerMovedPacket(short CellX, short CellY) : IPacket
{
    public const byte PacketId = 78;

    public byte Id => PacketId;

    /// <summary>The cell their stand-in was moved to.</summary>
    public Cell Cell => new(CellX, CellY);

    public void Write(ref SpanReadWrite writer)
    {
        writer.Write(CellX);
        writer.Write(CellY);
    }

    public static PlayerMovedPacket Read(ref SpanReadWrite reader) => new(
        CellX: reader.Read<short>(),
        CellY: reader.Read<short>());
}
