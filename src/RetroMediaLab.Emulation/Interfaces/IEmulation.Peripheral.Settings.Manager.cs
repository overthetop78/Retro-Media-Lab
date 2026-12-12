using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.Emulation.Interfaces;

public interface IEmulationPeripheralSettingsManager
{
    EmulationPeripheralSettings DescribePeripheralSettings(
        IEmulationConfiguration configuration);

    IEmulationConfiguration ApplyPeripheralSettings(
        IEmulationConfiguration configuration,
        EmulationPeripheralConfiguration peripherals);

    ValueTask SavePeripheralSettingsAsync(
        IEmulationConfiguration configuration,
        CancellationToken cancellationToken = default);
}

