using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options;

public sealed partial class ControllerVisualizer
{
    private bool IsBitmapAnalogTrigger(
        string controlId)
    {
        if (_peripheralDefinition is null)
            return false;

        var controls =
            _peripheralDefinition.Controls;

        for (int index = 0;
             index < controls.Count;
             index++)
        {
            var control = controls[index];

            if (control.Id != controlId)
                continue;

            return control.Kind ==
                    PeripheralControlKind.Axis

                && control.AxisRange ==
                    PeripheralAxisRange.Unipolar;
        }

        return false;
    }
}
