using RetroMediaLab.Infrastructure.Hardware.Input.Calibration;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.App.Interfaces.Input.Controllers;
namespace RetroMediaLab.App.Services.Input.Controllers;

internal sealed class ControllerProfileStore : IControllerProfileStore
{
    public IReadOnlyDictionary<string, ControllerVisualModel> GetModels() => ControllerVisualProfileStore.GetModels();
    public ControllerVisualProfile? GetVisual(string deviceId) => ControllerVisualProfileStore.TryGet(deviceId, out var profile) ? profile : null;
    public void SetVisual(string deviceId, ControllerVisualModel model, string displayName) => ControllerVisualProfileStore.Set(deviceId, model, displayName);
    public void RemoveVisual(string deviceId) => ControllerVisualProfileStore.Remove(deviceId);
    public ControllerAnalogDeadZoneProfile GetAnalog(string deviceId) => ControllerAnalogDeadZoneProfileStore.Get(deviceId);
    public void PreviewAnalog(string deviceId, ControllerAnalogDeadZoneProfile profile) => ControllerAnalogDeadZoneProfileStore.Preview(deviceId, profile);
    public void SaveAnalog(string deviceId, ControllerAnalogDeadZoneProfile profile) => ControllerAnalogDeadZoneProfileStore.Save(deviceId, profile);
}
