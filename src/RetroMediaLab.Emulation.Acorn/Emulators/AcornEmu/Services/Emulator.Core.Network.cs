using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using NetworkConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.NetworkConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

/// <summary>Possession du transport réseau de la session ; la carte BBC ne conserve que ses callbacks empruntés.</summary>
internal sealed partial class EmulatorCore
{
    private EconetTransport? _network;
    private IEmulationNetworkRegistration? _disconnectedNetwork;
    private void ConfigureNetwork(MachineConfiguration configuration)
    {
        var settings = NetworkFunctions.Read(configuration);
        if (!settings.Enabled || settings.Mode == NetworkConstants.Disconnected)
        {
            if (settings.Enabled) _disconnectedNetwork = EmulationSdk.Networks.Register(NetworkFunctions.Endpoint(configuration, settings),
                peer => NetworkFunctions.CanConnect(settings, peer));
            _machine!.SetNetworkLine(false);
            return;
        }
        _network = new(settings, _machine!, NetworkFunctions.Endpoint(configuration, settings), EmulationSdk.Networks);
        _machine!.NetworkFrameTransmitted = _network.Transmit; _machine.NetworkPoll = _network.Advance; _machine.SetNetworkLine(true);
    }
    private void DisposeNetwork()
    {
        try { if (_machine is not null) { _machine.NetworkPoll = null; _machine.NetworkFrameTransmitted = null; _machine.SetNetworkLine(false); } }
        finally
        {
            try
            {
                var network = _network;
                _network = null;
                network?.Dispose();
            }
            finally
            {
                var disconnected = _disconnectedNetwork;
                _disconnectedNetwork = null;
                disconnected?.Dispose();
            }
        }
    }
}
