namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static CodeFingerprint Fingerprint(CacheImageKind kind, HostLayout layout)
    {
        if (kind is not (CacheImageKind.Entry or CacheImageKind.MissingCode))
            throw Errors.Create(ErrorCode.Code);
        using var writer = new FingerprintWriter();
        writer.Number((byte)kind);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Number((byte)layout.TimingModel);
        writer.Integer(layout.OutgoingBytes);
        return writer.Finish();
    }

    internal static CodeFingerprint Fingerprint(IrRegion region, HostLayout layout,
        GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch)
    {
        using var writer = new FingerprintWriter();
        writer.Number((byte)CacheImageKind.Region);
        writer.Number(Limits.NativeCodeRevision);
        writer.Number((byte)layout.Target.Architecture);
        writer.Number((byte)layout.Target.System);
        writer.Flag(layout.GuestFloatingEnvironment);
        writer.Flag(layout.UsesVectorRegisters);
        writer.Number((byte)layout.TimingModel);
        writer.Integer(layout.OutgoingBytes);
        writer.Integer(dispatch.AddressBits); writer.Integer(dispatch.AlignmentShift);
        writer.Integer(dispatch.DirectEntries);
        writer.Guid(region.Identity.Frontend);
        writer.Number(region.Identity.Revision);
        writer.Number(region.Identity.StateLayout);
        writer.Number(region.Identity.ServiceLayout);
        Location(region.Location);
        writer.Integer(region.StateBytes); writer.Integer(region.Entry);
        writer.Integer(region.Entries.Length);
        foreach (RegionEntry entry in region.Entries) { Location(entry.Location); writer.Integer(entry.Block); }
        writer.Integer(region.Types.Length);
        foreach (DataType type in region.Types) writer.Number((byte)type);
        writer.Integer(region.Fields.Length);
        foreach (StateField field in region.Fields)
        {
            writer.Integer(field.Id); writer.Integer(field.Offset); writer.Number((byte)field.Type);
        }
        writer.Integer(memory.Count);
        for (int i = 0; i < memory.Count; i++)
        {
            MemorySpaceSpec space = memory.Space(i);
            writer.Number(space.Id); writer.Integer(space.AddressBits); writer.Integer(space.PageShift);
        }
        writer.Integer(region.Accesses.Length);
        foreach (MemoryAccess access in region.Accesses)
        {
            writer.Number(access.Space); writer.Integer(access.Bytes); writer.Integer(access.Alignment);
            writer.Flag(access.BigEndian); writer.Flag(access.Signed);
            writer.Integer(access.ReadService); writer.Integer(access.WriteService);
        }
        writer.Integer(region.Exits.Length);
        foreach (ExitMap map in region.Exits)
        {
            Location(map.Location); writer.Flag(map.EffectCommitted);
            writer.Integer(map.Bindings.Length);
            foreach (StateBinding binding in map.Bindings) { writer.Integer(binding.Field); Value(binding.Value); }
            writer.Integer(map.LocationValues.Length);
            foreach (LocationBinding binding in map.LocationValues)
            { writer.Number((byte)binding.Field); Value(binding.Value); }
        }
        writer.Integer(region.Calls.Length);
        foreach (ServiceCallSite call in region.Calls)
        {
            writer.Integer(call.Service); writer.Integer(call.FaultExitMap); writer.Integer(call.SuccessExitMap);
            writer.Integer(call.Arguments.Length);
            foreach (Value argument in call.Arguments) Value(argument);
        }
        writer.Integer(services.Count);
        for (int i = 0; i < services.Count; i++)
        {
            ServiceDefinition service = services.Get(i);
            writer.Integer(service.Id); writer.Number(unchecked((ulong)(nuint)service.Address));
            writer.Flag(service.Result.HasValue);
            if (service.Result is { } result) writer.Number((byte)result);
            writer.Flag(service.WithContext); writer.Integer(service.Parameters.Length);
            foreach (DataType parameter in service.Parameters) writer.Number((byte)parameter);
            Fields(service.Effects.Reads); Fields(service.Effects.Writes);
            writer.Number((byte)service.Effects.Memory); writer.Number((byte)service.Effects.Timing);
            writer.Flag(service.Effects.MayExit); writer.Flag(service.Effects.ChangesFloatingEnvironment);
        }
        writer.Integer(region.Blocks.Length);
        foreach (IrBlock block in region.Blocks)
        {
            writer.Integer(block.Id); writer.Integer(block.Phis.Length);
            foreach (Phi phi in block.Phis)
            {
                Value(phi.Result); writer.Integer(phi.Inputs.Length);
                foreach (PhiInput input in phi.Inputs) { writer.Integer(input.Predecessor); Value(input.Value); }
            }
            writer.Integer(block.Instructions.Length);
            foreach (IrInstruction instruction in block.Instructions)
            {
                writer.Number((byte)instruction.Op); Value(instruction.Result);
                Value(instruction.A); Value(instruction.B); Value(instruction.C);
                writer.Number(instruction.Immediate); writer.Number(instruction.High); writer.Integer(instruction.Auxiliary);
            }
            Terminal end = block.Terminal;
            writer.Number((byte)end.Kind); writer.Integer(end.Taken); writer.Integer(end.NotTaken);
            Value(end.Condition); writer.Number((uint)end.Reason); writer.Integer(end.ExitMap);
        }
        return writer.Finish();

        void Value(Value value) { writer.Integer(value.Id); writer.Number((byte)value.Type); }
        void Location(TranslationLocation location)
        {
            writer.Number(location.Pc); writer.Number(location.Mode); writer.Number(location.Variant);
            writer.Number(location.MemoryView); writer.Number(location.Continuation);
        }
        void Fields(FieldSet fields)
        {
            writer.Flag(fields.All); writer.Integer(fields.Fields.Length);
            foreach (int field in fields.Fields) writer.Integer(field);
        }
    }
}
