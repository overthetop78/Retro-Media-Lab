using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Chips.Memory.Flash;

internal sealed partial class X76F100SerialFlash
{
    internal partial void WriteScl(bool value)
    {
        if (!_lastCs)
        {
            switch (_state)
            {
                case State.Stop:
                    break;

                case State.ResponseToReset:
                    if (_lastScl && !value)
                    {
                        if (_bit == 0)
                            _shift = _responseToReset[_byteOffset];
                        _sda = (_shift & 1) != 0;
                        _shift >>= 1;
                        _bit++;
                        if (_bit == 8)
                        {
                            _bit = 0;
                            _byteOffset++;
                            if (_byteOffset == _responseToReset.Length)
                                _byteOffset = 0;
                        }
                    }
                    break;

                case State.LoadCommand:
                case State.LoadPassword:
                case State.VerifyPassword:
                case State.WriteData:
                    if (!_lastScl && value)
                    {
                        if (_bit < 8)
                        {
                            _shift <<= 1;
                            if (_lastSda)
                                _shift |= 1;
                            _bit++;
                        }
                        else
                        {
                            _sda = false;
                            switch (_state)
                            {
                                case State.LoadCommand:
                                    _command = _shift;
                                    Trace.WriteLine($"X76F100: -> command: {_command:x2}");
                                    _state = State.LoadPassword;
                                    break;

                                case State.LoadPassword:
                                    Trace.WriteLine($"X76F100: -> password: {_shift:x2}");
                                    _writeBuffer[_byteOffset++] = _shift;
                                    if (_byteOffset == _writeBuffer.Length)
                                    {
                                        _state = State.VerifyPassword;
                                        byte[] password = (_command & 0xe1) == (int)Command.Read
                                            ? _readPassword : _writePassword;
                                        Trace.WriteLine($"X76F100: Password accepted: {(password.AsSpan().SequenceEqual(_writeBuffer) ? 1 : 0)}");
                                    }
                                    break;

                                case State.VerifyPassword:
                                    Trace.WriteLine($"X76F100: -> verify password: {_shift:x2}");
                                    if (_shift == (int)Command.AckPassword)
                                    {
                                        if ((_command & 0x81) == (int)Command.Read)
                                            _state = State.ReadData;
                                        else if ((_command & 0x81) == (int)Command.Write)
                                            _state = State.WriteData;
                                    }
                                    break;

                                case State.WriteData:
                                    Trace.WriteLine($"X76F100: -> data: {_shift:x2}");
                                    _writeBuffer[_byteOffset++] = _shift;
                                    if (_byteOffset == _writeBuffer.Length)
                                    {
                                        if (_command == (int)Command.ChangeWritePassword)
                                            _writePassword.AsSpan().CopyTo(_writeBuffer);
                                        else if (_command == (int)Command.ChangeReadPassword)
                                            _readPassword.AsSpan().CopyTo(_writeBuffer);
                                        else
                                        {
                                            for (_byteOffset = 0; _byteOffset < _writeBuffer.Length; _byteOffset++)
                                            {
                                                int offset = DataOffset();
                                                if (offset == -1)
                                                    break;
                                                _data[offset] = _writeBuffer[_byteOffset];
                                            }
                                        }
                                        _byteOffset = 0;
                                    }
                                    break;
                            }
                            _bit = 0;
                            _shift = 0;
                        }
                    }
                    break;

                case State.ReadData:
                    if (!_lastScl && value)
                    {
                        if (_bit < 8)
                        {
                            if (_bit == 0)
                            {
                                int offset = DataOffset();
                                _shift = offset != -1 ? _data[offset] : (byte)0;
                            }
                            _sda = (_shift & 0x80) != 0;
                            _shift <<= 1;
                            _bit++;
                        }
                        else
                        {
                            _bit = 0;
                            _sda = false;
                            if (!_lastSda)
                            {
                                Trace.WriteLine("X76F100: ack <-");
                                _byteOffset++;
                            }
                            else
                                Trace.WriteLine("X76F100: nak <-");
                        }
                    }
                    break;
            }
        }
        _sclChanged = _lastScl != value;
        _lastScl = value;
    }

    internal partial void WriteSda(bool value)
    {
        if (_lastScl && !_sclChanged && !_lastCs)
        {
            if (!_lastSda && value)
            {
                Trace.WriteLine("X76F100: goto stop");
                _state = State.Stop;
                _sda = false;
            }

            if (_lastSda && !value)
            {
                switch (_state)
                {
                    case State.Stop:
                        Trace.WriteLine("X76F100: goto start");
                        _state = State.LoadCommand;
                        break;
                    case State.LoadPassword:
                        Trace.WriteLine("X76F100: goto start");
                        break;
                    case State.ReadData:
                        Trace.WriteLine("X76F100: reading");
                        break;
                    default:
                        Trace.WriteLine("X76F100: skipped start (default)");
                        break;
                }

                _bit = 0;
                _byteOffset = 0;
                _shift = 0;
                _sda = false;
            }
        }
        _lastSda = value;
    }

    internal partial void Reset()
    {
        _lastScl = false;
        _sclChanged = false;
        _lastSda = false;
        _sda = false;
        _lastRst = false;
        _lastCs = false;
        _state = State.Stop;
        _bit = 0;
        _byteOffset = 0;
        _command = 0;
        _shift = 0;
        Array.Clear(_writeBuffer);
    }

    private partial int DataOffset()
    {
        int blockOffset = (_command >> 1) & 0x0f;
        int offset = blockOffset * 8 + _byteOffset;
        return offset >= _data.Length ? -1 : offset;
    }

    internal partial void Serialize(BinaryWriter writer)
    {
        writer.Write(_writeBuffer);
        writer.Write(_lastScl);
        writer.Write(_sclChanged);
        writer.Write(_lastSda);
        writer.Write(_sda);
        writer.Write(_lastRst);
        writer.Write(_lastCs);
        writer.Write((int)_state);
        writer.Write(_command);
        writer.Write(_byteOffset);
        writer.Write(_bit);
        writer.Write(_shift);
    }

    internal partial void Deserialize(BinaryReader reader)
    {
        reader.BaseStream.ReadExactly(_writeBuffer);
        _lastScl = reader.ReadBoolean();
        _sclChanged = reader.ReadBoolean();
        _lastSda = reader.ReadBoolean();
        _sda = reader.ReadBoolean();
        _lastRst = reader.ReadBoolean();
        _lastCs = reader.ReadBoolean();
        _state = (State)reader.ReadInt32();
        _command = reader.ReadByte();
        _byteOffset = reader.ReadByte();
        _bit = reader.ReadByte();
        _shift = reader.ReadByte();
    }
}
