namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitTerminal()
        {
            Location[] values = _plan.TerminalInputs;
            if (_block.Terminal.Condition.IsNone)
            {
                EmitTerminalPath(values.AsSpan(0, 3), LinkConstants.Taken);
                return;
            }
            Arm64.Register condition = ReadGeneral(values[0], Arm64.Register.X0);
            _emitter.Compare(condition, Arm64.Register.Zero, wide: false);
            var notTaken = _emitter.CreateLabel();
            _emitter.Jump(notTaken, Arm64.Condition.Equal);
            EmitTerminalPath(values.AsSpan(1, 3), LinkConstants.Taken);
            _emitter.Mark(notTaken);
            EmitTerminalPath(values.AsSpan(4, 3), LinkConstants.NotTaken);
        }
        private void EmitTerminalPath(ReadOnlySpan<Location> key, int slot)
        {
            StoreKeyValue(FrameOffsets.Pc, key[0]);
            StoreKeyValue(FrameOffsets.Mode, key[1]);
            StoreKeyValue(FrameOffsets.Variant, key[2]);
            EmitCharge(_block.Terminal.Cycles);
            EmitPendingAfterTerminal();
            if (_block.Terminal.Reason != Exit.Dispatch)
            {
                StoreReason(_block.Terminal.Reason);
                EmitReturn();
                return;
            }
            bool variable = key[0].Kind != LocationKind.Constant ||
                key[1].Kind != LocationKind.Constant ||
                key[2].Kind != LocationKind.Constant;
            EmitTailLink(slot, variable ? LinkConstants.Ways : 1);
        }
        private void StoreKeyValue(int frameOffset, Location value)
        {
            Arm64.Register source = ReadGeneral(value, Arm64.Register.X0);
            StoreGeneral(source, Context, frameOffset, sizeof(ulong));
        }
        private void EmitTailLink(int slot, int ways)
        {
            if (!_identity.Options.DirectLinking)
            {
                StoreReason(Exit.Dispatch);
                EmitReturn();
                return;
            }
            LoadGeneral(Context, FrameOffsets.CurrentLinks, Arm64.Register.X3, IntPtr.Size);
            for (int way = 0; way < ways; way++)
            {
                int offset = checked((slot + way * LinkConstants.Count) * LinkOffsets.Stride);
                var missing = _emitter.CreateLabel();
                LoadGeneral(Arm64.Register.X3, checked(offset + LinkOffsets.Entry),
                    Arm64.Register.X4, IntPtr.Size);
                _emitter.Compare(Arm64.Register.X4, Arm64.Register.Zero);
                _emitter.Jump(missing, Arm64.Condition.Equal);
                CompareLinkField(offset + LinkOffsets.Pc, FrameOffsets.Pc, missing);
                CompareLinkField(offset + LinkOffsets.Mode, FrameOffsets.Mode, missing);
                CompareLinkField(offset + LinkOffsets.Variant, FrameOffsets.Variant, missing);
                LoadGeneral(Arm64.Register.X3, offset + LinkOffsets.Links,
                    Arm64.Register.X0, IntPtr.Size);
                StoreGeneral(Arm64.Register.X0, Context, FrameOffsets.CurrentLinks, IntPtr.Size);
                _emitter.JumpRegister(Arm64.Register.X4);
                _emitter.Mark(missing);
            }
            StoreGeneral(Arm64.Register.X3, Context, FrameOffsets.MissLinks, IntPtr.Size);
            StoreFrame32(FrameOffsets.MissSlot, checked((uint)slot));
            StoreReason(Exit.Dispatch);
            EmitReturn();
        }

        private void CompareLinkField(int linkOffset, int frameOffset, Arm64.Emitter.Label missing)
        {
            LoadGeneral(Arm64.Register.X3, linkOffset, Arm64.Register.X0, sizeof(ulong));
            LoadGeneral(Context, frameOffset, Arm64.Register.X1, sizeof(ulong));
            _emitter.Compare(Arm64.Register.X0, Arm64.Register.X1);
            _emitter.Jump(missing, Arm64.Condition.NotEqual);
        }
    }
}
