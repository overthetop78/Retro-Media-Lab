using ArchimedesBoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants.ArchimedesBoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Services;

internal partial class ArchimedesArm3Board
{
    public bool TryReadWord(uint address, bool sequential, bool userMode, bool instructionFetch, out uint value)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, sequential, instructionFetch);
        if (address < ArchimedesBoardConstants.LogicalLimit) return _memc.TryReadLogicalWord(address, userMode, out value);
        value = ArchimedesBoardConstants.OpenBusWord;
        if (userMode && address < ArchimedesBoardConstants.LowRomBase) return false;
        if (address < ArchimedesBoardConstants.PhysicalLimit) value = _memc.ReadPhysicalWord(address);
        else if (address < ArchimedesBoardConstants.IoLimit) value = ReadIo(address);
        else if (address >= ArchimedesBoardConstants.HighRomBase) value = _memc.ReadRomWord(address);
        return true;
    }

    public bool TryReadByte(uint address, bool userMode, out byte value)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, false);
        if (address < ArchimedesBoardConstants.LogicalLimit) return _memc.TryReadLogicalByte(address, userMode, out value);
        value = ArchimedesBoardConstants.OpenBusByte;
        if (userMode && address < ArchimedesBoardConstants.LowRomBase) return false;
        if (address < ArchimedesBoardConstants.PhysicalLimit) value = _memc.ReadPhysicalByte(address);
        else if (address < ArchimedesBoardConstants.IoLimit) value = (byte)ReadIo(address);
        else if (address >= ArchimedesBoardConstants.HighRomBase) value = _memc.ReadRomByte(address);
        return true;
    }

    public bool TryWriteWord(uint address, uint value, bool sequential, bool userMode)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, sequential);
        if (address < ArchimedesBoardConstants.LogicalLimit) return _memc.TryWriteLogicalWord(address, value, userMode);
        if (userMode) return false;
        if (address < ArchimedesBoardConstants.PhysicalLimit) _memc.WritePhysicalWord(address, value);
        else if (address < ArchimedesBoardConstants.IoLimit) WriteIo(address, value);
        else if (address < ArchimedesBoardConstants.MemcWriteBase) _vidc.Write(value);
        else if (address < ArchimedesBoardConstants.CamWriteBase) _memc.WriteRegister(address);
        else _memc.WriteCam(address);
        return true;
    }

    public bool TryWriteByte(uint address, byte value, bool userMode)
    {
        _memc.ObserveCpuAddress(address);
        if (address >= ArchimedesBoardConstants.PhysicalLimit) return TryWriteWord(address, value * ArchimedesBoardConstants.ByteReplicator, false, userMode);
        AccessCycle(address, false);
        if (address < ArchimedesBoardConstants.LogicalLimit) return _memc.TryWriteLogicalByte(address, value, userMode);
        if (userMode) return false;
        _memc.WritePhysicalByte(address, value);
        return true;
    }

    private uint ReadIo(uint address)
    {
        if ((address & ArchimedesBoardConstants.IocSelect) == 0) return ArchimedesBoardConstants.OpenBusWord;
        switch ((address >> ArchimedesBoardConstants.IoBankShift) & ArchimedesBoardConstants.IoBankMask)
        {
            case ArchimedesBoardConstants.IocBank:
                RefreshControlInputs();
                return _ioc.Read(address);
            case ArchimedesBoardConstants.FloppyBank:
                var value = _floppy.Read((int)(address / ArchimedesBoardConstants.WordBytes) & ArchimedesBoardConstants.FloppyRegisterMask);
                RefreshControlInputs();
                return value;
            case ArchimedesBoardConstants.SerialBank:
                return _serial?.Read((int)(address / ArchimedesBoardConstants.WordBytes) & ArchimedesBoardConstants.SerialRegisterMask) ?? ArchimedesBoardConstants.OpenBusByte;
            case ArchimedesBoardConstants.PeripheralBank:
                return (address & ArchimedesBoardConstants.PeripheralRegisterMask) switch
                {
                    ArchimedesBoardConstants.HardDiskStatusRegister => _hardDisk is { } controller
                        ? (uint)controller.Status << ArchimedesBoardConstants.HardDiskStatusShift : ArchimedesBoardConstants.OpenBusWord,
                    ArchimedesBoardConstants.HardDiskParameterReadRegister => _hardDisk?.ReadParameter() ?? ArchimedesBoardConstants.OpenBusWord,
                    ArchimedesBoardConstants.HardDiskDmaReadRegister or ArchimedesBoardConstants.HardDiskDmaReadMirror => _hardDisk?.ReadDma() ?? ArchimedesBoardConstants.OpenBusWord,
                    ArchimedesBoardConstants.FloppyLatchARegister or ArchimedesBoardConstants.FloppyLatchBRegister or ArchimedesBoardConstants.IoebRegister => 0,
                    ArchimedesBoardConstants.MonitorIdRegister => ArchimedesBoardConstants.AbsentMonitorId,
                    _ => ArchimedesBoardConstants.OpenBusWord
                };
            default: return ArchimedesBoardConstants.OpenBusWord;
        }
    }

    private void WriteIo(uint address, uint value)
    {
        if ((address & ArchimedesBoardConstants.IocSelect) == 0) return;
        switch ((address >> ArchimedesBoardConstants.IoBankShift) & ArchimedesBoardConstants.IoBankMask)
        {
            case ArchimedesBoardConstants.IocBank:
                _ioc.Write(address, (byte)(value >> ArchimedesBoardConstants.PeripheralDataShift));
                break;
            case ArchimedesBoardConstants.FloppyBank:
                var register = (int)(address / ArchimedesBoardConstants.WordBytes) & ArchimedesBoardConstants.FloppyRegisterMask;
                if (register != 0 || (_floppyLatchB & ArchimedesBoardConstants.FloppyReset) != 0) _floppy.Write(register, (byte)value);
                RefreshControlInputs();
                break;
            case ArchimedesBoardConstants.SerialBank:
                _serial?.Write((int)(address / ArchimedesBoardConstants.WordBytes) & ArchimedesBoardConstants.SerialRegisterMask, (byte)value);
                break;
            case ArchimedesBoardConstants.PeripheralBank:
                switch (address & ArchimedesBoardConstants.PeripheralRegisterMask)
                {
                    case ArchimedesBoardConstants.HardDiskCommandRegister: _hardDisk?.WriteCommand((byte)value); break;
                    case ArchimedesBoardConstants.HardDiskParameterWriteRegister: _hardDisk?.WriteParameter((ushort)value); break;
                    case ArchimedesBoardConstants.HardDiskDmaWriteRegister:
                    case ArchimedesBoardConstants.HardDiskDmaWriteMirror: _hardDisk?.WriteDma((ushort)value); break;
                    case ArchimedesBoardConstants.FloppyLatchARegister: WriteFloppyLatchA((byte)value); break;
                    case ArchimedesBoardConstants.FloppyLatchBRegister: WriteFloppyLatchB((byte)value); break;
                }
                break;
        }
    }

    public void SetBusLock(bool enabled) => _busLocked = enabled;

    public void InternalCycle()
    {
        _mergeInternalCyclePending = false;
        if (_stretchInternalCycles)
        {
            AdvanceMasterTicks(_lastBusMasterTicks);
            return;
        }
        _cpuPhase += ArchimedesBoardConstants.MasterClockHz;
        var ticks = (int)(_cpuPhase / _cpuClockHz);
        _cpuPhase %= _cpuClockHz;
        AdvanceMasterTicks(ticks);
    }

    public void MergeInternalCycle()
    {
        // Keep the internal interval observable now (interrupts, timers and
        // DMA still advance). The following N-cycle shares its first MCLK.
        InternalCycle();
        _mergeInternalCyclePending = true;
    }

    public void MultiplyCycles(uint nextFetchAddress, int cycles)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cycles);
        if (!_stretchInternalCycles)
        {
            for (var cycle = 1; cycle < cycles; cycle++) InternalCycle();
            MergeInternalCycle();
            return;
        }
        MergeInternalCycle();
        for (var cycle = 1; cycle < cycles; cycle++)
        {
            try { AccessCycle(nextFetchAddress, false); }
            finally { _mergeInternalCyclePending = true; }
        }
    }

    private void AccessCycle(uint address, bool sequential, bool instructionFetch = false)
    {
        var merge = _mergeInternalCyclePending && instructionFetch
            && (!_stretchInternalCycles || (address & ArchimedesBoardConstants.SequentialBoundaryMask) != ArchimedesBoardConstants.SequentialBoundaryMask);
        if (_mergeInternalCyclePending && instructionFetch) sequential = false;
        _mergeInternalCyclePending = false;
        // MEMC limite les séquences à quatre mots : après A2=A3=1, le cycle suivant
        // est un N-cycle, même si l'ARM garde SEQ haut. Le DMA peut alors prendre le bus.
        sequential &= (address & ArchimedesBoardConstants.SequentialBoundaryMask) != 0;
        var alignment = (int)(_masterTicks % _memoryMasterTicks);
        if (alignment != 0) AdvanceMasterTicks(_memoryMasterTicks - alignment);
        while (_dmaTicks != 0 || !sequential && !_busLocked && StartDma()) AdvanceMasterTicks(_memoryMasterTicks);
        var cycles = address < ArchimedesBoardConstants.PhysicalLimit ? sequential ? ArchimedesBoardConstants.MemorySequentialCycles : ArchimedesBoardConstants.MemoryNonSequentialCycles
            : address >= ArchimedesBoardConstants.HighRomBase || address < ArchimedesBoardConstants.LogicalLimit && _memc.BootRomMapped
                ? _memc.RomCycles(address, sequential) : ArchimedesBoardConstants.InternalIoCycles;
        if (address < ArchimedesBoardConstants.LogicalLimit && _memc.BootRomMapped) cycles = _memc.RomCycles(address, sequential);
        _lastBusMasterTicks = cycles * _memoryMasterTicks;
        if (merge && _stretchInternalCycles)
        {
            var sequentialCycles = address < ArchimedesBoardConstants.PhysicalLimit ? ArchimedesBoardConstants.MemorySequentialCycles
                : address >= ArchimedesBoardConstants.HighRomBase ? _memc.RomCycles(address, true) : ArchimedesBoardConstants.InternalIoCycles;
            if (address < ArchimedesBoardConstants.LogicalLimit && _memc.BootRomMapped) sequentialCycles = _memc.RomCycles(address, true);
            _lastBusMasterTicks = sequentialCycles * _memoryMasterTicks;
        }
        _cpuBusBusy = true;
        try { AdvanceMasterTicks((merge ? cycles - ArchimedesBoardConstants.MemorySequentialCycles : cycles) * _memoryMasterTicks); }
        finally { _cpuBusBusy = false; }
    }

    private void AdvanceMasterTicks(int ticks)
    {
        while (ticks > 0)
        {
            var iocRemaining =
                _iocMasterTicks -
                (int)(_masterTicks % _iocMasterTicks);

            var elapsed = Math.Min(ticks, iocRemaining);

            elapsed = Math.Min(
                elapsed,
                (ArchimedesBoardConstants.MasterClockHz - _audioPhase +
                 ArchimedesBoardConstants.AudioSampleRate - 1) / ArchimedesBoardConstants.AudioSampleRate);

            if (!_cpuBusBusy && !_busLocked)
            {
                elapsed = Math.Min(
                    elapsed,
                    _memoryMasterTicks -
                    (int)(_masterTicks % _memoryMasterTicks));
            }

            if (_dmaTicks > 0)
                elapsed = Math.Min(elapsed, _dmaTicks);


            var floppyTicks = ((int)(_masterTicks % _floppyMasterTicks) + elapsed) / _floppyMasterTicks;

            _masterTicks += elapsed;
            ticks -= elapsed;

            _dmaTicks = Math.Max(0, _dmaTicks - elapsed);
            _refreshTicks -= elapsed;

            _vidc.AdvanceMasterClocks(elapsed);

            if (elapsed == iocRemaining)
            {
                _ioc.Advance(1);
                _serial?.Advance(1);
                _hardDisk?.Advance(1);
                _keyboard.Advance(1);
                _cmos.Advance(1);

                if (!_ioc.KeyboardReceiveBusy &&
                    _keyboard.TryTakeTransmit(out var data))
                {
                    _ioc.ReceiveKeyboardByte(data);
                }
            }

            if (floppyTicks != 0)
            {
                _floppy.Advance(floppyTicks);
                RefreshControlInputs();
            }

            AdvanceAudio(elapsed);

            if (!_cpuBusBusy &&
                !_busLocked &&
                _dmaTicks == 0 &&
                _masterTicks % _memoryMasterTicks == 0)
            {
                StartDma();
            }
        }
    }

    private bool StartDma()
    {
        if (_dmaTicks != 0) return true;
        Span<uint> words = stackalloc uint[ArchimedesBoardConstants.DmaBurstWords];
        if (_memc.VideoDmaEnabled && _vidc.CursorDmaRequest && _memc.CursorEnabled)
        {
            _memc.ReadCursorBurst(words);
            _vidc.SupplyCursorBurst(words);
        }
        else if (_memc.VideoDmaEnabled && _vidc.VideoDmaRequest)
        {
            _memc.ReadVideoBurst(words);
            _vidc.SupplyVideoBurst(words);
        }
        else if (_memc.SoundDmaEnabled && _vidc.SoundDmaRequest)
        {
            _memc.ReadSoundBurst(words);
            _vidc.SupplySoundBurst(words);
        }
        else
        {
            if (_refreshTicks > 0) return false;
            _refreshTicks = ArchimedesBoardConstants.RefreshPeriodMemoryCycles * _memoryMasterTicks;
            var refresh = (_memc.Control >> ArchimedesBoardConstants.RefreshControlShift) & ArchimedesBoardConstants.RefreshControlMask;
            if (refresh != ArchimedesBoardConstants.RefreshAlways && !(refresh == ArchimedesBoardConstants.RefreshFlyback && _vidc.Flyback)) return false;
            _dmaTicks = ArchimedesBoardConstants.RefreshMemoryCycles * _memoryMasterTicks;
            return true;
        }
        _dmaTicks = ArchimedesBoardConstants.DmaBurstMemoryCycles * _memoryMasterTicks;
        return true;
    }
}
