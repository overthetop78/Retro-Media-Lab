using System.IO;
using System.Text.Json;
using ElectronUlaConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronUlaConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

public sealed partial class ElectronUla
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = ElectronUlaConstants.StateVersion, Component = nameof(ElectronUla),
            Nmi = _nmi,
            RamPriority = _ramPriority,
            CpuSlowAccess = _cpuSlowAccess,
            CpuRamAccess = _cpuRamAccess,
            CpuPhase = _cpuPhase,
            CpuDelay = _cpuDelay,
            CpuFirstPeriod = _cpuFirstPeriod,
            Video = _video.SaveContext(),
            Status = _status,
            Interrupts = _interrupts,
            Comms = _comms,
            CommsCounter = _commsCounter.SaveContext(),
            Received = _received,
            TransmitBits = _transmitBits,
            TransmitSynchronized = _transmitSynchronized,
            TransmitFrame = _transmitFrame,
            OutputLevel = _outputLevel,
            LastInputLevel = _lastInputLevel,
            HaveInputEdge = _haveInputEdge,
            ReceiveStep = _receiveStep,
            ReceivePhase = _receivePhase,
            CarrierPhase = _carrierPhase,
            CarrierBits = _carrierBits,
            CarrierReported = _carrierReported,
            ReceiveMark = _receiveMark,
            RomPage = RomPage,
            Motor = Motor,
            CapsLock = CapsLock,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != ElectronUlaConstants.StateVersion || s.Component != nameof(ElectronUla) ||
            s.Video is null || !_video.CanLoadContext(s.Video) ||
            s.CommsCounter is null || !_commsCounter.CanLoadContext(s.CommsCounter) ||
            s.RomPage < 0 || s.RomPage > 15 ||
            s.ReceiveStep < -1 || s.ReceiveStep > 10 ||
            s.CpuDelay < 0) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _nmi = s.Nmi;
        _ramPriority = s.RamPriority;
        _cpuSlowAccess = s.CpuSlowAccess;
        _cpuRamAccess = s.CpuRamAccess;
        _cpuPhase = s.CpuPhase;
        _cpuDelay = s.CpuDelay;
        _cpuFirstPeriod = s.CpuFirstPeriod;
        _video.LoadContext(s.Video);
        _status = s.Status;
        _interrupts = s.Interrupts;
        _comms = s.Comms;
        _commsCounter.LoadContext(s.CommsCounter);
        _received = s.Received;
        _transmitBits = s.TransmitBits;
        _transmitSynchronized = s.TransmitSynchronized;
        _transmitFrame = s.TransmitFrame;
        _outputLevel = s.OutputLevel;
        _lastInputLevel = s.LastInputLevel;
        _haveInputEdge = s.HaveInputEdge;
        _receiveStep = s.ReceiveStep;
        _receivePhase = s.ReceivePhase;
        _carrierPhase = s.CarrierPhase;
        _carrierBits = s.CarrierBits;
        _carrierReported = s.CarrierReported;
        _receiveMark = s.ReceiveMark;
        RomPage = s.RomPage;
        Motor = s.Motor;
        CapsLock = s.CapsLock;
    }
}
