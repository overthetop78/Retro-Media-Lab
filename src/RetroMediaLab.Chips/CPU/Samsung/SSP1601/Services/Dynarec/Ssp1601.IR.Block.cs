using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.CPU.Samsung.SSP1601;

internal sealed partial class Ssp1601InstructionEmitter
{
    private static bool HasImmediateWord(int instruction)
    {
        int group = instruction >> 9;
        if (group is 4 or 6 or 0x24 or 0x26) return true;
        int operation = group & 0x70;
        return (operation is 0x10 or 0x30 or 0x40 or 0x50 or 0x60 or 0x70) && (group & 15) == 4;
    }

    internal J.IrBlock? Compile(ReadOnlySpan<byte> program)
    {
        if (program.Length != N.ProgramBytes || _key.Pc > N.WordMask)
            throw new InvalidOperationException(N.StateError);
        uint address = (uint)_key.Pc;
        int start = checked((int)address * sizeof(ushort));
        int cursor = start;
        uint cycles = 0;
        int instructions = 0;
        // Un bloc ne traverse pas de page de dépendance ni la fin de l’espace mot.
        int end = Math.Min(program.Length, (start & ~(N.CodePageBytes - 1)) + N.CodePageBytes);
        while (cursor + sizeof(ushort) <= end && instructions < N.MaximumBlockInstructions)
        {
            int instruction = BinaryPrimitives.ReadUInt16LittleEndian(program.Slice(cursor, sizeof(ushort)));
            int bytes = HasImmediateWord(instruction) ? 2 * sizeof(ushort) : sizeof(ushort);
            if (cursor + bytes > end) break;
            uint pc = (uint)(cursor / sizeof(ushort));
            _b.Checkpoint(pc, cycles);
            AdvancePc();
            uint cost = EmitInstruction(instruction, cycles);
            cycles = checked(cycles + cost);
            cursor += bytes;
            instructions++;
            if (cost != 0)
            {
                // Le contrôle ShouldYield suit le décrément des cycles dans le chemin existant.
                J.Value yield = _b.Call((int)N.Helper.ShouldYield, J.IrType.I32, [], cyclesBeforeCall: cost);
                _b.Guard(yield, Destination(), J.Exit.Stopped, cycles);
            }
            if (EndsBlock(instruction)) break;
        }
        if (cycles == 0) return null;
        var terminal = new J.Terminal(U(1), Destination(), Destination(), cycles, J.Exit.Dispatch);
        ReadOnlySpan<byte> snapshot = program.Slice(start, cursor - start);
        J.Dependency[] dependencies = [new(N.ProgramSpace, (ulong)start, (ulong)snapshot.Length)];
        return _b.Finish(terminal, snapshot, dependencies);
    }
}
