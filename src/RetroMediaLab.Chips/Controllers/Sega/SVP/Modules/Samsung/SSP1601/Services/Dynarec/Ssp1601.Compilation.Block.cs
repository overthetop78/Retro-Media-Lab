using System.Buffers.Binary;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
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

    internal JitApi.IrBlock? Compile(ReadOnlySpan<byte> program)
    {
        if (program.Length != SspConstants.ProgramBytes || _key.Pc > SspConstants.WordMask)
            throw new InvalidOperationException(SspConstants.StateError);
        uint address = (uint)_key.Pc;
        int start = checked((int)address * sizeof(ushort));
        int cursor = start;
        uint cycles = 0;
        int instructions = 0;
        // Un bloc ne traverse pas de page de dépendance ni la fin de l’espace mot.
        int end = Math.Min(program.Length, (start & ~(SspConstants.CodePageBytes - 1)) + SspConstants.CodePageBytes);
        while (cursor + sizeof(ushort) <= end && instructions < SspConstants.MaximumBlockInstructions)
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
                JitApi.Value yield = _b.Call((int)SspConstants.Helper.ShouldYield, JitApi.IrType.I32, [], cyclesBeforeCall: cost);
                _b.Guard(yield, Destination(), JitApi.Exit.Stopped, cycles);
            }
            if (EndsBlock(instruction)) break;
        }
        if (cycles == 0) return null;
        var terminal = new JitApi.Terminal(U(1), Destination(), Destination(), cycles, JitApi.Exit.Dispatch);
        ReadOnlySpan<byte> snapshot = program.Slice(start, cursor - start);
        JitApi.Dependency[] dependencies = [new(SspConstants.ProgramSpace, (ulong)start, (ulong)snapshot.Length)];
        return _b.Finish(terminal, snapshot, dependencies);
    }
}
