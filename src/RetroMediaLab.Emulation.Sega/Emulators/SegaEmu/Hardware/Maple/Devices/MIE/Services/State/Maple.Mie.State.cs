using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;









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


    public override void Deserialize(BinaryReader reader)
    {
        base.Deserialize(reader);
        _crazyMode = reader.ReadBoolean();
        _hotd2p = reader.ReadBoolean();
        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _repeatRequests[0, 0], _repeatRequests.Length));
        for (int i = 0; i < _receiveLength.Length; i++)
            _receiveLength[i] = reader.ReadUInt32();
        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _receiveBuffer[0, 0], _receiveBuffer.Length));
        reader.BaseStream.ReadExactly(_eeprom);
        uint boardCount = reader.ReadUInt32();
        for (int i = 0; i < boardCount; i++)
            IoBoards[i].Deserialize(reader);
    }

}
