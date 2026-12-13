using RetroMediaLab.Infrastructure.Hardware.Input.Calibration;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Interfaces;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Services;

internal sealed class PeripheralProfileStore
    : IPeripheralProfileStore
{
    public IReadOnlyDictionary<string, string> GetModels()
        => PeripheralPresentationProfileStore.GetModels();

    public PeripheralPresentationProfile? GetVisual(
        string deviceId)
        => PeripheralPresentationProfileStore.TryGet(
            deviceId,
            out var profile)
                ? profile
                : null;

    public void SetVisual(
        string deviceId,
        string peripheralId,
        string displayName)
        => PeripheralPresentationProfileStore.Set(
            deviceId,
            peripheralId,
            displayName);

    public void RemoveVisual(string deviceId)
        => PeripheralPresentationProfileStore.Remove(deviceId);

    public ControllerAnalogDeadZoneProfile GetAnalog(
        string deviceId)
        => ControllerAnalogDeadZoneProfileStore.Get(deviceId);

    public void PreviewAnalog(
        string deviceId,
        ControllerAnalogDeadZoneProfile profile)
        => ControllerAnalogDeadZoneProfileStore.Preview(
            deviceId,
            profile);

    public void SaveAnalog(
        string deviceId,
        ControllerAnalogDeadZoneProfile profile)
        => ControllerAnalogDeadZoneProfileStore.Save(
            deviceId,
            profile);
}
