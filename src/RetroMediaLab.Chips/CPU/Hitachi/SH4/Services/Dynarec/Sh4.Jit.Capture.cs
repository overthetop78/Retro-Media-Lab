using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4RecompilerDriver
{
    private readonly record struct CapturedInstruction(uint Address, ushort Opcode);
    private List<CapturedInstruction>? _portableCapturedWords;

    internal ushort ReadInstruction16(uint pc)
    {
        ushort opcode = _addressSpace.ReadGuestInstruction(pc);
        _portableCapturedWords?.Add(new(pc, opcode));
        return opcode;
    }

    internal J.CaptureResult CapturePortableIR(J.Key key)
    {
        if (_portableCapturedWords is not null || key.Pc != Context.ProgramCounter ||
            _portableFrontend is null)
            throw new InvalidOperationException(N.StateError);
        var acquired = new List<CapturedInstruction>();
        _portableCapturedWords = acquired;
        try
        {
            var block = new Sh4RuntimeBlockInfo
            {
                Address = PortablePhysicalPC,
                VirtualAddress = unchecked((uint)key.Pc),
                FpuConfiguration = Context.Fpscr
            };
            if (!_decoder.DecodeBlock(block, Sh4Scheduler.TimeSlice / 2))
                return new(J.CaptureStatus.Unsupported, null);
            _blocks.PrepareCapturedBlock(block);
            Sh4Shil.AnalyseBlock(block, this);
            if (block.GuestCodeSize == 0 || acquired.Count == 0)
                return new(J.CaptureStatus.Unsupported, null);

            byte[] snapshot = new byte[checked(acquired.Count * N.CapturedInstructionBytes)];
            int cursor = 0;
            foreach (CapturedInstruction instruction in acquired)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(snapshot.AsSpan(cursor), instruction.Address);
                BinaryPrimitives.WriteUInt16LittleEndian(snapshot.AsSpan(cursor + sizeof(uint)), instruction.Opcode);
                cursor += N.CapturedInstructionBytes;
            }
            byte[] raw = _portableFrontend.MapCodeRange(block.Address, block.GuestCodeSize)
                ? _portableFrontend.CopyCapturedCode(block.Address, block.GuestCodeSize)
                : [];
            var dependencies = new List<J.Dependency>();
            uint pageBytes = 1u << N.DependencyPageShift;
            ulong cursorAddress = block.Address;
            ulong endAddress = cursorAddress + block.GuestCodeSize;
            while (cursorAddress < endAddress)
            {
                uint address = unchecked((uint)cursorAddress);
                uint part = (uint)Math.Min(endAddress - cursorAddress, pageBytes - (address & (pageBytes - 1)));
                dependencies.Add(new(N.CodeSpace, CanonicalCodeAddress(address), part));
                cursorAddress += part;
            }
            J.IrBlock result = new Sh4PortableEmitter(key, block).Compile(snapshot, dependencies.ToArray(), block.Address, raw);
            return new(J.CaptureStatus.Ready, result);
        }
        catch (Sh4InstructionException)
        {
            // The cold fetch will raise the architectural exception through the existing path.
            return new(J.CaptureStatus.Unsupported, null);
        }
        finally { _portableCapturedWords = null; }
    }

    private bool _portableColdFault;

    internal uint ExecutePortableColdStep()
    {
        Sh4Cycles previous = _cycles;
        _portableColdFault = false;
        try
        {
            _cycles = _portableColdCycles;
            return ExecutePortableColdInstruction();
        }
        catch (Sh4InstructionException)
        {
            _portableColdFault = true;
            throw;
        }
        finally { _cycles = previous; }
    }
}
