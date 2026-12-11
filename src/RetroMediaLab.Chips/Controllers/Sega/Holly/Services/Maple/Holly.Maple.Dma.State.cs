using System.Buffers.Binary;
using System.Diagnostics;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyMapleDma
{
    private int _schedulerId = -1;
    internal int SchedulerId => _schedulerId;

    internal bool DdtPendingReset;
    internal readonly List<(uint Address, int Start, int Count)> DmaOut = new();
    private uint[] _replyWords = [];
    private int _replyWordCount;
    // DMA RAM occupies area 3 (26 offset bits). A START descriptor consumes
    // two control words and at least one request word, and yields at most one reply.

    internal void ClearDmaReplies()
    {
        DmaOut.Clear();
        _replyWordCount = 0;
    }

    internal Span<uint> ReserveDmaReply(uint address, int count)
    {
        if ((uint)count > DmaOutputWordCount)
            throw new System.IO.InvalidDataException(HollyDiagnostics.MapleDMAReplyLength);
        if (DmaOut.Count >= MaximumDmaReplyCount || _replyWordCount > MaximumDmaReplyWords - count)
            throw new System.IO.InvalidDataException(HollyDiagnostics.MapleDMAReplyTotal);
        int start = _replyWordCount;
        int end = checked(start + count);
        if (end > _replyWords.Length)
        {
            int growth = _replyWords.Length <= Array.MaxLength / 2 ? _replyWords.Length * 2 : Array.MaxLength;
            Array.Resize(ref _replyWords, Math.Min(MaximumDmaReplyWords,
                Math.Max(end, Math.Max(DmaOutputWordCount, growth))));
        }
        DmaOut.Add((address, start, count));
        _replyWordCount = end;
        return _replyWords.AsSpan(start, count);
    }

    internal ReadOnlySpan<uint> GetDmaReply(int start, int count) =>
        _replyWords.AsSpan(start, count);
    internal bool SdckbOccupied;

}
