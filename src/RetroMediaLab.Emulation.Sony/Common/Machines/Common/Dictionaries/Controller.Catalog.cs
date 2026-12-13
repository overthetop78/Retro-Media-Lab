using RetroMediaLab.Emulation.Constants;
using CommonControllerFunctions = RetroMediaLab.Emulation.Sony.Common.Functions.ControllerFunctions;
namespace RetroMediaLab.Emulation.Sony.Common.Machines.Common.Dictionaries;

public static class ControllerCatalog
{
    internal static IReadOnlyList<PeripheralCategory> Available(MachineConfiguration configuration, int port, bool usb = false)
    {
        if (configuration.Model is not (ModelConstants.PlayStation or ModelConstants.PlayStation2))
            return CommonControllerFunctions.Supported(configuration, port);
        if (usb) return UsbTypes(configuration, port);
        var native = CommonControllerFunctions.Supported(configuration, port)
            .Where(type => configuration.Model != ModelConstants.PlayStation2
                || type is not (PeripheralCategory.Keyboard or PeripheralCategory.Mouse or PeripheralCategory.KeyboardAndMouse or PeripheralCategory.GunCon2));
        return native.ToArray();
    }

    /// <summary>Consulte la disposition USB annoncée par le contrat de l'adaptateur.</summary>
    internal static IReadOnlyList<int> UsbPorts(MachineConfiguration configuration) => new Engine().SelectedAdapter(configuration)?.GetUsbControllerPorts(configuration) ?? [];

    /// <summary>Résout l'indice relatif au bus ; -1 indique un port extérieur à ce bus.</summary>
    internal static int UsbPortIndex(MachineConfiguration configuration, int port) => UsbPorts(configuration).ToList().IndexOf(port);

    internal static bool IsUsbPort(MachineConfiguration configuration, int port) => UsbPortIndex(configuration, port) >= 0;

    /// <summary>Distingue les ports USB ajoutés après les ports ordinaires de ceux déjà inclus dans leur numérotation.</summary>
    internal static bool IsSyntheticUsbPort(MachineConfiguration configuration, int port) => port >= CommonControllerFunctions.PortCount(configuration) && IsUsbPort(configuration, port);

    internal static bool IsSupported(MachineConfiguration configuration, PeripheralCategory type, int port, bool usb)
    {
        if (!usb) return CommonControllerFunctions.Supported(configuration, port).Contains(type);
        return UsbTypes(configuration, port).Contains(type);
    }

    private static IReadOnlyList<PeripheralCategory> UsbTypes(MachineConfiguration configuration, int port) =>
        (new Engine().Adapter(configuration) as IEmulatorControllerAdapter)?.GetUsbPeripherals(configuration,
            UsbPortIndex(configuration, port) is var index && index >= 0 ? index : port)
            ?? [PeripheralCategory.None];

    internal static IReadOnlyList<string>? Visuals(PeripheralCategory type, bool ps2) => type switch
    {
        PeripheralCategory.ArcadeStick => [PeripheralHardwareIds.SonyHoriFightingStickPs, PeripheralHardwareIds.SonyHoriFightingStick2, PeripheralHardwareIds.SonyHoriRealArcadePro, PeripheralHardwareIds.SonyNamcoArcadeStick, PeripheralHardwareIds.SonyAsciiArcadeStick, PeripheralHardwareIds.SonyAsciiFighterStickV],
        PeripheralCategory.SerialWheel => [PeripheralHardwareIds.SonyMadCatzWheel, PeripheralHardwareIds.SonyInteractV3, PeripheralHardwareIds.SonyFanatecSpeedster2, PeripheralHardwareIds.SonyFanatecSpeedster3],
        PeripheralCategory.JogCon => [PeripheralHardwareIds.SonyJogCon],
        PeripheralCategory.Grip => [PeripheralHardwareIds.SonyAsciiGrip],
        PeripheralCategory.BiohazardPad => [PeripheralHardwareIds.SonyBiohazardPad],
        PeripheralCategory.SphereController => [PeripheralHardwareIds.SonyAsciiSphere360],
        PeripheralCategory.Glove => [PeripheralHardwareIds.SonyRealityQuestGlove],
        PeripheralCategory.VolumeController => [PeripheralHardwareIds.SonyVolumeController],
        PeripheralCategory.Guitar => ps2 ? [PeripheralHardwareIds.SonyGuitarHeroSg, PeripheralHardwareIds.SonyKramerStriker, PeripheralHardwareIds.SonyGuitarFreaks] : [PeripheralHardwareIds.SonyGuitarFreaks],
        PeripheralCategory.Beatmania => [PeripheralHardwareIds.SonyBeatmania],
        PeripheralCategory.BeatmaniaIidx => [PeripheralHardwareIds.SonyBeatmaniaIidx, PeripheralHardwareIds.SonyBeatmaniaIidxArcade],
        PeripheralCategory.PopnMusic => ps2 ? [PeripheralHardwareIds.SonyPopnMusic, PeripheralHardwareIds.SonyPopnMusicArcade] : [PeripheralHardwareIds.SonyPopnMusic],
        PeripheralCategory.TaikoDrum => [PeripheralHardwareIds.SonyTaikoDrum],
        PeripheralCategory.TrainController => [PeripheralHardwareIds.SonyDenshaController, PeripheralHardwareIds.SonyDenshaOneHandle, PeripheralHardwareIds.SonyDenshaMamecon],
        PeripheralCategory.JetController => [PeripheralHardwareIds.SonyJetController],
        PeripheralCategory.FishingController => [PeripheralHardwareIds.SonyFishingController],
        PeripheralCategory.KidsStation => [PeripheralHardwareIds.SonyKidsStation],
        PeripheralCategory.MaestroBaton => [PeripheralHardwareIds.SonyMaestroBaton],
        PeripheralCategory.Tambourine => [PeripheralHardwareIds.SonyTambourine],
        PeripheralCategory.DvdRemote => [PeripheralHardwareIds.SonyDvdRemote],
        PeripheralCategory.Katana => [PeripheralHardwareIds.SonyOnimushaKatana],
        PeripheralCategory.Chainsaw => [PeripheralHardwareIds.SonyRe4Chainsaw],
        PeripheralCategory.SerialMouse => [PeripheralHardwareIds.SonyPlayStationMouse],
        PeripheralCategory.NetPlayController => [PeripheralHardwareIds.SonyNetPlay],
        PeripheralCategory.EyeToy => [PeripheralHardwareIds.SonyEyeToy],
        PeripheralCategory.SingStarMicrophones => [PeripheralHardwareIds.SonySingStar, PeripheralHardwareIds.SonySingStarWireless],
        PeripheralCategory.BuzzBuzzers => [PeripheralHardwareIds.SonyBuzz, PeripheralHardwareIds.SonyBuzzWireless],
        PeripheralCategory.UsbHeadset => [PeripheralHardwareIds.SonySocomHeadset],
        PeripheralCategory.UsbMicrophone => [PeripheralHardwareIds.SonyLogitechVantage, PeripheralHardwareIds.SonyRockBandMicrophone, PeripheralHardwareIds.SonyGuitarHeroMicrophone],
        PeripheralCategory.Seamic => [PeripheralHardwareIds.SonySeamic],
        PeripheralCategory.UsbWheel => [PeripheralHardwareIds.SonyGtForce, PeripheralHardwareIds.SonyDrivingForce, PeripheralHardwareIds.SonyDrivingForcePro, PeripheralHardwareIds.SonyDrivingForceGt],
        PeripheralCategory.UsbFlightStick => [PeripheralHardwareIds.SonyHoriFlightStick2],
        PeripheralCategory.UsbTrainController => [PeripheralHardwareIds.SonyDenshaUsb, PeripheralHardwareIds.SonyDenshaShinkansen, PeripheralHardwareIds.SonyDenshaRyojohen, PeripheralHardwareIds.SonyTrainMascon, PeripheralHardwareIds.SonyMultiTrain],
        PeripheralCategory.KeyboardMania => [PeripheralHardwareIds.SonyKeyboardMania],
        PeripheralCategory.DrumMania => [PeripheralHardwareIds.SonyDrumMania],
        PeripheralCategory.ParaParaController => [PeripheralHardwareIds.SonyParaPara],
        PeripheralCategory.RockBandGuitar => [PeripheralHardwareIds.SonyRockBandGuitar],
        PeripheralCategory.RockBandDrums => [PeripheralHardwareIds.SonyRockBandDrums],
        PeripheralCategory.GuitarHeroDrums => [PeripheralHardwareIds.SonyGuitarHeroDrums],
        PeripheralCategory.DjHero => [PeripheralHardwareIds.SonyDjHero],
        PeripheralCategory.GameTrak => [PeripheralHardwareIds.SonyGameTrak],
        _ => null
    };

    public static IReadOnlyList<PeripheralCategory> Types(MachineConfiguration configuration) => CommonControllerFunctions.Supported(configuration);

    public static PeripheralCategory Default(MachineConfiguration configuration) => Types(configuration).FirstOrDefault(type => type != PeripheralCategory.None, PeripheralCategory.None);

}
