using RetroMediaLab.Emulation.Constants;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static void AddNECProfiles(Dictionary<string, ProfileDefinition> profiles)
    {
        profiles[EmulationPeripheralHardwareIds.NecPcEnginePad] = CreateNecPcEnginePad();
        profiles[EmulationPeripheralHardwareIds.NecPcEngineTurboPad] = CreateNecPcEngineTurboPad();
        profiles[EmulationPeripheralHardwareIds.NecTurboGrafxTurboPad] = CreateNecTurboGrafxTurboPad();
        profiles[EmulationPeripheralHardwareIds.NecCoreGrafxTurboPad] = CreateNecCoreGrafxTurboPad();
        profiles[EmulationPeripheralHardwareIds.NecCoreGrafxIiTurboPad] = CreateNecCoreGrafxIiTurboPad();
        profiles[EmulationPeripheralHardwareIds.NecDuoRTurboPad] = CreateNecDuoRTurboPad();
        profiles[EmulationPeripheralHardwareIds.NecPcEngineTurboPadIi] = CreateNecPcEngineTurboPadIi();
        profiles[EmulationPeripheralHardwareIds.NecPcEngineTurboStick] = CreateNecPcEngineTurboStick();
        profiles[EmulationPeripheralHardwareIds.NecAvenuePad3] = CreateNecAvenuePad3();
        profiles[EmulationPeripheralHardwareIds.NecAvenuePad6] = CreateNecAvenuePad6();
        profiles[EmulationPeripheralHardwareIds.NecArcadePad6] = CreateNecArcadePad6();
        profiles[EmulationPeripheralHardwareIds.NecTurboGrafxTurboStick] = CreateNecTurboGrafxTurboStick();
        profiles[EmulationPeripheralHardwareIds.NecDuoPad] = CreateNecDuoPad();
        profiles[EmulationPeripheralHardwareIds.NecCordlessPad] = CreateNecCordlessPad();
        profiles[EmulationPeripheralHardwareIds.NecTurboExpressControls] = CreateNecTurboExpressControls();
        profiles[EmulationPeripheralHardwareIds.NecPcEngineLtControls] = CreateNecPcEngineLtControls();
        profiles[EmulationPeripheralHardwareIds.NecPcFxPad] = CreateNecPcFxPad();
        profiles[EmulationPeripheralHardwareIds.NecPcEngineMouse] = CreateNecPcEngineMouse();
        profiles[EmulationPeripheralHardwareIds.NecPcFxMouse] = CreateNecPcFxMouse();
    }
}
