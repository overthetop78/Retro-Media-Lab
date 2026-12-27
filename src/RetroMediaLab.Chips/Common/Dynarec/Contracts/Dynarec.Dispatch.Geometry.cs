using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct DispatchGeometry(int AddressBits, int AlignmentShift)
    {
        internal int Levels => Math.Max(1, checked((AddressBits - AlignmentShift +
            Limits.DispatchIndexBits - 1) / Limits.DispatchIndexBits));
        internal void Validate()
        {
            if (AddressBits < 1 || AddressBits > Limits.AddressBits ||
                AlignmentShift < 0 || AlignmentShift > AddressBits || AlignmentShift >= Limits.AddressBits)
                throw Errors.Create(ErrorCode.Layout);
        }
    }
}
