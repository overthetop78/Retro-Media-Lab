using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42Bis;
public abstract partial class V42BisBase : ModemBufferedTransformer
{
    protected const uint CharacterSize = 8;
    protected const uint AlphabetSize = 1u << (int)CharacterSize;
    protected const uint ReservedCodeWords = 3;
    protected const uint FirstCodeWord = AlphabetSize + ReservedCodeWords;
    protected const uint MinTotalCodeWords = 512;
    protected const int DefaultStringSize = 6;
    protected const int MaxStringSize = 250;
    protected V42BisBase(uint maxCodeWords, int maxStringLength)
    {
        _maxCodeWords = maxCodeWords;
        _maxStringLength = maxStringLength;
        _dict = new(maxCodeWords);
    }

    protected void Push(byte value) => Buffer.Enqueue(value);
    protected virtual void CheckDictSize()
    {
    }

    protected readonly uint _maxCodeWords;
    public uint MaximumCodeWords => _maxCodeWords;
    public int MaximumStringLength => _maxStringLength;

    protected readonly int _maxStringLength;
    protected uint _nextCodeWord = FirstCodeWord;
    protected uint _codeWordSize = CharacterSize + 1;
    protected uint _codeWordThreshold = 2 * AlphabetSize;
    protected readonly Dictionary _dict;
    protected int _lastAddedCode = -1;
    protected int _matchLen;
    protected int _curCode = -1;
    protected bool _transparent = true;
    protected bool _modeTransition;
    protected byte _escapeCode;
    public override void Reset()
    {
        _dict.Reset();
        _nextCodeWord = FirstCodeWord;
        _codeWordSize = CharacterSize + 1;
        _codeWordThreshold = 2 * AlphabetSize;
        _lastAddedCode = -1;
        _matchLen = 0;
        _curCode = -1;
        _transparent = true;
        _modeTransition = false;
        _escapeCode = 0;
    }

    protected void RecoverNode()
    {
        while (true)
        {
            if (++_nextCodeWord >= _maxCodeWords)
                _nextCodeWord = FirstCodeWord;
            Node node = _dict.Get(unchecked((ushort)_nextCodeWord));
            if (!node.IsLeaf())
                continue;
            if (node.IsFree())
                break;
            node.Parent!.RemoveChild(node);
            break;
        }
    }

    protected int AcceptChar(byte octet)
    {
        if (_curCode == -1)
        {
            _curCode = (int)(octet + ReservedCodeWords);
            _matchLen = 1;
            _modeTransition = false;
            return -1;
        }

        _matchLen++;
        Node? node = _dict.GetChild(unchecked((ushort)_curCode), octet);
        if (node is not null && !_modeTransition)
        {
            ushort codeword = _dict.GetCode(node);
            if (codeword != _lastAddedCode)
            {
                _curCode = codeword;
                return -1;
            }
        }

        if (node is null && _matchLen <= _maxStringLength)
        {
            CheckDictSize();
            _dict.AddChild(unchecked((ushort)_nextCodeWord), _dict.Get(unchecked((ushort)_curCode)), octet);
            _lastAddedCode = unchecked((int)_nextCodeWord);
            RecoverNode();
        }
        else
            _lastAddedCode = -1;
        int emitCode;
        if (_modeTransition)
            emitCode = -1;
        else
            emitCode = _curCode;
        _modeTransition = false;
        _curCode = (int)(octet + ReservedCodeWords);
        _matchLen = 1;
        return emitCode;
    }

    public override void CaptureContext(BinaryWriter writer)
    {
        base.CaptureContext(writer);
        writer.Write(_nextCodeWord);
        writer.Write(_codeWordSize);
        writer.Write(_codeWordThreshold);
        _dict.CaptureContext(writer);
        writer.Write(_lastAddedCode);
        writer.Write(_matchLen);
        writer.Write(_curCode);
        writer.Write(_transparent);
        writer.Write(_modeTransition);
        writer.Write(_escapeCode);
    }

    public override void RestoreContext(BinaryReader reader)
    {
        base.RestoreContext(reader);
        _nextCodeWord = reader.ReadUInt32();
        _codeWordSize = reader.ReadUInt32();
        _codeWordThreshold = reader.ReadUInt32();
        _dict.RestoreContext(reader);
        _lastAddedCode = reader.ReadInt32();
        _matchLen = reader.ReadInt32();
        _curCode = reader.ReadInt32();
        _transparent = reader.ReadBoolean();
        _modeTransition = reader.ReadBoolean();
        _escapeCode = reader.ReadByte();
    }
}
