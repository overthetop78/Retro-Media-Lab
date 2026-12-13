using RetroMediaLab.Infrastructure.Hardware.Input.Calibration;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;

namespace RetroMediaLab.App.Interfaces.Input.Controllers;

internal interface IControllerProfileStore
{
    IReadOnlyDictionary<string, ControllerVisualModel> GetModels();
    ControllerVisualProfile? GetVisual(string deviceId);
    void SetVisual(string deviceId, ControllerVisualModel model, string displayName);
    void RemoveVisual(string deviceId);
    ControllerAnalogDeadZoneProfile GetAnalog(string deviceId);
    void PreviewAnalog(string deviceId, ControllerAnalogDeadZoneProfile profile);
    void SaveAnalog(string deviceId, ControllerAnalogDeadZoneProfile profile);
}

