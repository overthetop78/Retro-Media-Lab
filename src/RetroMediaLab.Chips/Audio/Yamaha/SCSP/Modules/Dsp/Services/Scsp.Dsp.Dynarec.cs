using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        internal bool UseDynarec
        {
            get => _useDynarec;
            set
            {
                EnsureNativeIdle();
                if (value) _ = Dynarec.HostTarget.Current;
                _useDynarec = value;
                if (!value) CloseNative();
            }
        }

        private void EnsureNativeIdle()
        {
            ObjectDisposedException.ThrowIf(_disposeRequested, this);
            if (_executing) throw new InvalidOperationException();
        }
        private void InvalidateNative()
        {
            EnsureNativeIdle();
            _portable?.Invalidate();
        }
        private void CloseNative()
        {
            PortableFrontend? frontend = _portable;
            try { frontend?.Dispose(); }
            finally
            {
                if (frontend is null || frontend.IsDisposed)
                    _portable = null;
            }
        }

        internal void ReleaseExecutionResources()
        {
            EnsureNativeIdle();
            CloseNative();
        }

        internal void Execute()
        {
            ObjectDisposedException.ThrowIf(_disposeRequested, this);
            if (_executing) throw new InvalidOperationException();
            _executionThread = Environment.CurrentManagedThreadId;
            _executing = true;
            Exception? executionError = null;
            try
            {
                ObjectDisposedException.ThrowIf(_disposeRequested, this);
                if (_useDynarec) ExecuteNative();
                else ExecuteInterpreter();
            }
            catch (Exception error)
            {
                executionError = error;
                throw;
            }
            finally
            {
                try
                {
                    if (executionError is not null || _disposeRequested)
                        CloseNative();
                }
                catch (Exception releaseError) when (executionError is not null)
                {
                    throw new AggregateException(executionError, releaseError);
                }
                finally { _executing = false; }
            }
        }

        public void Dispose()
        {
            _disposeRequested = true;
            try { _portable?.RequestStop(); }
            catch (ObjectDisposedException) when (_disposeRequested) { }
            if (_executing)
            {
                if (Environment.CurrentManagedThreadId == _executionThread) return;
                var wait = new SpinWait();
                while (_executing) wait.SpinOnce();
            }
            CloseNative();
        }

        private unsafe void ExecuteNative()
        {
            DspState state = _dsp;
            PortableContext context = new()
            {
                Inputs = state.Inputs,
                Shifted = state.Shifted,
                YReg = state.YReg,
                FrcReg = state.FrcReg,
                AdrsReg = state.AdrsReg,
                MrdValue = state.MrdValue,
                NeedRead = state.NeedRead,
                NeedWrite = state.NeedWrite,
                IoAddr = state.IoAddr,
                WriteData = state.WriteData,
                MdecCt = state.MdecCt,
                Rbl = state.Rbl,
                Rbp = state.Rbp,
                RingMask = unchecked((0x2000u << state.Rbl) - 1),
                RingBase = unchecked((uint)state.Rbp << 12),
                RamWords = (uint)(_soundRam.Length / sizeof(ushort))
            };
            _portable ??= new PortableFrontend(this, (nint)(&context));
            _portable.Execute((nint)(&context));
            if (_disposeRequested) return;
            state.Inputs = context.Inputs;
            state.Shifted = context.Shifted;
            state.YReg = context.YReg;
            state.FrcReg = (ushort)context.FrcReg;
            state.AdrsReg = (ushort)context.AdrsReg;
            state.MrdValue = context.MrdValue;
            state.NeedRead = context.NeedRead;
            state.NeedWrite = context.NeedWrite;
            state.IoAddr = context.IoAddr;
            state.WriteData = (ushort)context.WriteData;
            if (state.MdecCt == 0) state.MdecCt = 0x2000u << state.Rbl;
            state.MdecCt--;
            Array.Clear(state.Mixs);
        }
    }
}
