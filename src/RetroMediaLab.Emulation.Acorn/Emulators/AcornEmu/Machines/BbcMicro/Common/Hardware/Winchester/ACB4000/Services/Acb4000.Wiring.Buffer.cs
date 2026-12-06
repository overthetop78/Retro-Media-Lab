namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private readonly Aic010 _aic;
    private readonly Aic250 _aic250;
    private readonly Acb4000WriteWiring _writeWiring;
    private readonly Aic300 _sequencerBuffer;
    private Aic010Ecc _eccRegisters => _aic.Ecc;
    internal Aic010 Aic => _aic;
    internal Aic300 BufferController => _sequencerBuffer;

    private bool clockedTransfers;
    private bool peripheralAddressSampled;
    private bool hostAddressSampled;
    private uint peripheralAddressEpoch;
    private uint hostAddressEpoch;
    private bool peripheralCyclePending;
    private bool hostCyclePending;

    private void ConnectBufferClockInputs()
    {
        _sequencerBuffer.PeripheralCycleChanged += ReceivePeripheralCycle;
        _sequencerBuffer.HostCycleChanged += ReceiveHostCycle;
        ReceivePeripheralCycle(_sequencerBuffer.PeripheralCyclePending, _sequencerBuffer.PeripheralCycleEpoch);
        ReceiveHostCycle(_sequencerBuffer.HostCyclePending, _sequencerBuffer.HostCycleEpoch);
        _aic.Clocks.BufferClockFell += BufferClockFell;
    }

    private void ReceivePeripheralCycle(bool pending, uint epoch)
    {
        if (!pending || peripheralAddressEpoch != epoch) peripheralAddressSampled = false;
        peripheralAddressEpoch = epoch;
        peripheralCyclePending = pending;
        UpdateBufferClockRequest();
    }

    private void ReceiveHostCycle(bool pending, uint epoch)
    {
        if (!pending || hostAddressEpoch != epoch) hostAddressSampled = false;
        hostAddressEpoch = epoch;
        hostCyclePending = pending;
        UpdateBufferClockRequest();
    }

    private void UpdateBufferClockRequest() => _aic.Clocks.SetBufferClockRequired(
        clockedTransfers && (peripheralAddressSampled || hostAddressSampled || peripheralCyclePending || hostCyclePending),
        clockedTransfers && peripheralCyclePending && !peripheralAddressSampled);

    /// <summary>Active le câblage CLKA/CLKB du tampon emprunté, sans créer une autre RAM.</summary>
    private void ConfigureClockedBufferTransfers(bool enabled)
    {
        _aic.ConfigureClockedBufferTransfers(enabled);
        clockedTransfers = enabled;
        peripheralAddressSampled = false;
        hostAddressSampled = false;
        UpdateBufferClockRequest();
    }

    private void BufferClockFell()
    {
        // The generator calls only at an actual selected, driven CLKA falling edge.
        if (peripheralAddressSampled)
        {
            _sequencerBuffer.CompletePeripheralCycle();
            _aic.Sequencer.PollBufferTransfers();
            peripheralAddressSampled = false;
        }
        else if (hostAddressSampled)
        {
            _sequencerBuffer.CompleteHostCycle();
            hostAddressSampled = false;
        }
        // The first edge samples the address, the next granted edge completes RAM.
        // Synchronous A retains priority over host B at this same edge.
        if (_aic.Clocks.ClockB == false && peripheralCyclePending) peripheralAddressSampled = true;
        else if (hostCyclePending) hostAddressSampled = true;
        UpdateBufferClockRequest();
    }
}
