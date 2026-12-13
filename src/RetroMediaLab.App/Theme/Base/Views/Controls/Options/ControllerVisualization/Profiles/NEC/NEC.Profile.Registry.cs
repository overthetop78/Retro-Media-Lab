using RetroMediaLab.Emulation.Constants;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static void AddNECProfiles(Dictionary<string, ProfileDefinition> profiles)
    {
        profiles[PeripheralHardwareIds.NecPcEnginePad] = CreateNecPcEnginePad();
        profiles[PeripheralHardwareIds.NecPcEngineTurboPad] = CreateNecPcEngineTurboPad();
        profiles[PeripheralHardwareIds.NecTurboGrafxTurboPad] = CreateNecTurboGrafxTurboPad();
        profiles[PeripheralHardwareIds.NecCoreGrafxTurboPad] = CreateNecCoreGrafxTurboPad();
        profiles[PeripheralHardwareIds.NecCoreGrafxIiTurboPad] = CreateNecCoreGrafxIiTurboPad();
        profiles[PeripheralHardwareIds.NecDuoRTurboPad] = CreateNecDuoRTurboPad();
        profiles[PeripheralHardwareIds.NecPcEngineTurboPadIi] = CreateNecPcEngineTurboPadIi();
        profiles[PeripheralHardwareIds.NecPcEngineTurboStick] = CreateNecPcEngineTurboStick();
        profiles[PeripheralHardwareIds.NecAvenuePad3] = CreateNecAvenuePad3();
        profiles[PeripheralHardwareIds.NecAvenuePad6] = CreateNecAvenuePad6();
        profiles[PeripheralHardwareIds.NecArcadePad6] = CreateNecArcadePad6();
        profiles[PeripheralHardwareIds.NecTurboGrafxTurboStick] = CreateNecTurboGrafxTurboStick();
        profiles[PeripheralHardwareIds.NecDuoPad] = CreateNecDuoPad();
        profiles[PeripheralHardwareIds.NecCordlessPad] = CreateNecCordlessPad();
        profiles[PeripheralHardwareIds.NecTurboExpressControls] = CreateNecTurboExpressControls();
        profiles[PeripheralHardwareIds.NecPcEngineLtControls] = CreateNecPcEngineLtControls();
        profiles[PeripheralHardwareIds.NecPcFxPad] = CreateNecPcFxPad();
        profiles[PeripheralHardwareIds.NecPcEngineMouse] = CreateNecPcEngineMouse();
        profiles[PeripheralHardwareIds.NecPcFxMouse] = CreateNecPcFxMouse();
    }
}
