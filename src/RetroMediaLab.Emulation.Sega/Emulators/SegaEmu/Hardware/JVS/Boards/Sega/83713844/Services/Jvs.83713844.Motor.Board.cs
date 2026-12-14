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

internal abstract class Jvs83713844MotorBoard(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713844(nodeId, parent, firstPlayer)
{
    protected byte Output;

    public override void Serialize(BinaryWriter writer)
    {
        writer.Write(Output);
        base.Serialize(writer);
    }

    public override void Deserialize(BinaryReader reader, int version)
    {
        Output = version >= 826 ? reader.ReadByte() : (byte)0xff;
        base.Deserialize(reader, version);
    }

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        values[0] |= NAOMI_BTN2_KEY | NAOMI_BTN3_KEY | NAOMI_BTN4_KEY | NAOMI_BTN5_KEY;
        if ((Output & 16) != 0) values[0] &= ~NAOMI_BTN5_KEY;
        if ((Output & 32) != 0) values[0] &= ~NAOMI_BTN4_KEY;
        if ((Output & 64) != 0) values[0] &= ~NAOMI_BTN3_KEY;
        if ((Output & 128) != 0) values[0] &= ~NAOMI_BTN2_KEY;
        values[1] |= NAOMI_BTN2_KEY | NAOMI_BTN3_KEY | NAOMI_BTN4_KEY | NAOMI_BTN5_KEY;
        if ((Output & 1) != 0) values[1] &= ~NAOMI_BTN5_KEY;
        if ((Output & 2) != 0) values[1] &= ~NAOMI_BTN4_KEY;
        if ((Output & 4) != 0) values[1] &= ~NAOMI_BTN3_KEY;
        if ((Output & 8) != 0) values[1] &= ~NAOMI_BTN2_KEY;
    }

    protected override void WriteDigitalOut(int count, ReadOnlySpan<byte> data)
    {
        if (count != 3)
            return;
        int input = (data[1] << 6) | (data[2] >> 2);
        input = (input & 0xf0) >> 4 | (input & 0x0f) << 4;
        input = (input & 0xcc) >> 2 | (input & 0x33) << 2;
        input = (input & 0xaa) >> 1 | (input & 0x55) << 1;
        Output = Process((byte)input);
        ReadOnlySpan<byte> lamps = [data[0], (byte)(data[1] & 0xfc)];
        base.WriteDigitalOut(2, lamps);
    }

    protected abstract byte Process(byte input);
}
