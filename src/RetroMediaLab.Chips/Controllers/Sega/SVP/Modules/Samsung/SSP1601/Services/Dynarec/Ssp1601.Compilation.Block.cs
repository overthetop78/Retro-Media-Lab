using System.Buffers.Binary;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using SspConstants = RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal sealed partial class Ssp1601InstructionEmitter
{
    private static bool HasImmediateWord(int instruction)
    {
        int group = instruction >> 9;
        if (group is 4 or 6 or 0x24 or 0x26) return true;
        int operation = group & 0x70;
        return (operation is 0x10 or 0x30 or 0x40 or 0x50 or 0x60 or 0x70) && (group & 15) == 4;
    }

    private void FinishInstruction(uint cost, bool stop)
    {
        if (cost != 0)
        {
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None,
                Dynarec.Value.None, Dynarec.Value.None, immediate: cost);
            Dynarec.Value yield = CallValue(SspConstants.Helper.ShouldYield, U(cost));
            if (!stop)
                _b.Effect(Dynarec.IrOp.Guard, Eq(yield, U(0)), Dynarec.Value.None,
                    Dynarec.Value.None, immediate: (ulong)Dynarec.ExitReason.Stop,
                    auxiliary: Snapshot(true));
        }
        if (stop) _b.Exit(Dynarec.ExitReason.Stop, Snapshot(true));
    }

    internal Dynarec.IrRegion Compile(ReadOnlySpan<byte> program)
    {
        if (program.Length != SspConstants.ProgramBytes || _key.Pc > SspConstants.WordMask ||
            _key.Mode != 0 || _key.Variant != 0 || _key.MemoryView != 0 || _key.Continuation != 0)
            throw new InvalidOperationException(SspConstants.StateError);
        int start = checked((int)_key.Pc * sizeof(ushort));
        int cursor = start;
        int instructions = 0;
        int end = Math.Min(program.Length, (start & ~(SspConstants.CodePageBytes - 1)) + SspConstants.CodePageBytes);
        while (cursor + sizeof(ushort) <= end && instructions < SspConstants.MaximumBlockInstructions)
        {
            ushort instruction = BinaryPrimitives.ReadUInt16LittleEndian(program.Slice(cursor, sizeof(ushort)));
            int bytes = HasImmediateWord(instruction) ? 2 * sizeof(ushort) : sizeof(ushort);
            // The operand can be read by a service across a dependency-page boundary.
            // Only instruction words are embedded in this region.
            uint pc = (uint)(cursor / sizeof(ushort));
            int before = Snapshot(false);
            _b.Effect(Dynarec.IrOp.Guard, Eq(Word(Pc), U(pc)), Dynarec.Value.None,
                Dynarec.Value.None, immediate: (ulong)Dynarec.ExitReason.Stop, auxiliary: before);
            _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: SspConstants.MaximumInstructionCycles, auxiliary: before);
            _b.AddDependency(new(SspConstants.ProgramSpace, (ulong)cursor, sizeof(ushort), instruction));
            AdvancePc();
            uint cost = EmitInstruction(instruction);
            instructions++;
            if (_terminated) return _b.Finish(_entry);
            FinishInstruction(cost, false);
            cursor += bytes;
            if (EndsBlock(instruction)) break;
        }
        if (instructions == 0) throw new InvalidOperationException(SspConstants.StateError);
        _b.Exit(Dynarec.ExitReason.None, Snapshot(true));
        return _b.Finish(_entry);
    }
}
