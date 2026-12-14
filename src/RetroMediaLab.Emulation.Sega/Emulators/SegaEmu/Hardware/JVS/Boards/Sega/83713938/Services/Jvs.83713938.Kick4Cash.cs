using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;

internal sealed class Jvs83713938Kick4Cash(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713938(nodeId, parent, firstPlayer)
{
    private short _prevRelX;
    private short _prevRelY;
    private float _rotX;
    private float _rotY;

    protected override short ReadRotaryEncoders(int channel, short relX, short relY)
    {
        short deltaX = (short)((relX - _prevRelX) / 2);
        short deltaY = (short)((relY - _prevRelY) / 2);
        short result;
        switch (channel)
        {
            case 0:
                _rotX += (deltaX - deltaY) * 0.7071f;
                result = (short)(int)MathF.Round(_rotX, MidpointRounding.AwayFromZero);
                break;
            case 1:
                _rotY += (deltaX + deltaY) * 0.7071f;
                result = (short)(int)MathF.Round(_rotY, MidpointRounding.AwayFromZero);
                break;
            default:
                result = 0;
                break;
        }
        if (channel == 1)
        {
            _prevRelX += deltaX;
            _prevRelY += deltaY;
        }
        return result;
    }
}
