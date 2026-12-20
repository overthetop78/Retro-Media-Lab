using A4000BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Constants.A4000BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Services;

internal partial class A4000Board
{
    public bool TryReadWord(uint address, bool sequential, bool userMode, bool instructionFetch, out uint value)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, sequential, instructionFetch);
        if (address < A4000BoardConstants.LogicalLimit) return _memc.TryReadLogicalWord(address, userMode, out value);
        value = A4000BoardConstants.OpenBusWord;
        if (userMode && address < A4000BoardConstants.LowRomBase) return false;
        if (address < A4000BoardConstants.PhysicalLimit) value = _memc.ReadPhysicalWord(address);
        else if (address < A4000BoardConstants.IoLimit) value = ReadIo(address);
        else if (address >= A4000BoardConstants.HighRomBase) value = _memc.ReadRomWord(address);
        return true;
    }

    public bool TryReadByte(uint address, bool userMode, out byte value)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, false);
        if (address < A4000BoardConstants.LogicalLimit) return _memc.TryReadLogicalByte(address, userMode, out value);
        value = A4000BoardConstants.OpenBusByte;
        if (userMode && address < A4000BoardConstants.LowRomBase) return false;
        if (address < A4000BoardConstants.PhysicalLimit) value = _memc.ReadPhysicalByte(address);
        else if (address < A4000BoardConstants.IoLimit) value = (byte)ReadIo(address);
        else if (address >= A4000BoardConstants.HighRomBase) value = _memc.ReadRomByte(address);
        return true;
    }

    public bool TryWriteWord(uint address, uint value, bool sequential, bool userMode)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, sequential);
        if (address < A4000BoardConstants.LogicalLimit) return _memc.TryWriteLogicalWord(address, value, userMode);
        if (userMode) return false;
        if (address < A4000BoardConstants.PhysicalLimit) _memc.WritePhysicalWord(address, value);
        else if (address < A4000BoardConstants.IoLimit) WriteIo(address, value);
        else if (address < A4000BoardConstants.MemcWriteBase) _vidc.Write(value);
        else if (address < A4000BoardConstants.CamWriteBase) _memc.WriteRegister(address);
        else _memc.WriteCam(address);
        return true;
    }

    public bool TryWriteByte(uint address, byte value, bool userMode)
    {
        _memc.ObserveCpuAddress(address);
        if (address >= A4000BoardConstants.PhysicalLimit) return TryWriteWord(address, value * A4000BoardConstants.ByteReplicator, false, userMode);
        AccessCycle(address, false);
        if (address < A4000BoardConstants.LogicalLimit) return _memc.TryWriteLogicalByte(address, value, userMode);
        if (userMode) return false;
        _memc.WritePhysicalByte(address, value);
        return true;
    }

    private uint ReadIo(uint address)
    {
        if(_arm250Board is {} modern){RefreshControlInputs();return modern.ReadIo(address);}
        if ((address & A4000BoardConstants.IocSelect) == 0) return A4000BoardConstants.OpenBusWord;
        switch ((address >> A4000BoardConstants.IoBankShift) & A4000BoardConstants.IoBankMask)
        {
            case A4000BoardConstants.IocBank:
                RefreshControlInputs();
                return _ioc.Read(address);
            case A4000BoardConstants.FloppyBank:
                var value = _floppy.Read((int)(address / A4000BoardConstants.WordBytes) & A4000BoardConstants.FloppyRegisterMask);
                RefreshControlInputs();
                return value;
            case A4000BoardConstants.SerialBank:
                return _serial?.Read((int)(address / A4000BoardConstants.WordBytes) & A4000BoardConstants.SerialRegisterMask) ?? A4000BoardConstants.OpenBusByte;
            case A4000BoardConstants.PeripheralBank:
                return (address & A4000BoardConstants.PeripheralRegisterMask) switch
                {
                    A4000BoardConstants.HardDiskStatusRegister => _hardDisk is { } controller
                        ? (uint)controller.Status << A4000BoardConstants.HardDiskStatusShift : A4000BoardConstants.OpenBusWord,
                    A4000BoardConstants.HardDiskParameterReadRegister => _hardDisk?.ReadParameter() ?? A4000BoardConstants.OpenBusWord,
                    A4000BoardConstants.HardDiskDmaReadRegister or A4000BoardConstants.HardDiskDmaReadMirror => _hardDisk?.ReadDma() ?? A4000BoardConstants.OpenBusWord,
                    A4000BoardConstants.FloppyLatchARegister or A4000BoardConstants.FloppyLatchBRegister or A4000BoardConstants.IoebRegister => 0,
                    A4000BoardConstants.MonitorIdRegister => A4000BoardConstants.AbsentMonitorId,
                    _ => A4000BoardConstants.OpenBusWord
                };
            default: return A4000BoardConstants.OpenBusWord;
        }
    }

    private void WriteIo(uint address, uint value)
    {
        if(_arm250Board is {} modern){modern.WriteIo(address,value);RefreshControlInputs();return;}
        if ((address & A4000BoardConstants.IocSelect) == 0) return;
        switch ((address >> A4000BoardConstants.IoBankShift) & A4000BoardConstants.IoBankMask)
        {
            case A4000BoardConstants.IocBank:
                _ioc.Write(address, (byte)(value >> A4000BoardConstants.PeripheralDataShift));
                break;
            case A4000BoardConstants.FloppyBank:
                var register = (int)(address / A4000BoardConstants.WordBytes) & A4000BoardConstants.FloppyRegisterMask;
                if (register != 0 || (_floppyLatchB & A4000BoardConstants.FloppyReset) != 0) _floppy.Write(register, (byte)value);
                RefreshControlInputs();
                break;
            case A4000BoardConstants.SerialBank:
                _serial?.Write((int)(address / A4000BoardConstants.WordBytes) & A4000BoardConstants.SerialRegisterMask, (byte)value);
                break;
            case A4000BoardConstants.PeripheralBank:
                switch (address & A4000BoardConstants.PeripheralRegisterMask)
                {
                    case A4000BoardConstants.HardDiskCommandRegister: _hardDisk?.WriteCommand((byte)value); break;
                    case A4000BoardConstants.HardDiskParameterWriteRegister: _hardDisk?.WriteParameter((ushort)value); break;
                    case A4000BoardConstants.HardDiskDmaWriteRegister:
                    case A4000BoardConstants.HardDiskDmaWriteMirror: _hardDisk?.WriteDma((ushort)value); break;
                    case A4000BoardConstants.FloppyLatchARegister: WriteFloppyLatchA((byte)value); break;
                    case A4000BoardConstants.FloppyLatchBRegister: WriteFloppyLatchB((byte)value); break;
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
        _cpuPhase += A4000BoardConstants.MasterClockHz;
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
            && (!_stretchInternalCycles || (address & A4000BoardConstants.SequentialBoundaryMask) != A4000BoardConstants.SequentialBoundaryMask);
        if (_mergeInternalCyclePending && instructionFetch) sequential = false;
        _mergeInternalCyclePending = false;
        // MEMC limite les séquences à quatre mots : après A2=A3=1, le cycle suivant
        // est un N-cycle, même si l'ARM garde SEQ haut. Le DMA peut alors prendre le bus.
        sequential &= (address & A4000BoardConstants.SequentialBoundaryMask) != 0;
        var alignment = (int)(_masterTicks % _memoryMasterTicks);
        if (alignment != 0) AdvanceMasterTicks(_memoryMasterTicks - alignment);
        while (_dmaTicks != 0 || !sequential && !_busLocked && StartDma()) AdvanceMasterTicks(_memoryMasterTicks);
        var cycles = address < A4000BoardConstants.PhysicalLimit ? sequential ? A4000BoardConstants.MemorySequentialCycles : A4000BoardConstants.MemoryNonSequentialCycles
            : address >= A4000BoardConstants.HighRomBase || address < A4000BoardConstants.LogicalLimit && _memc.BootRomMapped
                ? _memc.RomCycles(address, sequential) : A4000BoardConstants.InternalIoCycles;
        if (address < A4000BoardConstants.LogicalLimit && _memc.BootRomMapped) cycles = _memc.RomCycles(address, sequential);
        if(_arm250Board is not null && RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Services.Arm250Board.IsSuperIoAccess(address))
            cycles=RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Constants.Arm250BoardConstants.SuperIoAccessTicks/_memoryMasterTicks;
        _lastBusMasterTicks = cycles * _memoryMasterTicks;
        if (merge && _stretchInternalCycles)
        {
            var sequentialCycles = address < A4000BoardConstants.PhysicalLimit ? A4000BoardConstants.MemorySequentialCycles
                : address >= A4000BoardConstants.HighRomBase ? _memc.RomCycles(address, true) : A4000BoardConstants.InternalIoCycles;
            if (address < A4000BoardConstants.LogicalLimit && _memc.BootRomMapped) sequentialCycles = _memc.RomCycles(address, true);
            _lastBusMasterTicks = sequentialCycles * _memoryMasterTicks;
        }
        _cpuBusBusy = true;
        try { AdvanceMasterTicks((merge ? cycles - A4000BoardConstants.MemorySequentialCycles : cycles) * _memoryMasterTicks); }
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
                (A4000BoardConstants.MasterClockHz - _audioPhase +
                 A4000BoardConstants.AudioSampleRate - 1) / A4000BoardConstants.AudioSampleRate);

            if (!_cpuBusBusy && !_busLocked)
            {
                elapsed = Math.Min(
                    elapsed,
                    _memoryMasterTicks -
                    (int)(_masterTicks % _memoryMasterTicks));
            }

            if (_dmaTicks > 0)
                elapsed = Math.Min(elapsed, _dmaTicks);

            var modern = _arm250Board;

            var floppyTicks = modern is null
                ? ((int)(_masterTicks % _floppyMasterTicks) +
                   elapsed) / _floppyMasterTicks
                : 0;

            _masterTicks += elapsed;
            ticks -= elapsed;

            _dmaTicks = Math.Max(0, _dmaTicks - elapsed);
            _refreshTicks -= elapsed;

            if (_integrated is null)
                _vidc.AdvanceMasterClocks(elapsed);
            else
                _integrated.AdvanceVideo(elapsed);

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

            if (modern is not null)
            {
                modern.Advance(elapsed);
                RefreshControlInputs();
            }
            else if (floppyTicks != 0)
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
        Span<uint> words = stackalloc uint[A4000BoardConstants.DmaBurstWords];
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
            _refreshTicks = A4000BoardConstants.RefreshPeriodMemoryCycles * _memoryMasterTicks;
            var refresh = (_memc.Control >> A4000BoardConstants.RefreshControlShift) & A4000BoardConstants.RefreshControlMask;
            if (refresh != A4000BoardConstants.RefreshAlways && !(refresh == A4000BoardConstants.RefreshFlyback && _vidc.Flyback)) return false;
            _dmaTicks = A4000BoardConstants.RefreshMemoryCycles * _memoryMasterTicks;
            return true;
        }
        _dmaTicks = A4000BoardConstants.DmaBurstMemoryCycles * _memoryMasterTicks;
        return true;
    }
}
