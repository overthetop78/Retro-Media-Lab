namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleNetworkOutput
{
    internal Action<string, int>? Publish { get; set; }


    internal void Output(string name, int value) => Publish?.Invoke(name, value);

}
