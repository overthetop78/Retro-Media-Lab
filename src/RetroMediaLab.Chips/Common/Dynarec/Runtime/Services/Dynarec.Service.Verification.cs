namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ServiceSet
    {
        internal void Verify(IrRegion region, HostAbi abi)
        {
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                {
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        VerifyMemory(region, instruction, abi);
                        continue;
                    }
                    if (instruction.Op != IrOp.Service) continue;
                    if ((uint)instruction.Auxiliary >= (uint)region.Calls.Length)
                        throw Errors.Create(ErrorCode.Service);
                    ServiceCallSite call = region.Calls[instruction.Auxiliary];
                    ServiceDefinition definition = Get(call.Service);
                    if ((uint)call.FaultExitMap >= (uint)region.Exits.Length ||
                        (uint)call.SuccessExitMap >= (uint)region.Exits.Length ||
                        region.Exits[call.FaultExitMap].EffectCommitted ||
                        !region.Exits[call.SuccessExitMap].EffectCommitted ||
                        call.Arguments.Length != definition.Parameters.Length ||
                        (definition.Result is { } result
                            ? instruction.Result.IsNone || instruction.Result.Type != result
                            : !instruction.Result.IsNone))
                        throw Errors.Create(ErrorCode.Service);
                    for (int i = 0; i < call.Arguments.Length; i++)
                        if (call.Arguments[i].Type != definition.Parameters[i])
                            throw Errors.Create(ErrorCode.Service);
                    foreach (int field in definition.Effects.Reads.Fields)
                        if ((uint)field >= (uint)region.Fields.Length)
                            throw Errors.Create(ErrorCode.Service);
                    foreach (int field in definition.Effects.Writes.Fields)
                        if ((uint)field >= (uint)region.Fields.Length)
                            throw Errors.Create(ErrorCode.Service);
                    // The service owns fields that it writes. An exit snapshot
                    // must not overwrite those fields with pre-call SSA values.
                    foreach (StateBinding binding in region.Exits[call.SuccessExitMap].Bindings)
                        if (definition.Effects.Writes.Contains(binding.Field))
                            throw Errors.Create(ErrorCode.Service);
                }
        }

        private void VerifyMemory(IrRegion region, IrInstruction instruction, HostAbi abi)
        {
            MemoryAccess access = region.Accesses[instruction.Auxiliary];
            bool load = instruction.Op == IrOp.LoadMemory;
            Value value = load ? instruction.Result : instruction.B;
            ServiceDefinition definition = Get(load ? access.ReadService : access.WriteService);
            bool vector = value.Type == DataType.V128;
            DataType pointer = abi.PointerBytes == sizeof(ulong) ? DataType.I64 : DataType.I32;
            DataType scalar = value.Type is DataType.F32 or DataType.F64 ? value.Type
                : access.Bytes <= sizeof(uint) ? DataType.I32 : DataType.I64;
            int parameters = load && !vector ? 1 : 2;
            if (!definition.WithContext || definition.Parameters.Length != parameters ||
                definition.Parameters[0] != DataType.I64 ||
                definition.Result != (load && !vector ? scalar : (DataType?)null))
                throw Errors.Create(ErrorCode.Service);
            if (parameters == 2 && definition.Parameters[1] != (vector ? pointer : scalar))
                throw Errors.Create(ErrorCode.Service);
            foreach (int field in definition.Effects.Reads.Fields)
                if ((uint)field >= (uint)region.Fields.Length) throw Errors.Create(ErrorCode.Service);
            foreach (int field in definition.Effects.Writes.Fields)
                if ((uint)field >= (uint)region.Fields.Length) throw Errors.Create(ErrorCode.Service);
            foreach (StateBinding binding in region.Exits[(int)instruction.High].Bindings)
                if (definition.Effects.Writes.Contains(binding.Field)) throw Errors.Create(ErrorCode.Service);
        }
    }
}
