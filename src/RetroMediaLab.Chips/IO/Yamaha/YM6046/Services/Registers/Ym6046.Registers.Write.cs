namespace RetroMediaLab.Chips.IO.Yamaha.YM6046;

public sealed partial class Ym6046
{
    public void Write(uint offset, uint data)
    {
        if (offset >= FirstDataRegister && offset <= LastDataRegister)
        {
            _registers[offset] = unchecked((byte)data);
            _writes[offset - FirstDataRegister](unchecked((byte)data), _registers[offset + ControlRegisterOffset]);
        }
        else if (offset >= FirstControlRegister && offset <= LastControlRegister)
        {
            if (data != _registers[offset])
            {
                _registers[offset] = unchecked((byte)data);
                _writes[offset - FirstControlRegister](_registers[offset - ControlRegisterOffset], unchecked((byte)data));
            }
        }
        else if (offset is TransmitA or TransmitB or TransmitExtension)
            _registers[offset] = unchecked((byte)data);
        else if (offset is SerialControlA or SerialControlB or SerialControlExtension)
            _registers[offset] = (byte)(data & SerialControlMask);
    }
}
