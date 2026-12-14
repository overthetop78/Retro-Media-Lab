
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase : MapleDevice
{
    protected byte* DmaBufferOut;

    protected uint* DmaCountOut;

    protected MapleMessage* InMessage;

    protected byte* DmaBufferIn;

    protected uint DmaCountIn;

}
