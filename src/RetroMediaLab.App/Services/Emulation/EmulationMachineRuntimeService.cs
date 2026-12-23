using RetroMediaLab.App.Contracts.Emulation.Configurations;
using RetroMediaLab.App.Functions.Emulation.Machine;
using RetroMediaLab.App.Functions.Emulation.Storage;
using RetroMediaLab.AudioPresentation.Backends.WASAPI;
using RetroMediaLab.AudioPresentation;
using RetroMediaLab.Emulation;
using System.IO;
using System.Runtime.ExceptionServices;
using RetroMediaLab.Emulation.Functions;
using RetroMediaLab.App.Services.Storage;

namespace RetroMediaLab.App.Services.Emulation;

internal static class EmulationMachineRuntimeService
{
    internal static async Task StopAllAsync(IEnumerable<Func<Task>> stopMachines)
    {
        ExceptionDispatchInfo? failure = null;
        foreach (var stop in stopMachines)
        {
            try { await stop(); }
            catch (Exception error) { failure ??= ExceptionDispatchInfo.Capture(error); }
        }
        failure?.Throw();
    }

    internal static async ValueTask<EmulationMachineRuntime> CreateAsync(IEmulationModule module, IEmulationConfiguration configuration, CancellationToken cancellationToken = default)
    {
        configuration = EmulationVideoConfigurationFunctions.Apply(module, configuration,
            EmulationVideoPresentationProfiles.Store.Get(module.Id, configuration.Id).Renderer);
        var moduleRoot = EmulationStoragePathFunctions.ModuleDirectory(StoragePaths.DataDirectory, module.Id);
        var runtime = await module.CreateRuntimeAsync(configuration,
            new EmulationRuntimeServices(
                EmulationStoragePathFunctions.SessionsDirectory(moduleRoot, configuration.MachineId, configuration.Id),
                EmulationStoragePathFunctions.ConvertedDirectory(moduleRoot, configuration.MachineId),
                Environment.ProcessPath!, (device, latency) => new PresentedAudioOutput(new WasapiAudioOutput(device, latency), ownsOutput: true, () => EmulationAudioPresentationProfiles.Store.Get(module.Id, configuration.Id).ToSettings())), cancellationToken);
        var devices = (module as IEmulationStorageSettingsManager)?.DescribeStorageSettings(runtime.Configuration).DeviceSettings;
        return runtime with { MediaDevices = runtime.MediaDevices.Select(device => EmulationMediaIconFunctions.WithConfiguredModel(device, devices)).ToArray() };
    }

    internal static async Task PersistMountedMediaAsync(EmulationConfigurationListItem selected, IReadOnlyList<EmulationMedia> media)
    {
        if (selected.Module is not IEmulationStorageSettingsManager storage) return;
        var configuration = (await selected.Module.LoadConfigurationsAsync()).FirstOrDefault(item => item.Id == selected.Configuration.Id) ?? selected.Configuration;
        var settings = storage.DescribeStorageSettings(configuration);
        await selected.Module.SaveConfigurationAsync(storage.ApplyStorageSettings(configuration,
            settings with { MountedMedia = media.Where(item => item.IsInserted).ToArray() }));
    }

    internal static async Task PersistRuntimeOptionsAsync(EmulationConfigurationListItem selected, IReadOnlyDictionary<string, string> values)
    {
        var configuration = (await selected.Module.LoadConfigurationsAsync()).FirstOrDefault(item => item.Id == selected.Configuration.Id) ?? selected.Configuration;
        var nullableValues = values.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal);
        await selected.Module.SaveConfigurationAsync(selected.Module.ApplySettings(configuration, nullableValues));
    }
}
