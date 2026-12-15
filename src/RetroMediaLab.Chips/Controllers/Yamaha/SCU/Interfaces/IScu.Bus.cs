namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public interface IScuBus
{
    byte ReadByte(uint address);
    ushort ReadWord(uint address);
    uint ReadLong(uint address);
    void WriteByte(uint address, byte value);
    void WriteWord(uint address, ushort value);
    void WriteLong(uint address, uint value);
    void NotifyMemoryWrite(uint address, uint length);
    void RaiseInterrupt(int vector, int level);
    bool CheckWait(uint address, int accessSize);
}
