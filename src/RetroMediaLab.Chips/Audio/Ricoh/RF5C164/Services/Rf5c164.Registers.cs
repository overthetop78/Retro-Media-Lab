using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    public void Write(uint address, byte data, uint cycles)
    {
        unchecked
        {
            int elapsed = (int)(cycles - _state.RenderedCycles);
            if (elapsed > 0)
                GenerateSamples((uint)(((ulong)elapsed + _clockRatio - 1) / _clockRatio));
            if (address >= WaveBankSize)
            {
                _state.Bank[(int)(address & WaveBankMask)] = data;
                return;
            }
            ChannelState channel = _state.Channels[_state.SelectedChannel];
            switch (address)
            {
                case EnvelopeRegister: channel.Envelope = data; return;
                case PanRegister: channel.Pan = data; return;
                case FrequencyLowRegister: channel.FrequencyDelta.Low = data; return;
                case FrequencyHighRegister: channel.FrequencyDelta.High = data; return;
                case LoopLowRegister: channel.LoopStart.Low = data; return;
                case LoopHighRegister: channel.LoopStart.High = data; return;
                case StartRegister:
                    channel.StartPosition = (uint)data << StartPositionShift;
                    if ((_state.ActiveChannels & (1 << _state.SelectedChannel)) == 0) channel.Position = channel.StartPosition;
                    return;
                case ControlRegister:
                    if ((data & ChannelSelectBit) != 0) _state.SelectedChannel = (byte)(data & ChannelMask);
                    else _state.Bank = new ArrayPointer<byte>(_state.Ram, (data & (WaveBankCount - 1)) << WaveBankShift);
                    _state.Enabled = (byte)(data & ChipEnableBit);
                    return;
                case ChannelDisableRegister:
                    _state.ActiveChannels = (byte)~data;
                    if ((data & 1) != 0) _state.Channels[0].Position = _state.Channels[0].StartPosition;
                    if ((data & 2) != 0) _state.Channels[1].Position = _state.Channels[1].StartPosition;
                    if ((data & 4) != 0) _state.Channels[2].Position = _state.Channels[2].StartPosition;
                    if ((data & 8) != 0) _state.Channels[3].Position = _state.Channels[3].StartPosition;
                    if ((data & 16) != 0) _state.Channels[4].Position = _state.Channels[4].StartPosition;
                    if ((data & 32) != 0) _state.Channels[5].Position = _state.Channels[5].StartPosition;
                    if ((data & 64) != 0) _state.Channels[6].Position = _state.Channels[6].StartPosition;
                    if ((data & 128) != 0) _state.Channels[7].Position = _state.Channels[7].StartPosition;
                    return;
            }
        }
    }

    public byte Read(uint address, uint cycles)
    {
        unchecked
        {
            int elapsed = (int)(cycles - _state.RenderedCycles);
            if (elapsed > 0)
                GenerateSamples((uint)(((ulong)elapsed + _clockRatio - 1) / _clockRatio));
            if (address >= WaveBankSize) return _state.Bank[(int)(address & WaveBankMask)];
            if (address >= PositionRegistersStart && address < PositionRegistersEnd)
            {
                int index = (int)((address >> 1) & ChannelMask);
                int shift = (address & 1) != 0 ? StartPositionShift : PositionFractionBits;
                return (byte)(_state.Channels[index].Position >> shift);
            }
            return byte.MaxValue;
        }
    }
}
