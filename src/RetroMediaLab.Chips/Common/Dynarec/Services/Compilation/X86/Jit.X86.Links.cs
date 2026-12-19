namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitTerminal()
        {
            Location[] values = _plan.TerminalInputs;
            if (_block.Terminal.Condition.IsNone)
            {
                EmitTerminalPath(values.AsSpan(0, 3), LinkConstants.Taken);
                return;
            }
            X86.Register test = ReadWord(values[0], high: false, X86.Register.Eax);
            _emitter.Test(test, test);
            var notTaken = _emitter.CreateLabel();
            _emitter.Jump(notTaken, X86.Condition.Zero);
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
            ReadPair(value);
            _emitter.Store(X86.Register.Eax, Context, frameOffset);
            _emitter.Store(X86.Register.Edx, Context, frameOffset + sizeof(uint));
        }
        private void EmitTailLink(int slot, int ways)
        {
            if (!_identity.Options.DirectLinking)
            {
                StoreReason(Exit.Dispatch);
                EmitReturn();
                return;
            }
            _emitter.Load(Context, FrameOffsets.CurrentLinks, X86.Register.Ecx);
            for (int way = 0; way < ways; way++)
            {
                int offset = checked((slot + way * LinkConstants.Count) * LinkOffsets.Stride);
                var missing = _emitter.CreateLabel();
                _emitter.Load(X86.Register.Ecx, offset + LinkOffsets.Entry, X86.Register.Eax);
                _emitter.Test(X86.Register.Eax, X86.Register.Eax);
                _emitter.Jump(missing, X86.Condition.Zero);
                CompareLinkField(offset + LinkOffsets.Pc, FrameOffsets.Pc, missing);
                CompareLinkField(offset + LinkOffsets.Mode, FrameOffsets.Mode, missing);
                CompareLinkField(offset + LinkOffsets.Variant, FrameOffsets.Variant, missing);
                _emitter.Load(X86.Register.Ecx, offset + LinkOffsets.Links, X86.Register.Edx);
                _emitter.Load(X86.Register.Ecx, offset + LinkOffsets.Entry, X86.Register.Eax);
                _emitter.Store(X86.Register.Edx, Context, FrameOffsets.CurrentLinks);
                _emitter.JumpRegister(X86.Register.Eax);
                _emitter.Mark(missing);
            }
            _emitter.Store(X86.Register.Ecx, Context, FrameOffsets.MissLinks);
            StoreConstantWord(Context, FrameOffsets.MissSlot, checked((uint)slot));
            StoreReason(Exit.Dispatch);
            EmitReturn();
        }

        private void CompareLinkField(int linkOffset, int frameOffset, X86.Emitter.Label missing)
        {
            for (int word = 0; word < sizeof(ulong) / sizeof(uint); word++)
            {
                int displacement = word * sizeof(uint);
                _emitter.Load(X86.Register.Ecx, linkOffset + displacement, X86.Register.Eax);
                _emitter.BinaryLoad(X86.Arithmetic.Compare, Context,
                    frameOffset + displacement, X86.Register.Eax);
                _emitter.Jump(missing, X86.Condition.NotZero);
            }
        }
    }
}
