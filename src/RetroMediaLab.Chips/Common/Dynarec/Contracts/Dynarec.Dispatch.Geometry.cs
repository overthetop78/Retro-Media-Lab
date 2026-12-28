using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct DispatchGeometry(int AddressBits, int AlignmentShift)
    {
        private NativeAddressTable? Links { get; init; }

        // Seuls les domaines dont le propriétaire garantit une plage dense
        // réservent une case par indice. Les adresses ordinaires restent paginées.
        internal int DirectEntries { get; private init; }
        internal int EntriesPerTable => DirectEntries == 0 ? Limits.DispatchEntries : DirectEntries;
        internal bool NeedsIndexCheck => DirectEntries != 0 &&
            (ulong)DirectEntries != 1UL << (AddressBits - AlignmentShift);

        internal static DispatchGeometry Indexed(int count, int alignmentShift)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
            int bits = System.Numerics.BitOperations.Log2((uint)(count - 1)) + 1;
            var geometry = new DispatchGeometry(checked(bits + alignmentShift), alignmentShift)
            {
                DirectEntries = count
            };
            geometry.Validate();
            return geometry;
        }

        internal DispatchGeometry Bind(NativeAddressTable table) => this with { Links = table };

        // La case reste fixe tant que le domaine existe. Sa valeur est révoquée
        // avant de libérer la cible et relue à chaque branchement.
        internal nint ConstantSlot(ulong pc) =>
            (Links ?? throw Errors.Create(ErrorCode.Session)).SlotAddress(pc);

        internal int Levels => DirectEntries != 0 ? 1 : Math.Max(1, checked((AddressBits - AlignmentShift +
            Limits.DispatchIndexBits - 1) / Limits.DispatchIndexBits));
        internal void Validate()
        {
            if (AddressBits < 1 || AddressBits > Limits.AddressBits ||
                AlignmentShift < 0 || AlignmentShift > AddressBits || AlignmentShift >= Limits.AddressBits ||
                (DirectEntries != 0 && (AddressBits - AlignmentShift > 31 ||
                    (ulong)DirectEntries > 1UL << (AddressBits - AlignmentShift))))
                throw Errors.Create(ErrorCode.Layout);
        }
    }
}
