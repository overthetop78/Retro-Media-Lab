using System.Buffers.Binary;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;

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

    internal Dynarec.IrRegion? CapturePortableIR(Dynarec.TranslationLocation key)
    {
        if (_portableCapturedWords is not null || Sh4CompilationConstants.GuestPc(key.Pc) != Context.ProgramCounter ||
            _portableFrontend is null)
            throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        var acquired = new List<CapturedInstruction>();
        _portableCapturedWords = acquired;
        try
        {
            uint budget = Sh4CompilationConstants.BudgetAt(key.Pc);
            var block = new Sh4RuntimeBlockInfo
            {
                Address = Mmu.Enabled ? PortablePhysicalPC : Sh4CompilationConstants.GuestPc(key.Pc),
                VirtualAddress = Sh4CompilationConstants.GuestPc(key.Pc),
                IssueState = Sh4CompilationConstants.IssueAt(key.Pc),
#if RML_DYNAREC_COUNTERS
                ObserveBoundary = Context.ObserveBoundary is not null,
#endif
                EndsAtDeadline = budget != 0,
                FpuConfiguration = Context.Fpscr
            };
            if (!_decoder.DecodeBlock(block, budget == 0 ? Sh4Scheduler.TimeSlice / 2 : budget))
                return null;
            _blocks.PrepareCapturedBlock(block);
            Sh4Shil.AnalyseBlock(block, this);
            if (block.GuestCodeSize == 0 || acquired.Count == 0)
                return null;

            byte[] snapshot = new byte[checked(acquired.Count * Sh4CompilationConstants.CapturedInstructionBytes)];
            int cursor = 0;
            foreach (CapturedInstruction instruction in acquired)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(snapshot.AsSpan(cursor), instruction.Address);
                BinaryPrimitives.WriteUInt16LittleEndian(snapshot.AsSpan(cursor + sizeof(uint)), instruction.Opcode);
                cursor += Sh4CompilationConstants.CapturedInstructionBytes;
            }
            byte[] raw = !block.ReadOnly && _portableFrontend.MapCodeRange(block.Address, block.GuestCodeSize)
                ? _portableFrontend.CopyCapturedCode(block.Address, block.GuestCodeSize)
                : [];
            var dependencies = new List<Dynarec.CodeDependency>();
            uint pageBytes = 1u << Sh4CompilationConstants.DependencyPageShift;
            ulong cursorAddress = block.Address;
            ulong endAddress = cursorAddress + block.GuestCodeSize;
            while (cursorAddress < endAddress)
            {
                uint address = unchecked((uint)cursorAddress);
                uint part = (uint)Math.Min(endAddress - cursorAddress, pageBytes - (address & (pageBytes - 1)));
                uint canonical = CanonicalCodeAddress(address);
                dependencies.Add(new(Sh4CompilationConstants.CodeSpace, canonical, part,
                    _portableFrontend.CodeGeneration(canonical)));
                cursorAddress += part;
            }
            Dynarec.CodeDependency[] capturedDependencies = dependencies.ToArray();
            ulong fingerprint = Sh4PortableFrontend.ResumeFingerprint(key, snapshot);
            Dynarec.IrRegion result = new Sh4PortableEmitter(key, block, fingerprint, key)
                .Compile(snapshot, capturedDependencies, block.Address, raw);
            _portableFrontend.RememberResumeSource(fingerprint, key, block, snapshot, capturedDependencies, raw);
            return result;
        }
        catch (Sh4InstructionException)
        {
            // The cold fetch will raise the architectural exception through the existing path.
            return null;
        }
        finally { _portableCapturedWords = null; }
    }

    internal uint ExecutePortableColdStep() => ExecutePortableColdInstruction();
}
