using RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Contracts;
using TubeConstants = RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants.TubeConstants;

namespace RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Services;

public sealed partial class TubeUla
{
    public TubeUlaState CaptureState() => new()
    {
        Version = TubeConstants.StateVersion,
        ToHost = _toHost.Select(queue => queue.ToArray()).ToArray(),
        ToParasite = _toParasite.Select(queue => queue.ToArray()).ToArray(),
        LastHost = (byte[])_lastHost.Clone(),
        LastParasite = (byte[])_lastParasite.Clone(),
        Control = _control,
        HostReset = _hostReset,
        ResetHeld = _resetHeld,
        HostIrq = _hostIrq,
        ParasiteIrq = _parasiteIrq,
        ParasiteNmi = _parasiteNmi,
        HostThreeAvailable = _hostThreeAvailable,
        ParasiteThreeAvailable = _parasiteThreeAvailable,
        HostThreeSpace = _hostThreeSpace,
        ParasiteThreeSpace = _parasiteThreeSpace,
        HostPhase2High = _hostPhase2High,
        HostTransferActive = _hostTransferActive,
        HostReading = _hostReading,
        HostRegister = _hostRegister,
        HostWriteData = _hostWriteData,
        HostData = _hostData,
        ParasiteReadStrobeHigh = _parasiteReadStrobeHigh,
        ParasiteWriteStrobeHigh = _parasiteWriteStrobeHigh,
        ParasiteSelected = _parasiteSelected,
        ParasiteDmaAcknowledged = _parasiteDmaAcknowledged,
        ParasiteReading = _parasiteReading,
        ParasiteWriting = _parasiteWriting,
        ParasiteReadDma = _parasiteReadDma,
        ParasiteWriteDma = _parasiteWriteDma,
        ParasiteReadRegister = _parasiteReadRegister,
        ParasiteWriteRegister = _parasiteWriteRegister,
        ParasiteWriteData = _parasiteWriteData,
        ParasiteData = _parasiteData,
    };

    /// <summary>Restaure sans transaction ni notification ; le propriétaire restaure les CPU au même instant.</summary>
    public void RestoreState(TubeUlaState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != TubeConstants.StateVersion || state.ToHost?.Length != TubeConstants.Channels
            || state.ToParasite?.Length != TubeConstants.Channels || state.LastHost?.Length != TubeConstants.Channels
            || state.LastParasite?.Length != TubeConstants.Channels
            || (uint)state.HostRegister > TubeConstants.RegisterMask
            || (uint)state.ParasiteReadRegister > TubeConstants.RegisterMask
            || (uint)state.ParasiteWriteRegister > TubeConstants.RegisterMask)
            throw new ArgumentException(nameof(state));
        for (int channel = 0; channel < TubeConstants.Channels; channel++)
        {
            if (state.ToHost[channel] is not { } host || host.Length > Capacity(false, channel)
                || state.ToParasite[channel] is not { } parasite || parasite.Length > Capacity(true, channel))
                throw new ArgumentException(nameof(state));
        }
        for (int channel = 0; channel < TubeConstants.Channels; channel++)
        {
            _toHost[channel].Clear();
            foreach (byte value in state.ToHost[channel]) _toHost[channel].Enqueue(value);
            _toParasite[channel].Clear();
            foreach (byte value in state.ToParasite[channel]) _toParasite[channel].Enqueue(value);
        }
        state.LastHost.CopyTo(_lastHost, 0);
        state.LastParasite.CopyTo(_lastParasite, 0);
        _control = state.Control;
        _hostReset = state.HostReset;
        _resetHeld = state.ResetHeld;
        _hostIrq = state.HostIrq;
        _parasiteIrq = state.ParasiteIrq;
        _parasiteNmi = state.ParasiteNmi;
        _hostThreeAvailable = state.HostThreeAvailable;
        _parasiteThreeAvailable = state.ParasiteThreeAvailable;
        _hostThreeSpace = state.HostThreeSpace;
        _parasiteThreeSpace = state.ParasiteThreeSpace;
        _hostPhase2High = state.HostPhase2High;
        _hostTransferActive = state.HostTransferActive;
        _hostReading = state.HostReading;
        _hostRegister = state.HostRegister;
        _hostWriteData = state.HostWriteData;
        _hostData = state.HostData;
        _parasiteReadStrobeHigh = state.ParasiteReadStrobeHigh;
        _parasiteWriteStrobeHigh = state.ParasiteWriteStrobeHigh;
        _parasiteSelected = state.ParasiteSelected;
        _parasiteDmaAcknowledged = state.ParasiteDmaAcknowledged;
        _parasiteReading = state.ParasiteReading;
        _parasiteWriting = state.ParasiteWriting;
        _parasiteReadDma = state.ParasiteReadDma;
        _parasiteWriteDma = state.ParasiteWriteDma;
        _parasiteReadRegister = state.ParasiteReadRegister;
        _parasiteWriteRegister = state.ParasiteWriteRegister;
        _parasiteWriteData = state.ParasiteWriteData;
        _parasiteData = state.ParasiteData;
    }
}
