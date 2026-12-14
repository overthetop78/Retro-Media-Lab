using System.Diagnostics;
using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42Bis;
public sealed partial class V42BisDecompressor : V42BisBase
{
    private bool _escaped;
    private uint _inputBitBuffer;
    private int _inputBitCount;
    private readonly List<byte> _decodeBuffer = [];
    public V42BisDecompressor(uint maxCodeWords = MinTotalCodeWords, int maxStringLength = DefaultStringSize) : base(maxCodeWords, maxStringLength)
    {
        Reset();
        _decodeBuffer.EnsureCapacity(maxStringLength);
    }

    public override void Write(byte value)
    {
        if (_transparent)
        {
            if (_escaped)
            {
                _escaped = false;
                bool acceptChar = false;
                switch (value)
                {
                    case V42BisControl.Ecm:
                        Debug.WriteLine(ModemProtocolDiagnostics.WriteMessage46);
                        _transparent = false;
                        _modeTransition = true;
                        break;
                    case V42BisControl.Eid:
                        Debug.WriteLine(ModemProtocolDiagnostics.WriteMessage47);
                        acceptChar = true;
                        value = _escapeCode;
                        _escapeCode = unchecked((byte)(_escapeCode + 51));
                        break;
                    case V42BisControl.Reset:
                        Debug.WriteLine(ModemProtocolDiagnostics.WriteMessage48);
                        Reset();
                        break;
                    default:
                        Trace.TraceWarning($"{ModemProtocolDiagnostics.WriteMessage49}{value:x2}");
                        throw new V42BisException(ModemProtocolDiagnostics.WriteMessage50);
                }

                if (!acceptChar)
                    return;
            }
            else if (value == _escapeCode)
            {
                _escaped = true;
                return;
            }

            Push(value);
            AcceptChar(value);
        }
        else
        {
            _inputBitBuffer |= (uint)value << _inputBitCount;
            _inputBitCount += 8;
            if (_inputBitCount < unchecked((int)_codeWordSize))
                return;
            int shift = unchecked((int)(32 - _codeWordSize));
            uint newCode = (_inputBitBuffer << shift) >> shift;
            _inputBitCount -= unchecked((int)_codeWordSize);
            _inputBitBuffer >>= unchecked((int)_codeWordSize);
            if (newCode < ReservedCodeWords)
            {
                switch (newCode)
                {
                    case V42BisControl.Etm:
                        Debug.WriteLine(ModemProtocolDiagnostics.WriteMessage51);
                        _transparent = true;
                        _modeTransition = true;
                        _inputBitCount = 0;
                        _inputBitBuffer = 0;
                        break;
                    case V42BisControl.Flush:
                        Debug.WriteLine(ModemProtocolDiagnostics.WriteMessage52);
                        Flush();
                        break;
                    case V42BisControl.StepUp:
                        Debug.WriteLine(ModemProtocolDiagnostics.WriteMessage53);
                        ++_codeWordSize;
                        _codeWordThreshold *= 2;
                        if (_codeWordThreshold > _maxCodeWords)
                            throw new V42BisException(ModemProtocolDiagnostics.WriteMessage54);
                        break;
                }

                return;
            }

            _modeTransition = false;
            Node node = _dict.Get(unchecked((ushort)newCode));
            if (node.IsFree())
            {
                Trace.TraceWarning($"{ModemProtocolDiagnostics.WriteMessage55}{newCode:x}");
                throw new V42BisException(ModemProtocolDiagnostics.WriteMessage56);
            }

            _decodeBuffer.Clear();
            byte firstChar;
            while (true)
            {
                firstChar = node.Character;
                _decodeBuffer.Insert(0, firstChar);
                if (node.IsRoot())
                    break;
                node = node.Parent!;
            }

            foreach (byte character in _decodeBuffer)
            {
                Push(character);
                if (character == _escapeCode)
                    _escapeCode = unchecked((byte)(_escapeCode + 51));
            }

            if (_matchLen < _maxStringLength && _lastAddedCode != _curCode && _dict.GetChild(unchecked((ushort)_curCode), firstChar)is null)
            {
                _dict.AddChild(unchecked((ushort)_nextCodeWord), _dict.Get(unchecked((ushort)_curCode)), firstChar);
                RecoverNode();
                _lastAddedCode = unchecked((int)_nextCodeWord);
            }
            else
                _lastAddedCode = -1;
            _curCode = unchecked((int)newCode);
            _matchLen = _decodeBuffer.Count;
        }
    }

    private void Flush()
    {
        _inputBitBuffer >>= _inputBitCount & 7;
        _inputBitCount &= ~7;
    }

    public override void Reset()
    {
        base.Reset();
        _escaped = false;
        _inputBitBuffer = 0;
        _inputBitCount = 0;
    }

    public override void CaptureContext(BinaryWriter writer)
    {
        base.CaptureContext(writer);
        writer.Write(_escaped);
        writer.Write(_inputBitBuffer);
        writer.Write(_inputBitCount);
        ModemContextFunctions.WriteBytes(writer, _decodeBuffer);
    }

    public override void RestoreContext(BinaryReader reader)
    {
        base.RestoreContext(reader);
        _escaped = reader.ReadBoolean();
        _inputBitBuffer = reader.ReadUInt32();
        _inputBitCount = reader.ReadInt32();
        _decodeBuffer.Clear();
        _decodeBuffer.AddRange(ModemContextFunctions.ReadBytes(reader));
    }
}
