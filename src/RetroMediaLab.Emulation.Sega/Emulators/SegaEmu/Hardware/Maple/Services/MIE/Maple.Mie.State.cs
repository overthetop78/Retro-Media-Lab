using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{

    public override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        writer.Write(_crazyMode);
        writer.Write(_hotd2p);
        writer.Write(System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref _repeatRequests[0, 0], _repeatRequests.Length));
        foreach (uint length in _receiveLength)
            writer.Write(length);
        writer.Write(System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref _receiveBuffer[0, 0], _receiveBuffer.Length));
        writer.Write(_eeprom);
        writer.Write((uint)IoBoards.Count);
        foreach (JvsIoBoard board in IoBoards)
            board.Serialize(writer);
    }


    public override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        _crazyMode = reader.ReadBoolean();
        _hotd2p = version >= 830 ? reader.ReadBoolean() : MapleSettings.Content.GameId == "hotd2p";
        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _repeatRequests[0, 0], _repeatRequests.Length));
        for (int i = 0; i < _receiveLength.Length; i++)
            _receiveLength[i] = reader.ReadUInt32();
        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _receiveBuffer[0, 0], _receiveBuffer.Length));
        if (version >= 818)
            reader.BaseStream.ReadExactly(_eeprom);
        uint boardCount = reader.ReadUInt32();
        if (version < 818)
        {
            Span<byte> obsolete = stackalloc byte[IntPtr.Size - sizeof(uint)];
            reader.BaseStream.ReadExactly(obsolete);
        }
        for (int i = 0; i < boardCount; i++)
            IoBoards[i].Deserialize(reader, version);
    }

}
