using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private readonly Dynarec.RegionBuilder _b;
    private readonly Dynarec.TranslationLocation _key;
    private readonly Dynarec.TranslationLocation _root;
    private readonly ulong _recipe;
    private readonly Sh4RuntimeBlockInfo _block;
    private readonly int _entry;
    private readonly Stack<int> _joins = [];
    private uint _chargedCycles;
    private bool _hasCheckpoint, _controlCheckRequired, _directControlWrite;
    private ulong _checkpointPc;

    private void BeginIf(Dynarec.Value condition)
    {
        ForgetOrdinary();
        int taken = _b.CreateBlock(), next = _b.CreateBlock();
        _b.Branch(condition, taken, next);
        _joins.Push(next);
        _b.SelectBlock(taken);
    }

    private void EndIf()
    {
        ForgetOrdinary();
        int next = _joins.Pop();
        _b.Jump(next);
        _b.SelectBlock(next);
    }

    private void Charge(uint cycles)
    {
        uint additional = checked(cycles - _chargedCycles);
        if (additional != 0)
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None,
                Dynarec.Value.None, Dynarec.Value.None, immediate: additional);
    }

    private void Checkpoint(ulong pc, uint cycles)
    {
        if (_hasCheckpoint && pc == _checkpointPc && cycles == _chargedCycles) return;
        Charge(cycles);
        _chargedCycles = cycles;
        int offset = unchecked((int)((uint)pc - _block.VirtualAddress));
        if (offset != 0) PublishIssueState(_block.InstructionTimingBefore[offset].IssueState);
        if (_controlCheckRequired)
        {
            Dynarec.Value mode = LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64);
            Dynarec.Value variant = LoadState(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64);
            Dynarec.Value sameMode = EmitBinary(Dynarec.IrOp.Equal, mode, Constant(_key.Mode), Dynarec.DataType.I32);
            Dynarec.Value sameVariant = EmitBinary(Dynarec.IrOp.Equal, variant, Constant(_key.Variant), Dynarec.DataType.I32);
            int exit = Destination(U(checked((uint)pc)));
            _b.Effect(Dynarec.IrOp.Guard, Binary(Dynarec.IrOp.And, sameMode, sameVariant),
                Dynarec.Value.None, Dynarec.Value.None,
                immediate: (ulong)Dynarec.ExitReason.Stop, auxiliary: exit);
            _controlCheckRequired = false;
        }
        _hasCheckpoint = true;
        _checkpointPc = pc;
    }

    private void Guard(Dynarec.Value condition, Dynarec.Value pc, Dynarec.ExitReason reason, uint cycles)
    {
        int leave = _b.CreateBlock(), next = _b.CreateBlock();
        _b.Branch(condition, leave, next);
        _b.SelectBlock(leave);
        Charge(cycles);
        _b.Exit(reason, Destination(pc));
        _b.SelectBlock(next);
    }

    private Dynarec.Value CallService(Sh4CompilationConstants.Helper helper,
        Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
    {
        ForgetOrdinary();
        if (helper is Sh4CompilationConstants.Helper.SyncSr or Sh4CompilationConstants.Helper.SyncFpscr or
            Sh4CompilationConstants.Helper.Prefetch or Sh4CompilationConstants.Helper.Illegal or
            Sh4CompilationConstants.Helper.RaiseException or Sh4CompilationConstants.Helper.Fallback or
            Sh4CompilationConstants.Helper.UpdateInterrupts or
            Sh4CompilationConstants.Helper.SynchronizeTime or
            Sh4CompilationConstants.Helper.FloatCommit32 or Sh4CompilationConstants.Helper.FloatCommit64)
            _controlCheckRequired = true;
        bool vectorMath = helper is Sh4CompilationConstants.Helper.FloatInnerProduct
            or Sh4CompilationConstants.Helper.FloatTransform;
        Dynarec.StateBinding[] beforeBindings = vectorMath
            ? [new(Field((int)Sh4ContextLayout.Pc, Dynarec.DataType.I32),
                U(unchecked(_block.VirtualAddress + (uint)_block.Opcodes[_operationIndex].GuestOffset + sizeof(ushort))))]
            : [];
        int before = _b.AddExit(_key, beforeBindings, false);
        Dynarec.Value result = _b.Call((int)helper, arguments, type, before, out int site);
        // CompleteDispatch already published the post-interrupt key. Preserve
        // those fields if the service has also requested an immediate exit.
        int after = helper is Sh4CompilationConstants.Helper.UpdateInterrupts or Sh4CompilationConstants.Helper.SynchronizeTime
            ? _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
                [new(Dynarec.LocationField.Pc, result)])
            : ResumeExit((int)helper, result, vectorMath ? beforeBindings[0].Value : null);
        _b.SetCallSuccessExit(site, after);
        return result;
    }

    private Dynarec.Value ReadNativeMemory(Dynarec.Value address, Dynarec.DataType type,
        Dynarec.MemoryAccess access)
    {
        int before = _b.AddExit(_key, [], false), after = _b.AddExit(_key, [], true);
        Dynarec.Value result = _b.Emit(Dynarec.IrOp.LoadMemory, type, address,
            immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
        _memorySuccessExits.Add(result.Id, ResumeExit(type == Dynarec.DataType.I64
            ? Sh4CompilationConstants.ResumeReadWide : Sh4CompilationConstants.ResumeReadWord, result));
        return result;
    }

    private void WriteNativeMemory(Dynarec.Value address, Dynarec.Value value,
        Dynarec.MemoryAccess access)
    {
        _controlCheckRequired = true;
        int before = _b.AddExit(_key, [], false), after = ResumeExit(Sh4CompilationConstants.ResumeWrite, Dynarec.Value.None);
        _b.Effect(Dynarec.IrOp.StoreMemory, address, value, Dynarec.Value.None,
            immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
    }
    private static readonly Dynarec.StateField[] Fields = CreateFields();

    internal static Dynarec.FieldSet HelperWrittenFields(bool preservesRegisterFiles = false)
        => new(false, Fields.Where(field => field.Offset != Sh4CompilationConstants.ResumeWordOffset &&
            field.Offset != Sh4CompilationConstants.ResumeWideOffset &&
            (!preservesRegisterFiles || field.Offset < Sh4ContextLayout.ExtendedFloatingRegisters ||
                field.Offset >= Sh4ContextLayout.Macl)).Select(field => field.Id).ToArray());
    internal static Dynarec.FieldSet FloatingHelperFields(bool includeRegisters)
        => new(false, Fields.Where(field => field.Offset == Sh4ContextLayout.Fpscr ||
            includeRegisters && field.Offset >= Sh4ContextLayout.ExtendedFloatingRegisters &&
            field.Offset < Sh4ContextLayout.GeneralRegisters).Select(field => field.Id).ToArray());

    private static Dynarec.StateField[] CreateFields()
    {
        var fields = new List<Dynarec.StateField>();
        for (int offset = 0; offset < Sh4ContextLayout.Size; offset += sizeof(uint))
        {
            bool wide = offset == Sh4CompilationConstants.KeyModeOffset ||
                offset == Sh4CompilationConstants.KeyVariantOffset || offset == Sh4CompilationConstants.InstructionPointOffset ||
                offset == Sh4CompilationConstants.ResumeWideOffset;
            fields.Add(new(fields.Count, offset, wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32));
            if (wide) offset += sizeof(uint);
        }
        for (int offset = (int)Sh4ContextLayout.ExtendedFloatingRegisters;
             offset < (int)Sh4ContextLayout.GeneralRegisters; offset += sizeof(float))
            fields.Add(new(fields.Count, offset, Dynarec.DataType.F32));
        fields.Add(new(fields.Count, Sh4CompilationConstants.ResumeWordOffset, Dynarec.DataType.F32));
        fields.Add(new(fields.Count, Sh4CompilationConstants.ResumeWideOffset, Dynarec.DataType.F64));
        return fields.ToArray();
    }
    private static int Field(int offset, Dynarec.DataType type)
    {
        for (int field = 0; field < Fields.Length; field++)
            if (Fields[field].Offset == offset && Fields[field].Type == type) return field;
        throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
    }
    private Dynarec.Value LoadState(int offset, Dynarec.DataType type)
        => _b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: Field(offset, type));
    private void StoreState(int offset, Dynarec.Value value,
        Dynarec.Value? byteIndex = null, int spanBytes = 0)
    {
        ForgetOrdinary(offset, byteIndex is null ? Dynarec.Bytes(value.Type) : spanBytes);
        _b.Effect(Dynarec.IrOp.StoreState, value, byteIndex ?? Dynarec.Value.None, Dynarec.Value.None,
            immediate: checked((ulong)spanBytes), auxiliary: Field(offset, value.Type));
    }
    private Dynarec.Value Constant(uint value) => _b.Constant(Dynarec.DataType.I32, value);
    private Dynarec.Value Constant(ulong value) => _b.Constant(Dynarec.DataType.I64, value);
    private Dynarec.Value EmitUnary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)
        => _b.Emit(operation, type, value);
    private Dynarec.Value EmitBinary(Dynarec.IrOp operation, Dynarec.Value first,
        Dynarec.Value second, Dynarec.DataType type) => _b.Emit(operation, type, first, second);
    private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
        => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);

    internal Sh4PortableEmitter(Dynarec.TranslationLocation key, Sh4RuntimeBlockInfo block,
        ulong recipe, Dynarec.TranslationLocation root)
    {
        _key = key;
        _root = root;
        _recipe = recipe;
        _block = block;
        _b = new(new(new Guid(Sh4CompilationConstants.FrontendId), Sh4CompilationConstants.FrontendRevision,
            Sh4CompilationConstants.StateRevision, Sh4CompilationConstants.HelperRevision),
            key, checked((int)Sh4ContextLayout.Size), Fields);
        _entry = _b.CreateBlock();
        _b.SelectBlock(_entry);
    }

    private Dynarec.Value U(uint value) => Constant(value);
    private Dynarec.Value Binary(Dynarec.IrOp operation, Dynarec.Value first, Dynarec.Value second)
        => _b.Emit(operation, first.Type, first, second);
    private Dynarec.Value Add(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Add, first, second);
    private Dynarec.Value Sub(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Subtract, first, second);
    private Dynarec.Value And(Dynarec.Value first, uint bits) => Binary(Dynarec.IrOp.And, first, U(bits));
    private Dynarec.Value Or(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Or, first, second);
    private Dynarec.Value Xor(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Xor, first, second);
    private Dynarec.Value Not(Dynarec.Value value) => EmitUnary(Dynarec.IrOp.Not, value, value.Type);
    private Dynarec.Value Zero(Dynarec.Value value) => EmitBinary(Dynarec.IrOp.Equal, value, U(0), Dynarec.DataType.I32);
    private Dynarec.Value NonZero(Dynarec.Value value) => EmitBinary(Dynarec.IrOp.LessUnsigned, U(0), value, Dynarec.DataType.I32);

    private Dynarec.Value Read(Sh4ShilParameter parameter, Dynarec.DataType type = Dynarec.DataType.I32, int lane = 0)
    {
        if (parameter.IsImmediate)
        {
            if (lane != 0 || type != Dynarec.DataType.I32)
                throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
            return U(parameter.Immediate);
        }
        if (!parameter.IsRegister || (uint)lane >= (uint)parameter.Count)
            throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
        int offset = checked((int)parameter.GetRegisterOffset() + lane * sizeof(uint));
        return LoadState(offset, type);
    }

    private void Write(Sh4ShilParameter parameter, Dynarec.Value value, int lane = 0)
    {
        if (!parameter.IsRegister || (uint)lane >= (uint)parameter.Count)
            throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
        int offset = checked((int)parameter.GetRegisterOffset() + lane * sizeof(uint));
        StoreState(offset, value);
        // SHIL control writes can precede their cached-key refresh (FRCHG/FSCHG).
        if (offset == Sh4ContextLayout.Fpscr || offset == Sh4ContextLayout.SrStatus)
            _directControlWrite = true;
    }

    private Dynarec.Value Extend(Dynarec.Value value, bool signed)
        => EmitUnary(signed ? Dynarec.IrOp.SignExtend : Dynarec.IrOp.ZeroExtend, value, Dynarec.DataType.I64);
    private Dynarec.Value Low(Dynarec.Value value) => EmitUnary(Dynarec.IrOp.Truncate, value, Dynarec.DataType.I32);
    private Dynarec.Value High(Dynarec.Value value)
        => Low(EmitBinary(Dynarec.IrOp.ShiftRight, value, U(Sh4CompilationConstants.RegisterBits), Dynarec.DataType.I64));
}
