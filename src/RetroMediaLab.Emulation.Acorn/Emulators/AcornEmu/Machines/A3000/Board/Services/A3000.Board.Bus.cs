using A3000BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Constants.A3000BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Services;

internal partial class A3000Board
{
    public bool TryPeekInstruction(uint address, bool userMode, out uint value)
    {
        if (address < A3000BoardConstants.LogicalLimit)
            return _memc.TryPeekLogicalWord(address, userMode, out value);
        value = 0;
        if (userMode && address < A3000BoardConstants.LowRomBase) return false;
        if (address < A3000BoardConstants.PhysicalLimit)
        {
            value = _memc.ReadPhysicalWord(address);
            return true;
        }
        if (address >= A3000BoardConstants.HighRomBase)
        {
            value = _memc.ReadRomWord(address);
            return true;
        }
        // Never speculate on I/O: register reads can acknowledge interrupts.
        return false;
    }

    public bool TryReadWord(uint address, bool sequential, bool userMode, bool instructionFetch, out uint value)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, sequential, instructionFetch);
        if (address < A3000BoardConstants.LogicalLimit) return _memc.TryReadLogicalWord(address, userMode, out value);
        value = A3000BoardConstants.OpenBusWord;
        if (userMode && address < A3000BoardConstants.LowRomBase) return false;
        if (address < A3000BoardConstants.PhysicalLimit) value = _memc.ReadPhysicalWord(address);
        else if (address < A3000BoardConstants.IoLimit) value = ReadIo(address);
        else if (address >= A3000BoardConstants.HighRomBase) value = _memc.ReadRomWord(address);
        return true;
    }

    public bool TryReadByte(uint address, bool userMode, out byte value)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, false);
        if (address < A3000BoardConstants.LogicalLimit) return _memc.TryReadLogicalByte(address, userMode, out value);
        value = A3000BoardConstants.OpenBusByte;
        if (userMode && address < A3000BoardConstants.LowRomBase) return false;
        if (address < A3000BoardConstants.PhysicalLimit) value = _memc.ReadPhysicalByte(address);
        else if (address < A3000BoardConstants.IoLimit) value = (byte)ReadIo(address);
        else if (address >= A3000BoardConstants.HighRomBase) value = _memc.ReadRomByte(address);
        return true;
    }

    public bool TryWriteWord(uint address, uint value, bool sequential, bool userMode)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, sequential);
        if (address < A3000BoardConstants.LogicalLimit) return _memc.TryWriteLogicalWord(address, value, userMode);
        if (userMode) return false;
        if (address < A3000BoardConstants.PhysicalLimit) _memc.WritePhysicalWord(address, value);
        else if (address < A3000BoardConstants.IoLimit) WriteIo(address, value);
        else if (address < A3000BoardConstants.MemcWriteBase) _vidc.Write(value);
        else if (address < A3000BoardConstants.CamWriteBase) _memc.WriteRegister(address);
        else _memc.WriteCam(address);
        return true;
    }

    public bool TryWriteByte(uint address, byte value, bool userMode)
    {
        _memc.ObserveCpuAddress(address);
        if (address >= A3000BoardConstants.PhysicalLimit) return TryWriteWord(address, value * A3000BoardConstants.ByteReplicator, false, userMode);
        AccessCycle(address, false);
        if (address < A3000BoardConstants.LogicalLimit) return _memc.TryWriteLogicalByte(address, value, userMode);
        if (userMode) return false;
        _memc.WritePhysicalByte(address, value);
        return true;
    }

    private uint ReadIo(uint address)
    {
        if ((address & A3000BoardConstants.IocSelect) == 0) return A3000BoardConstants.OpenBusWord;
        switch ((address >> A3000BoardConstants.IoBankShift) & A3000BoardConstants.IoBankMask)
        {
            case A3000BoardConstants.IocBank:
                RefreshControlInputs();
                return _ioc.Read(address);
            case A3000BoardConstants.FloppyBank:
                var value = _floppy.Read((int)(address / A3000BoardConstants.WordBytes) & A3000BoardConstants.FloppyRegisterMask);
                RefreshControlInputs();
                return value;
            case A3000BoardConstants.SerialBank:
                return _serial?.Read((int)(address / A3000BoardConstants.WordBytes) & A3000BoardConstants.SerialRegisterMask) ?? A3000BoardConstants.OpenBusByte;
            case A3000BoardConstants.PeripheralBank:
                return (address & A3000BoardConstants.PeripheralRegisterMask) switch
                {
                    A3000BoardConstants.HardDiskStatusRegister => _hardDisk is { } controller
                        ? (uint)controller.Status << A3000BoardConstants.HardDiskStatusShift : A3000BoardConstants.OpenBusWord,
                    A3000BoardConstants.HardDiskParameterReadRegister => _hardDisk?.ReadParameter() ?? A3000BoardConstants.OpenBusWord,
                    A3000BoardConstants.HardDiskDmaReadRegister or A3000BoardConstants.HardDiskDmaReadMirror => _hardDisk?.ReadDma() ?? A3000BoardConstants.OpenBusWord,
                    A3000BoardConstants.FloppyLatchARegister or A3000BoardConstants.FloppyLatchBRegister or A3000BoardConstants.IoebRegister => 0,
                    A3000BoardConstants.MonitorIdRegister => A3000BoardConstants.AbsentMonitorId,
                    _ => A3000BoardConstants.OpenBusWord
                };
            default: return A3000BoardConstants.OpenBusWord;
        }
    }

    private void WriteIo(uint address, uint value)
    {
        if ((address & A3000BoardConstants.IocSelect) == 0) return;
        switch ((address >> A3000BoardConstants.IoBankShift) & A3000BoardConstants.IoBankMask)
        {
            case A3000BoardConstants.IocBank:
                _ioc.Write(address, (byte)(value >> A3000BoardConstants.PeripheralDataShift));
                break;
            case A3000BoardConstants.FloppyBank:
                var register = (int)(address / A3000BoardConstants.WordBytes) & A3000BoardConstants.FloppyRegisterMask;
                if (register != 0 || (_floppyLatchB & A3000BoardConstants.FloppyReset) != 0) _floppy.Write(register, (byte)value);
                RefreshControlInputs();
                break;
            case A3000BoardConstants.SerialBank:
                _serial?.Write((int)(address / A3000BoardConstants.WordBytes) & A3000BoardConstants.SerialRegisterMask, (byte)value);
                break;
            case A3000BoardConstants.PeripheralBank:
                switch (address & A3000BoardConstants.PeripheralRegisterMask)
                {
                    case A3000BoardConstants.HardDiskCommandRegister: _hardDisk?.WriteCommand((byte)value); break;
                    case A3000BoardConstants.HardDiskParameterWriteRegister: _hardDisk?.WriteParameter((ushort)value); break;
                    case A3000BoardConstants.HardDiskDmaWriteRegister:
                    case A3000BoardConstants.HardDiskDmaWriteMirror: _hardDisk?.WriteDma((ushort)value); break;
                    case A3000BoardConstants.FloppyLatchARegister: WriteFloppyLatchA((byte)value); break;
                    case A3000BoardConstants.FloppyLatchBRegister: WriteFloppyLatchB((byte)value); break;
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
        _cpuPhase += A3000BoardConstants.MasterClockHz;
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
            && (!_stretchInternalCycles || (address & A3000BoardConstants.SequentialBoundaryMask) != A3000BoardConstants.SequentialBoundaryMask);
        if (_mergeInternalCyclePending && instructionFetch) sequential = false;
        _mergeInternalCyclePending = false;
        // MEMC limite les séquences à quatre mots : après A2=A3=1, le cycle suivant
        // est un N-cycle, même si l'ARM garde SEQ haut. Le DMA peut alors prendre le bus.
        sequential &= (address & A3000BoardConstants.SequentialBoundaryMask) != 0;
        var alignment = (int)(_masterTicks % _memoryMasterTicks);
        if (alignment != 0) AdvanceMasterTicks(_memoryMasterTicks - alignment);
        while (_dmaTicks != 0 || !sequential && !_busLocked && StartDma()) AdvanceMasterTicks(_memoryMasterTicks);
        var cycles = address < A3000BoardConstants.PhysicalLimit ? sequential ? A3000BoardConstants.MemorySequentialCycles : A3000BoardConstants.MemoryNonSequentialCycles
            : address >= A3000BoardConstants.HighRomBase || address < A3000BoardConstants.LogicalLimit && _memc.BootRomMapped
                ? _memc.RomCycles(address, sequential) : A3000BoardConstants.InternalIoCycles;
        if (address < A3000BoardConstants.LogicalLimit && _memc.BootRomMapped) cycles = _memc.RomCycles(address, sequential);
        _lastBusMasterTicks = cycles * _memoryMasterTicks;
        if (merge && _stretchInternalCycles)
        {
            var sequentialCycles = address < A3000BoardConstants.PhysicalLimit ? A3000BoardConstants.MemorySequentialCycles
                : address >= A3000BoardConstants.HighRomBase ? _memc.RomCycles(address, true) : A3000BoardConstants.InternalIoCycles;
            if (address < A3000BoardConstants.LogicalLimit && _memc.BootRomMapped) sequentialCycles = _memc.RomCycles(address, true);
            _lastBusMasterTicks = sequentialCycles * _memoryMasterTicks;
        }
        _cpuBusBusy = true;
        try { AdvanceMasterTicks((merge ? cycles - A3000BoardConstants.MemorySequentialCycles : cycles) * _memoryMasterTicks); }
        finally { _cpuBusBusy = false; }
    }

    private void AdvanceMasterTicks(int ticks)
    {
        while (ticks > 0)
        {
            var iocRemaining =
                A3000BoardConstants.IocMasterTicks -
                (int)(_masterTicks % A3000BoardConstants.IocMasterTicks);

            var elapsed = Math.Min(ticks, iocRemaining);

            if (!_cpuBusBusy && !_busLocked)
            {
                elapsed = Math.Min(
                    elapsed,
                    _memoryMasterTicks -
                    (int)(_masterTicks % _memoryMasterTicks));
            }

            if (_dmaTicks > 0)
                elapsed = Math.Min(elapsed, _dmaTicks);


            var audioRemaining =
                A3000BoardConstants.MasterClockHz - _audioPhase;

            if (elapsed * A3000BoardConstants.AudioSampleRate > audioRemaining)
            {
                elapsed =
                    (audioRemaining + A3000BoardConstants.AudioSampleRate - 1)
                    / A3000BoardConstants.AudioSampleRate;
            }

            var floppyTicks = ((int)(_masterTicks % A3000BoardConstants.FloppyMasterTicks) + elapsed) / A3000BoardConstants.FloppyMasterTicks;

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
        Span<uint> words = stackalloc uint[A3000BoardConstants.DmaBurstWords];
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
            _refreshTicks = A3000BoardConstants.RefreshPeriodMemoryCycles * _memoryMasterTicks;
            var refresh = (_memc.Control >> A3000BoardConstants.RefreshControlShift) & A3000BoardConstants.RefreshControlMask;
            if (refresh != A3000BoardConstants.RefreshAlways && !(refresh == A3000BoardConstants.RefreshFlyback && _vidc.Flyback)) return false;
            _dmaTicks = A3000BoardConstants.RefreshMemoryCycles * _memoryMasterTicks;
            return true;
        }
        _dmaTicks = A3000BoardConstants.DmaBurstMemoryCycles * _memoryMasterTicks;
        return true;
    }
}
