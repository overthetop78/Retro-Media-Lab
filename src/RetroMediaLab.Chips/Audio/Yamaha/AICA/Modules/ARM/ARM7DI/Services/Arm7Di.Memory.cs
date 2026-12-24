namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private uint CPUReadMemoryQuick(uint address) => *(uint*)&_aica.Port.Ram[address & _aica.Port.RamMask];
    private byte CPUReadByte(uint address) => _aica.ArmMemory.ReadMemory<byte>(address);
    private uint CPUReadMemory(uint address) => _aica.ArmMemory.ReadMemory<uint>(address);
    private ushort CPUReadHalfWord(uint address) => _aica.ArmMemory.ReadMemory<ushort>(address);
    private short CPUReadHalfWordSigned(uint address) => unchecked((short)_aica.ArmMemory.ReadMemory<ushort>(address));
    private void CPUWriteMemory(uint address, uint data) => _aica.ArmMemory.WriteMemory(address, data);
    private void CPUWriteHalfWord(uint address, ushort data) => _aica.ArmMemory.WriteMemory(address, data);
    private void CPUWriteByte(uint address, byte data) => _aica.ArmMemory.WriteMemory(address, data);
}
