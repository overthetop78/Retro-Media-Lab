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
        PeripheralCategory.ArcadeStick => [EmulationPeripheralHardwareIds.SonyHoriFightingStickPs, EmulationPeripheralHardwareIds.SonyHoriFightingStick2, EmulationPeripheralHardwareIds.SonyHoriRealArcadePro, EmulationPeripheralHardwareIds.SonyNamcoArcadeStick, EmulationPeripheralHardwareIds.SonyAsciiArcadeStick, EmulationPeripheralHardwareIds.SonyAsciiFighterStickV],
        PeripheralCategory.SerialWheel => [EmulationPeripheralHardwareIds.SonyMadCatzWheel, EmulationPeripheralHardwareIds.SonyInteractV3, EmulationPeripheralHardwareIds.SonyFanatecSpeedster2, EmulationPeripheralHardwareIds.SonyFanatecSpeedster3],
        PeripheralCategory.JogCon => [EmulationPeripheralHardwareIds.SonyJogCon],
        PeripheralCategory.Grip => [EmulationPeripheralHardwareIds.SonyAsciiGrip],
        PeripheralCategory.BiohazardPad => [EmulationPeripheralHardwareIds.SonyBiohazardPad],
        PeripheralCategory.SphereController => [EmulationPeripheralHardwareIds.SonyAsciiSphere360],
        PeripheralCategory.Glove => [EmulationPeripheralHardwareIds.SonyRealityQuestGlove],
        PeripheralCategory.VolumeController => [EmulationPeripheralHardwareIds.SonyVolumeController],
        PeripheralCategory.Guitar => ps2 ? [EmulationPeripheralHardwareIds.SonyGuitarHeroSg, EmulationPeripheralHardwareIds.SonyKramerStriker, EmulationPeripheralHardwareIds.SonyGuitarFreaks] : [EmulationPeripheralHardwareIds.SonyGuitarFreaks],
        PeripheralCategory.Beatmania => [EmulationPeripheralHardwareIds.SonyBeatmania],
        PeripheralCategory.BeatmaniaIidx => [EmulationPeripheralHardwareIds.SonyBeatmaniaIidx, EmulationPeripheralHardwareIds.SonyBeatmaniaIidxArcade],
        PeripheralCategory.PopnMusic => ps2 ? [EmulationPeripheralHardwareIds.SonyPopnMusic, EmulationPeripheralHardwareIds.SonyPopnMusicArcade] : [EmulationPeripheralHardwareIds.SonyPopnMusic],
        PeripheralCategory.TaikoDrum => [EmulationPeripheralHardwareIds.SonyTaikoDrum],
        PeripheralCategory.TrainController => [EmulationPeripheralHardwareIds.SonyDenshaController, EmulationPeripheralHardwareIds.SonyDenshaOneHandle, EmulationPeripheralHardwareIds.SonyDenshaMamecon],
        PeripheralCategory.JetController => [EmulationPeripheralHardwareIds.SonyJetController],
        PeripheralCategory.FishingController => [EmulationPeripheralHardwareIds.SonyFishingController],
        PeripheralCategory.KidsStation => [EmulationPeripheralHardwareIds.SonyKidsStation],
        PeripheralCategory.MaestroBaton => [EmulationPeripheralHardwareIds.SonyMaestroBaton],
        PeripheralCategory.Tambourine => [EmulationPeripheralHardwareIds.SonyTambourine],
        PeripheralCategory.DvdRemote => [EmulationPeripheralHardwareIds.SonyDvdRemote],
        PeripheralCategory.Katana => [EmulationPeripheralHardwareIds.SonyOnimushaKatana],
        PeripheralCategory.Chainsaw => [EmulationPeripheralHardwareIds.SonyRe4Chainsaw],
        PeripheralCategory.SerialMouse => [EmulationPeripheralHardwareIds.SonyPlayStationMouse],
        PeripheralCategory.NetPlayController => [EmulationPeripheralHardwareIds.SonyNetPlay],
        PeripheralCategory.EyeToy => [EmulationPeripheralHardwareIds.SonyEyeToy],
        PeripheralCategory.SingStarMicrophones => [EmulationPeripheralHardwareIds.SonySingStar, EmulationPeripheralHardwareIds.SonySingStarWireless],
        PeripheralCategory.BuzzBuzzers => [EmulationPeripheralHardwareIds.SonyBuzz, EmulationPeripheralHardwareIds.SonyBuzzWireless],
        PeripheralCategory.UsbHeadset => [EmulationPeripheralHardwareIds.SonySocomHeadset],
        PeripheralCategory.UsbMicrophone => [EmulationPeripheralHardwareIds.SonyLogitechVantage, EmulationPeripheralHardwareIds.SonyRockBandMicrophone, EmulationPeripheralHardwareIds.SonyGuitarHeroMicrophone],
        PeripheralCategory.Seamic => [EmulationPeripheralHardwareIds.SonySeamic],
        PeripheralCategory.UsbWheel => [EmulationPeripheralHardwareIds.SonyGtForce, EmulationPeripheralHardwareIds.SonyDrivingForce, EmulationPeripheralHardwareIds.SonyDrivingForcePro, EmulationPeripheralHardwareIds.SonyDrivingForceGt],
        PeripheralCategory.UsbFlightStick => [EmulationPeripheralHardwareIds.SonyHoriFlightStick2],
        PeripheralCategory.UsbTrainController => [EmulationPeripheralHardwareIds.SonyDenshaUsb, EmulationPeripheralHardwareIds.SonyDenshaShinkansen, EmulationPeripheralHardwareIds.SonyDenshaRyojohen, EmulationPeripheralHardwareIds.SonyTrainMascon, EmulationPeripheralHardwareIds.SonyMultiTrain],
        PeripheralCategory.KeyboardMania => [EmulationPeripheralHardwareIds.SonyKeyboardMania],
        PeripheralCategory.DrumMania => [EmulationPeripheralHardwareIds.SonyDrumMania],
        PeripheralCategory.ParaParaController => [EmulationPeripheralHardwareIds.SonyParaPara],
        PeripheralCategory.RockBandGuitar => [EmulationPeripheralHardwareIds.SonyRockBandGuitar],
        PeripheralCategory.RockBandDrums => [EmulationPeripheralHardwareIds.SonyRockBandDrums],
        PeripheralCategory.GuitarHeroDrums => [EmulationPeripheralHardwareIds.SonyGuitarHeroDrums],
        PeripheralCategory.DjHero => [EmulationPeripheralHardwareIds.SonyDjHero],
        PeripheralCategory.GameTrak => [EmulationPeripheralHardwareIds.SonyGameTrak],
        _ => null
    };

    public static IReadOnlyList<PeripheralCategory> Types(MachineConfiguration configuration) => CommonControllerFunctions.Supported(configuration);

    public static PeripheralCategory Default(MachineConfiguration configuration) => Types(configuration).FirstOrDefault(type => type != PeripheralCategory.None, PeripheralCategory.None);

}
