using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Chips.Memory.Flash;

public sealed partial class X76F100SerialFlash
{
    public partial void Reset();
    public partial void WriteScl(bool value);
    public partial void WriteSda(bool value);

    public bool ReadSda() => _lastCs || _sda;

    public void WriteCs(bool value)
    {
        if (_lastCs && !value)
            _state = State.Stop;
        else if (!_lastCs && value)
        {
            _state = State.Stop;
            _sda = false;
        }
        _lastCs = value;
    }

    public void WriteRst(bool value)
    {
        if (value && !_lastRst && !_lastCs)
        {
            Trace.WriteLine("X76F100: reset");
            _state = State.ResponseToReset;
            _bit = 0;
            _byteOffset = 0;
        }
        _lastRst = value;
    }

    public void SetData(ReadOnlySpan<byte> data)
    {
        int index = 0;
        data.Slice(index, _responseToReset.Length).CopyTo(_responseToReset);
        index += _responseToReset.Length;
        data.Slice(index, _writePassword.Length).CopyTo(_writePassword);
        index += _writePassword.Length;
        data.Slice(index, _readPassword.Length).CopyTo(_readPassword);
        index += _readPassword.Length;
        data.Slice(index, _data.Length).CopyTo(_data);
    }

    public ReadOnlySpan<byte> GetProtectedData() => _data;
    public partial void Serialize(BinaryWriter writer);
    public partial void Deserialize(BinaryReader reader);

    private enum Command
    {
        Write = 0x80,
        Read = 0x81,
        ChangeWritePassword = 0xfc,
        ChangeReadPassword = 0xfe,
        AckPassword = 0x55,
    }

    private enum State
    {
        Stop,
        ResponseToReset,
        LoadCommand,
        LoadPassword,
        VerifyPassword,
        ReadData,
        WriteData,
    }

    private partial int DataOffset();

    private readonly byte[] _data = new byte[112];
    private readonly byte[] _readPassword = new byte[8];
    private readonly byte[] _writePassword = new byte[8];
    private readonly byte[] _responseToReset = [0x19, 0x00, 0xaa, 0x55];
    private readonly byte[] _writeBuffer = new byte[8];
    private bool _lastScl;
    private bool _lastSda;
    private bool _sda;
    private bool _lastRst;
    private bool _lastCs;
    private bool _sclChanged;
    private State _state = State.Stop;
    private byte _command;
    private byte _byteOffset;
    private byte _bit;
    private byte _shift;
}
