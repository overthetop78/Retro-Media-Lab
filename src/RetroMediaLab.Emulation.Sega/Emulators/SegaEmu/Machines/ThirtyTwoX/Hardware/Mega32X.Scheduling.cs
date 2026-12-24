namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;

internal sealed partial class Mega32X
{
    private ulong _cpuOriginMaster, _targetSh2;
    private ulong PwmDeadlineSh2
    {
        get
        {
            if (!_parallelCpuSlice) return CalculatePwmDeadline();
            lock (_cpuTransactionGate) return CalculatePwmDeadline();
        }
    }

    private ulong CalculatePwmDeadline()
    {
        long edge = MarsInterface.NextEventTime;
        if (edge == long.MaxValue) return ulong.MaxValue;
        long relative = checked((long)_epoch * 3 + edge - (long)_cpuOriginMaster * 3);
        return relative <= 0 ? 0 : (ulong)(relative + 6) / 7;
    }

    public void Synchronize(uint masterTick)
    {
        if (_syncing) return;
        ulong target = _epoch + masterTick; if (target <= _lastMaster) return;
        if (Enabled && Released && _booted) EnsureCpuOwnerWorkers();
        _syncing = true;
        try
        {
            while (_lastMaster < target)
            {
                // Gens T_gens_do_32X_line: p_i = 84 68000 cycles, i.e. 588 master
                // clocks. Stop at video transitions as well as the caller's target.
                ulong lineStart = _lastMaster / 3420 * 3420;
                ulong transition = _lastMaster - lineStart < 2560 ? lineStart + 2560 : lineStart + 3420;
                ulong next = Math.Min(target, Math.Min(_lastMaster + 588, transition));
                long pwmEdge = MarsInterface.NextEventTime;
                if (pwmEdge != long.MaxValue)
                {
                    ulong deadline = _epoch + (ulong)Math.Max(0, (pwmEdge + 2) / 3);
                    if (deadline > _lastMaster) next = Math.Min(next, deadline);
                }
                int lineClocks = (int)(next % 3420), lines = Video.Pal ? 313 : 262;
                int physicalLine = (int)((next / 3420 + (ulong)Video.Height) % (ulong)lines);
                bool blank = physicalLine >= Video.Height;
                ushort oldVideoStatus = Video.ReadRegister(10);
                Video.Advance((int)(next * 3 / 7 - _lastMaster * 3 / 7)); Video.SetBlank(lineClocks >= 2560, blank);
                if (oldVideoStatus != Video.ReadRegister(10)) WakeVideoPolling();
                if (physicalLine != _lastPhysicalLine)
                {
                    if (physicalLine == Video.Height) { _pending[0] |= 8; _pending[1] |= 8; }
                    if (--_hintCounter < 0) { _hintCounter = _hintPeriod; for (int c = 0; c < 2; c++) if (!blank || (_mask[c] & 0x80) != 0) _pending[c] |= 4; }
                    _lastPhysicalLine = physicalLine;
                }
                _lastMaster = next;
                if (Enabled && Released && _booted)
                {
                    _targetSh2 = (next - _cpuOriginMaster) * 3 / 7; UpdateInterrupts();
                    RunCpuOwners(_targetSh2);
                }
                MarsInterface.Update((uint)(next - _epoch));
            }
        }
        finally { _syncing = false; }
    }
    private void RunProcessorCore(int cpu, ulong target, System.Threading.CancellationToken cancellationToken = default)
    {
        if (System.Threading.Volatile.Read(ref _running[cpu])) return;
        System.Threading.Volatile.Write(ref _running[cpu], true);
        try
        {
            System.Threading.Volatile.Write(ref _cpuSignalOwners[cpu], Environment.CurrentManagedThreadId);
            DrainCpuSignals(cpu);
            var core = _cpus[cpu]!;
            while (core.Cycles < target && !cancellationToken.IsCancellationRequested)
            {
                DrainCpuSignals(cpu);
                if (core.InterruptReady) WakePolling(cpu);
                int clocks = (int)Math.Min(252UL, target - core.Cycles);
                if (CpuIsPolling(cpu)) core.Idle(clocks);
                else
                {
                    int consumed = core.Execute(clocks);
                    if (core.ExecutionStopped || consumed == 0) break;
                }
            }
        }
        finally { System.Threading.Volatile.Write(ref _running[cpu], false); }
    }
    private void SynchronizeOther(int cpu)
    {
        if (!_syncing || !_booted) return;
        if (_parallelCpuSlice)
        {
            PublishCpuProgress(cpu);
            DrainCpuSignals(cpu);
            return;
        }
        RunProcessor(1 - cpu, Math.Min(_targetSh2, _cpus[cpu]!.Cycles));
        DrainCpuSignals(cpu);
    }
    public void EndFrame(uint masterClocks)
    {
        Synchronize(masterClocks); MarsInterface.EndFrame(masterClocks); _epoch += masterClocks;
    }
}
