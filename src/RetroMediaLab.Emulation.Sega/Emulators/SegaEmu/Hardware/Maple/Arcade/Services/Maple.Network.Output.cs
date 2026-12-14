namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleNetworkOutput
{
    internal static Action<string, int>? Publish { get; set; }


    internal static void Output(string name, int value) => Publish?.Invoke(name, value);

}
