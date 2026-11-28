using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

file static class ModemV42BisControl
{
    internal const ushort Etm = 0;
    internal const ushort Flush = 1;
    internal const ushort StepUp = 2;
    internal const byte Ecm = 0;
    internal const byte Eid = 1;
    internal const byte Reset = 2;
}

internal abstract partial class ModemV42BisBase
{
    protected sealed partial class Dictionary
    {
        internal void Reset()
        {
            for (ushort i = ReservedCodeWords; i < FirstCodeWord; i++)
                _nodes[i].Assign(Node.MakeRootNode((byte)(i - ReservedCodeWords)));
            for (uint i = FirstCodeWord; i < (uint)_nodes.Length; i++)
                _nodes[i].Assign(new Node());
        }

        internal void AddChild(ushort childCode, Node parent, byte childCharacter)
        {
            Node child = _nodes[childCode];
            child.Assign(new Node(childCharacter, parent));
            parent.AddChild(child);

#if false
            string newString = "";
            Node node = _nodes[childCode];
            while (true)
            {
                string value = node.Character is >= 32 and <= 126
                    ? ((char)node.Character).ToString()
                    : $"\\x{node.Character:x2}";
                newString = value + newString;
                if (node.IsRoot())
                    break;
                node = node.Parent!;
            }
            Debug.WriteLine($"V.42bis Dict::added  {childCode:x4} <=> '{newString}'");
#endif
        }
    }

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
}

internal sealed partial class ModemV42BisCompressor
{
    internal ModemV42BisCompressor(uint maxCodeWords = MinTotalCodeWords, int maxStringLength = DefaultStringSize)
        : base(maxCodeWords, maxStringLength)
    {
        Reset();
    }

    private void PushCode(ushort code)
    {
        _outBitBuf |= (uint)code << _outBitPos;
        _outBitPos += unchecked((int)_codeWordSize);
        while (_outBitPos >= 8)
        {
            Push((byte)(_outBitBuf & 0xff));
            _outBitBuf >>= 8;
            _outBitPos -= 8;
        }
    }

    public override void Write(byte value)
    {
        if (_transparent)
            Push(value);
        if (value == _escapeCode)
        {
            if (_transparent)
                Push(ModemV42BisControl.Eid);
            _escapeCode = unchecked((byte)(_escapeCode + 51));
        }
        int matchedLen = _matchLen;
        int code = AcceptChar(value);
        if (code != -1)
        {
            if (!_transparent)
                PushCode(unchecked((ushort)code));

            _compressTest += 8 * matchedLen - unchecked((int)_codeWordSize);
            _compressTestCount -= matchedLen;
            if (_compressTestCount <= 0)
            {
                if (_transparent && _compressTest > 16)
                    ChangeMode();
                else if (!_transparent && _compressTest < -16)
                    ChangeMode();
            }
        }
    }

    internal void ChangeMode()
    {
        if (_transparent)
        {
            Debug.WriteLine("Compressor: switching to compressed mode");
            Push(_escapeCode);
            Push(ModemV42BisControl.Ecm);
            _transparent = false;
            _compressTestCount = 256;
        }
        else
        {
            Debug.WriteLine("Compressor:: switching to transparent mode");
            Flush(true);
            _transparent = true;
            _compressTestCount = 64;
        }
        _modeTransition = true;
        _compressTest = 0;
    }

    public override void Reset()
    {
        base.Reset();
        _outBitBuf = 0;
        _outBitPos = 0;
        _compressTest = 0;
        _compressTestCount = 64;
    }

    protected override void CheckDictSize()
    {
        if (_transparent)
            return;
        while (_nextCodeWord >= _codeWordThreshold && _codeWordThreshold <= _maxCodeWords)
        {
            Debug.WriteLine("Compressor: STEPUP");
            PushCode(ModemV42BisControl.StepUp);
            _codeWordSize++;
            _codeWordThreshold *= 2;
        }
    }

    private void Flush(bool enterTransparent)
    {
        if (!_transparent)
        {
            if (_curCode != -1 && !_modeTransition)
            {
                PushCode(unchecked((ushort)_curCode));
                _modeTransition = true;
            }
            if (enterTransparent)
                PushCode(ModemV42BisControl.Etm);
            else
            {
                if ((_outBitPos % 8) != 0)
                    PushCode(ModemV42BisControl.Flush);
            }
            while (_outBitPos > 0)
            {
                Push((byte)(_outBitBuf & 0xff));
                _outBitBuf >>= 8;
                _outBitPos -= 8;
            }
            _outBitPos = 0;
        }
    }
}

internal sealed partial class ModemV42BisDecompressor
{
    internal ModemV42BisDecompressor(uint maxCodeWords = MinTotalCodeWords, int maxStringLength = DefaultStringSize)
        : base(maxCodeWords, maxStringLength)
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
                    case ModemV42BisControl.Ecm:
                        Debug.WriteLine("Decompressor: ECM");
                        _transparent = false;
                        _modeTransition = true;
                        break;
                    case ModemV42BisControl.Eid:
                        Debug.WriteLine("Decompressor: EID");
                        acceptChar = true;
                        value = _escapeCode;
                        _escapeCode = unchecked((byte)(_escapeCode + 51));
                        break;
                    case ModemV42BisControl.Reset:
                        Debug.WriteLine("Decompressor: RESET");
                        Reset();
                        break;
                    default:
                        Trace.TraceWarning($"V.42bis: invalid command code {value:x2}");
                        throw new ModemV42BisException("Invalid command code");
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
                    case ModemV42BisControl.Etm:
                        Debug.WriteLine("Decompressor: ETM");
                        _transparent = true;
                        _modeTransition = true;
                        _inputBitCount = 0;
                        _inputBitBuffer = 0;
                        break;
                    case ModemV42BisControl.Flush:
                        Debug.WriteLine("Decompressor: FLUSH");
                        Flush();
                        break;
                    case ModemV42BisControl.StepUp:
                        Debug.WriteLine("Decompressor: STEPUP");
                        ++_codeWordSize;
                        _codeWordThreshold *= 2;
                        if (_codeWordThreshold > _maxCodeWords)
                            throw new ModemV42BisException("Decompressor dictionary size exceeded limit");
                        break;
                }
                return;
            }
            _modeTransition = false;
            Node node = _dict.Get(unchecked((ushort)newCode));
            if (node.IsFree())
            {
                Trace.TraceWarning($"Unknown code {newCode:x}");
                throw new ModemV42BisException("Unknown V.42bis code");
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
            if (_matchLen < _maxStringLength
                && _lastAddedCode != _curCode
                && _dict.GetChild(unchecked((ushort)_curCode), firstChar) is null)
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
}
