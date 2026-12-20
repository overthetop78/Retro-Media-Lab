using System.Buffers.Binary;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly byte[] _io = new byte[Sh7095Constants.RegisterBytes];

    private uint Io32(int offset) => BinaryPrimitives.ReadUInt32BigEndian(_io.AsSpan(offset, 4));

    private void SetIo32(int offset, uint value) => BinaryPrimitives.WriteUInt32BigEndian(_io.AsSpan(offset, 4), value);
}
