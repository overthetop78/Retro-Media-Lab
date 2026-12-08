using System.Buffers.Binary;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public const int ContextSize = C.ContextBytes;

    public static bool CanLoadContext(ReadOnlySpan<byte> data) => data.Length == ContextSize && BinaryPrimitives.ReadUInt32LittleEndian(data) == C.ContextSignature
        && data[C.DmaNextChannelOffset] <= 1 && data[C.RefreshCompareReadOffset] <= 3 && data[C.WatchdogOverflowReadOffset] <= 3
        && CanLoadRefreshState(data)
        && CanLoadSerialState(data)
        && global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2<CpuBus>.CanLoadContext(data.Slice(4, global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2<CpuBus>.ContextSize));
}
