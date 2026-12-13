using RetroMediaLab.Infrastructure.Hardware.Input.Calibration;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Interfaces;

internal interface IPeripheralProfileStore
{
    IReadOnlyDictionary<string, string> GetModels();

    PeripheralPresentationProfile? GetVisual(
        string deviceId);

    void SetVisual(
        string deviceId,
        string peripheralId,
        string displayName);

    void RemoveVisual(string deviceId);

    ControllerAnalogDeadZoneProfile GetAnalog(
        string deviceId);

    void PreviewAnalog(
        string deviceId,
        ControllerAnalogDeadZoneProfile profile);

    void SaveAnalog(
        string deviceId,
        ControllerAnalogDeadZoneProfile profile);
}
