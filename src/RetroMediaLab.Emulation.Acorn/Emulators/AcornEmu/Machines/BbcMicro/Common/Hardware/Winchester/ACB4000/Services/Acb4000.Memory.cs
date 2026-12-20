using System.Buffers.Binary;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000MemoryConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000MemoryConstants;
using Acb4000Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private readonly byte[] _ram = new byte[Acb4000MemoryConstants.RamLength];
    // The external LO latch has no reset input; resetting the ASIC disables its drivers instead.
    private byte _hostDataLatch;
    // Deterministic digital convention for undriven diagnostic reads, not a measured 8085 bus voltage.
    // Only driven cycles replace it; an unpopulated address does not become a fictitious register.
    private byte _boardDataBus;
    private bool _hostSignalsPublished;
    private bool _hostInterfaceChanged = true;
    private bool _publishedHostSelect;
    private bool _publishedHostBusy;
    private bool _publishedHostAck;
    private byte _publishedHostOutputs;
    private byte _publishedHostData;
    private bool _publishedHostDmaControl;

    private void SynchronizeHostInterface()
    {
        if (!_hostInterfaceChanged) return;
        _hostInterfaceChanged = false;
        var select = _bus.Select;
        var busy = _bus.Busy;
        if (!_hostSignalsPublished || select != _publishedHostSelect || busy != _publishedHostBusy
            || _hostAckInput != _publishedHostAck) PublishHostInputs(select, busy);
        // ACK must reach the ASIC before BOE is calculated for this same bus transition.
        var outputs = _sequencerBuffer.HostOutputState;
        var dmaControl = _hostBufferDma && _stage == Acb4000Stage.DataIn;
        if (!_hostSignalsPublished || outputs != _publishedHostOutputs || _hostDataLatch != _publishedHostData
            || dmaControl != _publishedHostDmaControl)
        {
            _bus.SetManualOutputs((outputs & (byte)Aic300HostPins.Select) != 0, (outputs & (byte)Aic300HostPins.Busy) != 0,
                (outputs & (byte)Aic300HostPins.OutputEnable) != 0, _hostDataLatch, dmaControl);
            _publishedHostOutputs = outputs;
            _publishedHostData = _hostDataLatch;
            _publishedHostDmaControl = dmaControl;
            select = _bus.Select;
            busy = _bus.Busy;
            if (select != _publishedHostSelect || busy != _publishedHostBusy) PublishHostInputs(select, busy);
        }
        _hostSignalsPublished = true;
    }

    private void PublishHostInputs(bool select, bool busy)
    {
        _sequencerBuffer.SetHostBusInputs(select, busy, _hostAckInput);
        _publishedHostSelect = select;
        _publishedHostBusy = busy;
        _publishedHostAck = _hostAckInput;
    }

    private bool DiagnosticDumpReady
    {
        get => (_ram[Acb4000MemoryConstants.DumpFlagsOffset] & Acb4000MemoryConstants.DumpReadyMask) != 0;
        set => _ram[Acb4000MemoryConstants.DumpFlagsOffset] = (byte)(value
            ? _ram[Acb4000MemoryConstants.DumpFlagsOffset] | Acb4000MemoryConstants.DumpReadyMask
            : _ram[Acb4000MemoryConstants.DumpFlagsOffset] & ~Acb4000MemoryConstants.DumpReadyMask);
    }

    private ushort DiagnosticDumpAddress
    {
        get => BinaryPrimitives.ReadUInt16LittleEndian(_ram.AsSpan(Acb4000MemoryConstants.DumpAddressOffset));
        set => BinaryPrimitives.WriteUInt16LittleEndian(_ram.AsSpan(Acb4000MemoryConstants.DumpAddressOffset), value);
    }

    private ushort DiagnosticBytesRemaining
    {
        get => BinaryPrimitives.ReadUInt16LittleEndian(_ram.AsSpan(Acb4000MemoryConstants.DiagnosticCounterOffset));
        set => BinaryPrimitives.WriteUInt16LittleEndian(_ram.AsSpan(Acb4000MemoryConstants.DiagnosticCounterOffset), value);
    }

    private void StoreCommandMemory()
    {
        _command.AsSpan(0, _commandLength).CopyTo(_ram.AsSpan(Acb4000MemoryConstants.WorkingOffset));
        if (_commandLength == Acb4000Constants.LongCdbLength)
        {
            _ram[Acb4000MemoryConstants.WorkingOffset + Acb4000Constants.UnitOffset] = (byte)(_command[Acb4000Constants.ShortAddressLowOffset] & Acb4000Constants.ShortAddressMask);
            _ram[Acb4000MemoryConstants.WorkingOffset + Acb4000Constants.ShortAddressMiddleOffset] = _command[Acb4000Constants.ShortCountOffset];
            _ram[Acb4000MemoryConstants.WorkingOffset + Acb4000Constants.ShortAddressLowOffset] = _command[Acb4000Constants.ShortCdbLength - 1];
            DiagnosticBytesRemaining = BinaryPrimitives.ReadUInt16BigEndian(_command.AsSpan(Acb4000Constants.LongCountOffset));
        }
        else DiagnosticBytesRemaining = _command[Acb4000Constants.ShortCountOffset] == 0 ? (ushort)Acb4000Constants.MaximumShortBlockCount : _command[Acb4000Constants.ShortCountOffset];
        _ram[Acb4000MemoryConstants.WorkingOffset + Acb4000Constants.UnitOffset] &= Acb4000Constants.ShortAddressMask;
    }

    private void SaveDiagnosticFlags()
    {
        if (Unit < Acb4000Constants.DriveCount)
            _ram[Unit * Acb4000MemoryConstants.UnitContextStride + Acb4000MemoryConstants.SavedDumpFlagsOffset] = _ram[Acb4000MemoryConstants.DumpFlagsOffset];
    }

    private bool CanReadBoardMemory(ushort address, int length)
    {
        if (_registerBus is not null || length == 0) return true;
        var last = (int)address + length - 1;
        if (address >= Acb4000MemoryConstants.RamBase && last < Acb4000MemoryConstants.RamBase + Acb4000MemoryConstants.RamLength) return true;
        return address >= Acb4000MemoryConstants.RegisterPage && last <= Acb4000MemoryConstants.RegisterPage + byte.MaxValue;
    }

    private void InitializeMemory()
    {
        // Cold entry 0055-0075. Bus RESET does not execute this RAM clear.
        _ram[Acb4000MemoryConstants.DriveControlOffset] = Acb4000MemoryConstants.InitialDriveControl;
        _ram[Acb4000MemoryConstants.BlockSizeHighOffset] = Acb4000MemoryConstants.InitialBlockSizeHigh;
        _ram[Acb4000MemoryConstants.HeadCountOffset] = Acb4000MemoryConstants.InitialHeadCount;
        _ram[Acb4000MemoryConstants.ContextPointerHighOffset] = (byte)(Acb4000MemoryConstants.RamBase >> Acb4000Constants.AddressMiddleShift);
    }

    private void SelectMemoryUnit()
    {
        if (Unit >= Acb4000Constants.DriveCount || _ram[Acb4000MemoryConstants.ContextPointerOffset] == Unit * Acb4000MemoryConstants.UnitContextStride) return;
        // Firmware 05FA-0615 exchanges 808F-80AE, not the command bytes 8080-808E.
        var working = _ram.AsSpan(Acb4000MemoryConstants.WorkingOffset + Acb4000MemoryConstants.SwappedContextOffset, Acb4000MemoryConstants.SwappedContextLength);
        working.CopyTo(_ram.AsSpan((Unit ^ Acb4000MemoryConstants.OtherUnitMask) * Acb4000MemoryConstants.UnitContextStride + Acb4000MemoryConstants.SwappedContextOffset));
        _ram.AsSpan(Unit * Acb4000MemoryConstants.UnitContextStride + Acb4000MemoryConstants.SwappedContextOffset, Acb4000MemoryConstants.SwappedContextLength).CopyTo(working);
        _ram[Acb4000MemoryConstants.ContextPointerOffset] = (byte)(Unit * Acb4000MemoryConstants.UnitContextStride);
    }

    private Acb4000ReadErrorMode ReadErrorMode =>
        (Acb4000ReadErrorMode)((_ram[Acb4000MemoryConstants.WorkingOffset + Acb4000MemoryConstants.ReadPolicyOffset]
            & Acb4000MemoryConstants.ReadPolicyMask) >> Acb4000MemoryConstants.ReadPolicyShift);

    private void SetReadErrorMode(Acb4000ReadErrorMode mode)
    {
        ref var flags = ref _ram[Acb4000MemoryConstants.WorkingOffset + Acb4000MemoryConstants.ReadPolicyOffset];
        flags = (byte)((flags & ~Acb4000MemoryConstants.ReadPolicyMask) | ((byte)mode << Acb4000MemoryConstants.ReadPolicyShift));
    }

    private byte ReadBoardMemory(ushort address)
    {
        var offset = address - Acb4000MemoryConstants.RamBase;
        if ((uint)offset < Acb4000MemoryConstants.RamLength) return _boardDataBus = _ram[offset];
        if (_registerBus is null && address == Acb4000MemoryConstants.RegisterPage + (byte)Aic300Register.HostData
            && _sequencerBuffer.HostInputEnabled) return _boardDataBus = _bus.SampleHostData();
        if (_registerBus is not null)
        {
            if (address >= Acb4000MemoryConstants.RegisterPage && address <= Acb4000MemoryConstants.RegisterPage + byte.MaxValue)
                _aic.BeginExternalCycle((byte)(address - Acb4000MemoryConstants.RegisterPage), writing: false);
            try { return _boardDataBus = _registerBus.Read(address); }
            finally { _aic.EndExternalCycle(); }
        }
        if (address >= Acb4000MemoryConstants.RegisterPage && address <= Acb4000MemoryConstants.RegisterPage + byte.MaxValue)
        {
            if (_sequencerBuffer.TryRead((byte)(address - Acb4000MemoryConstants.RegisterPage), out var value)
                || _aic.TryRead((byte)(address - Acb4000MemoryConstants.RegisterPage), out value)) _boardDataBus = value;
            return _boardDataBus;
        }
        throw new InvalidOperationException(); // The diagnostic preflight rejects undecoded addresses.
    }

    private void WriteBoardMemory(ushort address, byte value)
    {
        _boardDataBus = value;
        var offset = address - Acb4000MemoryConstants.RamBase;
        if ((uint)offset < Acb4000MemoryConstants.RamLength) { _ram[offset] = value; return; }
        if (_registerBus is not null)
        {
            if (address >= Acb4000MemoryConstants.RegisterPage && address <= Acb4000MemoryConstants.RegisterPage + byte.MaxValue)
                _aic.BeginExternalCycle((byte)(address - Acb4000MemoryConstants.RegisterPage), writing: true);
            try { _registerBus.Write(address, value); }
            finally { _aic.EndExternalCycle(); }
        }
        if (address >= Acb4000MemoryConstants.RegisterPage && address <= Acb4000MemoryConstants.RegisterPage + byte.MaxValue)
        {
            var register = (byte)(address - Acb4000MemoryConstants.RegisterPage);
            if (register == (byte)Aic300Register.HostData) SetHostDataLatch(value);
            else if (!_sequencerBuffer.TryWrite(register, value)) _aic.TryWrite(register, value);
            SynchronizeHostInterface();
        }
    }

    private void SetHostDataLatch(byte value)
    {
        if (_hostDataLatch == value) return;
        _hostDataLatch = value;
        _hostInterfaceChanged = true;
    }

    private bool CanWriteBoardMemory(ushort address, int length)
    {
        if (_registerBus is not null || length == 0) return true;
        var last = (int)address + length - 1;
        if (address >= Acb4000MemoryConstants.RamBase && last < Acb4000MemoryConstants.RamBase + Acb4000MemoryConstants.RamLength) return true;
        return address >= Acb4000MemoryConstants.RegisterPage && last <= Acb4000MemoryConstants.RegisterPage + byte.MaxValue;
    }
}
