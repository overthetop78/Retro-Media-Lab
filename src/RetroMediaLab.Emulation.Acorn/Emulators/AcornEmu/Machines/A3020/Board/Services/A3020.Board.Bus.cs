using A3020BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Constants.A3020BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Services;

internal partial class A3020Board
{
    public bool TryReadWord(uint address, bool sequential, bool userMode, bool instructionFetch, out uint value)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, sequential, instructionFetch);
        if (address < A3020BoardConstants.LogicalLimit) return _memc.TryReadLogicalWord(address, userMode, out value);
        value = A3020BoardConstants.OpenBusWord;
        if (userMode && address < A3020BoardConstants.LowRomBase) return false;
        if (address < A3020BoardConstants.PhysicalLimit) value = _memc.ReadPhysicalWord(address);
        else if (address < A3020BoardConstants.IoLimit) value = ReadIo(address);
        else if (address >= A3020BoardConstants.HighRomBase) value = _memc.ReadRomWord(address);
        return true;
    }

    public bool TryReadByte(uint address, bool userMode, out byte value)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, false);
        if (address < A3020BoardConstants.LogicalLimit) return _memc.TryReadLogicalByte(address, userMode, out value);
        value = A3020BoardConstants.OpenBusByte;
        if (userMode && address < A3020BoardConstants.LowRomBase) return false;
        if (address < A3020BoardConstants.PhysicalLimit) value = _memc.ReadPhysicalByte(address);
        else if (address < A3020BoardConstants.IoLimit) value = (byte)ReadIo(address);
        else if (address >= A3020BoardConstants.HighRomBase) value = _memc.ReadRomByte(address);
        return true;
    }

    public bool TryWriteWord(uint address, uint value, bool sequential, bool userMode)
    {
        _memc.ObserveCpuAddress(address);
        AccessCycle(address, sequential);
        if (address < A3020BoardConstants.LogicalLimit) return _memc.TryWriteLogicalWord(address, value, userMode);
        if (userMode) return false;
        if (address < A3020BoardConstants.PhysicalLimit) _memc.WritePhysicalWord(address, value);
        else if (address < A3020BoardConstants.IoLimit) WriteIo(address, value);
        else if (address < A3020BoardConstants.MemcWriteBase) _vidc.Write(value);
        else if (address < A3020BoardConstants.CamWriteBase) _memc.WriteRegister(address);
        else _memc.WriteCam(address);
        return true;
    }

    public bool TryWriteByte(uint address, byte value, bool userMode)
    {
        _memc.ObserveCpuAddress(address);
        if (address >= A3020BoardConstants.PhysicalLimit) return TryWriteWord(address, value * A3020BoardConstants.ByteReplicator, false, userMode);
        AccessCycle(address, false);
        if (address < A3020BoardConstants.LogicalLimit) return _memc.TryWriteLogicalByte(address, value, userMode);
        if (userMode) return false;
        _memc.WritePhysicalByte(address, value);
        return true;
    }

    private uint ReadIo(uint address)
    {
        if(_arm250Board is {} modern){RefreshControlInputs();return modern.ReadIo(address);}
        if ((address & A3020BoardConstants.IocSelect) == 0) return A3020BoardConstants.OpenBusWord;
        switch ((address >> A3020BoardConstants.IoBankShift) & A3020BoardConstants.IoBankMask)
        {
            case A3020BoardConstants.IocBank:
                RefreshControlInputs();
                return _ioc.Read(address);
            case A3020BoardConstants.FloppyBank:
                var value = _floppy.Read((int)(address / A3020BoardConstants.WordBytes) & A3020BoardConstants.FloppyRegisterMask);
                RefreshControlInputs();
                return value;
            case A3020BoardConstants.SerialBank:
                return _serial?.Read((int)(address / A3020BoardConstants.WordBytes) & A3020BoardConstants.SerialRegisterMask) ?? A3020BoardConstants.OpenBusByte;
            case A3020BoardConstants.PeripheralBank:
                return (address & A3020BoardConstants.PeripheralRegisterMask) switch
                {
                    A3020BoardConstants.HardDiskStatusRegister => _hardDisk is { } controller
                        ? (uint)controller.Status << A3020BoardConstants.HardDiskStatusShift : A3020BoardConstants.OpenBusWord,
                    A3020BoardConstants.HardDiskParameterReadRegister => _hardDisk?.ReadParameter() ?? A3020BoardConstants.OpenBusWord,
                    A3020BoardConstants.HardDiskDmaReadRegister or A3020BoardConstants.HardDiskDmaReadMirror => _hardDisk?.ReadDma() ?? A3020BoardConstants.OpenBusWord,
                    A3020BoardConstants.FloppyLatchARegister or A3020BoardConstants.FloppyLatchBRegister or A3020BoardConstants.IoebRegister => 0,
                    A3020BoardConstants.MonitorIdRegister => A3020BoardConstants.AbsentMonitorId,
                    _ => A3020BoardConstants.OpenBusWord
                };
            default: return A3020BoardConstants.OpenBusWord;
        }
    }

    private void WriteIo(uint address, uint value)
    {
        if(_arm250Board is {} modern){modern.WriteIo(address,value);RefreshControlInputs();return;}
        if ((address & A3020BoardConstants.IocSelect) == 0) return;
        switch ((address >> A3020BoardConstants.IoBankShift) & A3020BoardConstants.IoBankMask)
        {
            case A3020BoardConstants.IocBank:
                _ioc.Write(address, (byte)(value >> A3020BoardConstants.PeripheralDataShift));
                break;
            case A3020BoardConstants.FloppyBank:
                var register = (int)(address / A3020BoardConstants.WordBytes) & A3020BoardConstants.FloppyRegisterMask;
                if (register != 0 || (_floppyLatchB & A3020BoardConstants.FloppyReset) != 0) _floppy.Write(register, (byte)value);
                RefreshControlInputs();
                break;
            case A3020BoardConstants.SerialBank:
                _serial?.Write((int)(address / A3020BoardConstants.WordBytes) & A3020BoardConstants.SerialRegisterMask, (byte)value);
                break;
            case A3020BoardConstants.PeripheralBank:
                switch (address & A3020BoardConstants.PeripheralRegisterMask)
                {
                    case A3020BoardConstants.HardDiskCommandRegister: _hardDisk?.WriteCommand((byte)value); break;
                    case A3020BoardConstants.HardDiskParameterWriteRegister: _hardDisk?.WriteParameter((ushort)value); break;
                    case A3020BoardConstants.HardDiskDmaWriteRegister:
                    case A3020BoardConstants.HardDiskDmaWriteMirror: _hardDisk?.WriteDma((ushort)value); break;
                    case A3020BoardConstants.FloppyLatchARegister: WriteFloppyLatchA((byte)value); break;
                    case A3020BoardConstants.FloppyLatchBRegister: WriteFloppyLatchB((byte)value); break;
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
        _cpuPhase += A3020BoardConstants.MasterClockHz;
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
            && (!_stretchInternalCycles || (address & A3020BoardConstants.SequentialBoundaryMask) != A3020BoardConstants.SequentialBoundaryMask);
        if (_mergeInternalCyclePending && instructionFetch) sequential = false;
        _mergeInternalCyclePending = false;
        // MEMC limite les séquences à quatre mots : après A2=A3=1, le cycle suivant
        // est un N-cycle, même si l'ARM garde SEQ haut. Le DMA peut alors prendre le bus.
        sequential &= (address & A3020BoardConstants.SequentialBoundaryMask) != 0;
        var alignment = (int)(_masterTicks % _memoryMasterTicks);
        if (alignment != 0) AdvanceMasterTicks(_memoryMasterTicks - alignment);
        while (_dmaTicks != 0 || !sequential && !_busLocked && StartDma()) AdvanceMasterTicks(_memoryMasterTicks);
        var cycles = address < A3020BoardConstants.PhysicalLimit ? sequential ? A3020BoardConstants.MemorySequentialCycles : A3020BoardConstants.MemoryNonSequentialCycles
            : address >= A3020BoardConstants.HighRomBase || address < A3020BoardConstants.LogicalLimit && _memc.BootRomMapped
                ? _memc.RomCycles(address, sequential) : A3020BoardConstants.InternalIoCycles;
        if (address < A3020BoardConstants.LogicalLimit && _memc.BootRomMapped) cycles = _memc.RomCycles(address, sequential);
        if(_arm250Board is not null && RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Hardware.Arm250.Services.Arm250Board.IsSuperIoAccess(address))
            cycles=RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Hardware.Arm250.Constants.Arm250BoardConstants.SuperIoAccessTicks/_memoryMasterTicks;
        _lastBusMasterTicks = cycles * _memoryMasterTicks;
        if (merge && _stretchInternalCycles)
        {
            var sequentialCycles = address < A3020BoardConstants.PhysicalLimit ? A3020BoardConstants.MemorySequentialCycles
                : address >= A3020BoardConstants.HighRomBase ? _memc.RomCycles(address, true) : A3020BoardConstants.InternalIoCycles;
            if (address < A3020BoardConstants.LogicalLimit && _memc.BootRomMapped) sequentialCycles = _memc.RomCycles(address, true);
            _lastBusMasterTicks = sequentialCycles * _memoryMasterTicks;
        }
        _cpuBusBusy = true;
        try { AdvanceMasterTicks((merge ? cycles - A3020BoardConstants.MemorySequentialCycles : cycles) * _memoryMasterTicks); }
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
                (A3020BoardConstants.MasterClockHz - _audioPhase +
                 A3020BoardConstants.AudioSampleRate - 1) / A3020BoardConstants.AudioSampleRate);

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
        Span<uint> words = stackalloc uint[A3020BoardConstants.DmaBurstWords];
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
            _refreshTicks = A3020BoardConstants.RefreshPeriodMemoryCycles * _memoryMasterTicks;
            var refresh = (_memc.Control >> A3020BoardConstants.RefreshControlShift) & A3020BoardConstants.RefreshControlMask;
            if (refresh != A3020BoardConstants.RefreshAlways && !(refresh == A3020BoardConstants.RefreshFlyback && _vidc.Flyback)) return false;
            _dmaTicks = A3020BoardConstants.RefreshMemoryCycles * _memoryMasterTicks;
            return true;
        }
        _dmaTicks = A3020BoardConstants.DmaBurstMemoryCycles * _memoryMasterTicks;
        return true;
    }
}
