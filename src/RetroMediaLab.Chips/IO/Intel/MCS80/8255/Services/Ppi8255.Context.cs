using System.Buffers.Binary;
using System.IO;
using RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Enums;

namespace RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Services;

public sealed partial class Ppi8255
{
    public int ContextSize => 45;
    private const uint ContextSignature = 0x82550001;

    public byte[] SaveContext()
    {
        var state = new byte[ContextSize];
        SaveContext(state);
        return state;
    }

    public void SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException("The 8255 state buffer is too short.", nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, ContextSignature);
        state[4] = _readActive ? (byte)1 : (byte)0;
        state[5] = _writeActive ? (byte)1 : (byte)0;
        state[6] = (byte)_readRegister;
        state[7] = (byte)_writeRegister;
        state[8] = _writeData;
        state[9] = _control;
        state[10] = _outputA;
        state[11] = _outputB;
        state[12] = _outputC;
        state[13] = _inputA;
        state[14] = _inputB;
        state[15] = _inputC;
        state[16] = _freeC;
        state[17] = _freeInputC;
        state[18] = _statusOutputC;
        state[19] = _aInput ? (byte)1 : (byte)0;
        state[20] = _bInput ? (byte)1 : (byte)0;
        state[21] = _resetHigh ? (byte)1 : (byte)0;
        state[22] = (byte)_modeA;
        state[23] = (byte)_modeB;
        state[24] = _ibfA ? (byte)1 : (byte)0;
        state[25] = _ibfB ? (byte)1 : (byte)0;
        state[26] = _obfA ? (byte)1 : (byte)0;
        state[27] = _obfB ? (byte)1 : (byte)0;
        state[28] = _inteInputA ? (byte)1 : (byte)0;
        state[29] = _inteOutputA ? (byte)1 : (byte)0;
        state[30] = _inteB ? (byte)1 : (byte)0;
        state[31] = _intrA ? (byte)1 : (byte)0;
        state[32] = _intrB ? (byte)1 : (byte)0;
        state[33] = _readingA ? (byte)1 : (byte)0;
        state[34] = _readingB ? (byte)1 : (byte)0;
        state[35] = _writingA ? (byte)1 : (byte)0;
        state[36] = _writingB ? (byte)1 : (byte)0;
        state[37] = _publishedA;
        state[38] = _publishedB;
        state[39] = _publishedC;
        state[40] = _maskA;
        state[41] = _maskB;
        state[42] = _maskC;
        state[43] = _publishedInterruptA ? (byte)1 : (byte)0;
        state[44] = _publishedInterruptB ? (byte)1 : (byte)0;
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length != ContextSize || BinaryPrimitives.ReadUInt32LittleEndian(state) != ContextSignature) return false;
        if (state[4] > 1) return false;
        if (state[5] > 1) return false;
        if (state[6] > 3) return false;
        if (state[7] > 3) return false;
        if (state[19] > 1) return false;
        if (state[20] > 1) return false;
        if (state[21] > 1) return false;
        if (state[22] > 2) return false;
        if (state[23] > 1) return false;
        if (state[24] > 1) return false;
        if (state[25] > 1) return false;
        if (state[26] > 1) return false;
        if (state[27] > 1) return false;
        if (state[28] > 1) return false;
        if (state[29] > 1) return false;
        if (state[30] > 1) return false;
        if (state[31] > 1) return false;
        if (state[32] > 1) return false;
        if (state[33] > 1) return false;
        if (state[34] > 1) return false;
        if (state[35] > 1) return false;
        if (state[36] > 1) return false;
        if (state[43] > 1) return false;
        if (state[44] > 1) return false;
        return true;
    }

    /// <summary>Restores latches, handshakes and publication state without reading or driving any external pin.</summary>
    public void LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new InvalidDataException("Invalid 8255 context.");
        _readActive = state[4] != 0;
        _writeActive = state[5] != 0;
        _readRegister = state[6];
        _writeRegister = state[7];
        _writeData = state[8];
        _control = state[9];
        _outputA = state[10];
        _outputB = state[11];
        _outputC = state[12];
        _inputA = state[13];
        _inputB = state[14];
        _inputC = state[15];
        _freeC = state[16];
        _freeInputC = state[17];
        _statusOutputC = state[18];
        _aInput = state[19] != 0;
        _bInput = state[20] != 0;
        _resetHigh = state[21] != 0;
        _modeA = (PpiMode)state[22];
        _modeB = (PpiMode)state[23];
        _ibfA = state[24] != 0;
        _ibfB = state[25] != 0;
        _obfA = state[26] != 0;
        _obfB = state[27] != 0;
        _inteInputA = state[28] != 0;
        _inteOutputA = state[29] != 0;
        _inteB = state[30] != 0;
        _intrA = state[31] != 0;
        _intrB = state[32] != 0;
        _readingA = state[33] != 0;
        _readingB = state[34] != 0;
        _writingA = state[35] != 0;
        _writingB = state[36] != 0;
        _publishedA = state[37];
        _publishedB = state[38];
        _publishedC = state[39];
        _maskA = state[40];
        _maskB = state[41];
        _maskC = state[42];
        _publishedInterruptA = state[43] != 0;
        _publishedInterruptB = state[44] != 0;
    }
}
