using System.Diagnostics;
using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42Bis;
public sealed partial class V42BisCompressor : V42BisBase
{
    public void Flush() => Flush(false);
    private int _compressTest;
    private int _compressTestCount = 64;
    private uint _outBitBuf;
    private int _outBitPos;
    public V42BisCompressor(uint maxCodeWords = MinTotalCodeWords, int maxStringLength = DefaultStringSize) : base(maxCodeWords, maxStringLength)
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
                Push(V42BisControl.Eid);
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

    public void ChangeMode()
    {
        if (_transparent)
        {
            Debug.WriteLine(ModemProtocolDiagnostics.ChangeModeMessage43);
            Push(_escapeCode);
            Push(V42BisControl.Ecm);
            _transparent = false;
            _compressTestCount = 256;
        }
        else
        {
            Debug.WriteLine(ModemProtocolDiagnostics.ChangeModeMessage44);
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
            Debug.WriteLine(ModemProtocolDiagnostics.CheckDictSizeMessage45);
            PushCode(V42BisControl.StepUp);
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
                PushCode(V42BisControl.Etm);
            else
            {
                if ((_outBitPos % 8) != 0)
                    PushCode(V42BisControl.Flush);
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

    public override void CaptureContext(BinaryWriter writer)
    {
        base.CaptureContext(writer);
        writer.Write(_compressTest);
        writer.Write(_compressTestCount);
        writer.Write(_outBitBuf);
        writer.Write(_outBitPos);
    }

    public override void RestoreContext(BinaryReader reader)
    {
        base.RestoreContext(reader);
        _compressTest = reader.ReadInt32();
        _compressTestCount = reader.ReadInt32();
        _outBitBuf = reader.ReadUInt32();
        _outBitPos = reader.ReadInt32();
    }
}
