namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

/// <summary>Owner-local accounting of the machine's requested and completed CPU clocks.</summary>
internal struct SaturnCpuExecutionBudget
{
    private ulong _requested;
    private ulong _consumed;

    internal void Request(uint clocks)
        => _requested = checked(_requested + clocks);

    /// <summary>A bounded call size for Sh7095.Execute; an earlier overshoot is retained as credit.</summary>
    internal readonly int PendingClocks
        => _consumed >= _requested ? 0 : (int)Math.Min((ulong)int.MaxValue, _requested - _consumed);

    internal readonly ulong RemainingClocks
        => _consumed >= _requested ? 0 : _requested - _consumed;

    internal void Account(int consumedClocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(consumedClocks);
        _consumed = checked(_consumed + (uint)consumedClocks);
    }

    internal void Reset()
    {
        _requested = 0;
        _consumed = 0;
    }
}
