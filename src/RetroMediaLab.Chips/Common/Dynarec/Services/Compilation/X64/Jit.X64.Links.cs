namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitTerminal()
        {
            Location[] values = _plan.TerminalInputs;
            if (_block.Terminal.Condition.IsNone)
            {
                EmitTerminalPath(values.AsSpan(0, 3), LinkConstants.Taken);
                return;
            }
            X64.Register condition = ReadGeneral(values[0], X64.Register.Rax);
            _emitter.Test(condition, condition, X64.Width.Dword);
            int notTaken = _emitter.ReserveJump(X64.Condition.Zero);
            EmitTerminalPath(values.AsSpan(1, 3), LinkConstants.Taken);
            _emitter.PatchJump(notTaken, _emitter.Position);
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
            X64.Register source = ReadGeneral(value, X64.Register.Rax);
            _emitter.Store(source, Context, frameOffset, X64.Width.Qword);
        }

        private void EmitTailLink(int slot, int ways)
        {
            if (!_identity.Options.DirectLinking)
            {
                _emitter.StoreImmediate(0, Context, FrameOffsets.MissLinks, X64.Width.Qword);
                StoreReason(Exit.Dispatch);
                EmitReturn();
                return;
            }

            _emitter.Load(Context, FrameOffsets.CurrentLinks, AddressScratch, X64.Width.Qword);
            for (int way = 0; way < ways; way++)
            {
                int offset = checked((slot + way * LinkConstants.Count) * LinkOffsets.Stride);
                var missing = new List<int>();
                _emitter.Load(AddressScratch, checked(offset + LinkOffsets.Entry),
                    X64.Register.Rax, X64.Width.Qword);
                _emitter.Test(X64.Register.Rax, X64.Register.Rax, X64.Width.Qword);
                missing.Add(_emitter.ReserveJump(X64.Condition.Zero));
                CompareLinkField(checked(offset + LinkOffsets.Pc), FrameOffsets.Pc, missing);
                CompareLinkField(checked(offset + LinkOffsets.Mode), FrameOffsets.Mode, missing);
                CompareLinkField(checked(offset + LinkOffsets.Variant), FrameOffsets.Variant, missing);
                _emitter.Load(AddressScratch, checked(offset + LinkOffsets.Links),
                    X64.Register.Rcx, X64.Width.Qword);
                _emitter.Store(X64.Register.Rcx, Context, FrameOffsets.CurrentLinks, X64.Width.Qword);
                _emitter.JumpRegister(X64.Register.Rax);
                foreach (int patch in missing)
                    _emitter.PatchJump(patch, _emitter.Position);
            }
            _emitter.Store(AddressScratch, Context, FrameOffsets.MissLinks, X64.Width.Qword);
            _emitter.StoreImmediate(slot, Context, FrameOffsets.MissSlot, X64.Width.Dword);
            StoreReason(Exit.Dispatch);
            EmitReturn();
        }

        private void CompareLinkField(int slotOffset, int frameOffset, List<int> missing)
        {
            _emitter.Load(Context, frameOffset, X64.Register.Rcx, X64.Width.Qword);
            _emitter.BinaryLoad(X64.Arithmetic.Compare, AddressScratch, slotOffset,
                X64.Register.Rcx, X64.Width.Qword);
            missing.Add(_emitter.ReserveJump(X64.Condition.NotZero));
        }
    }
}
