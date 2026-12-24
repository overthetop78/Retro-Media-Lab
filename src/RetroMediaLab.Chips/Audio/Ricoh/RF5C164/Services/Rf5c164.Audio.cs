namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    private void GenerateSamples(uint length)
    {
        unchecked
        {
            int previousLeft = _state.LastOutput[0];
            int previousRight = _state.LastOutput[1];
            if (_state.Enabled != 0)
            {
                for (int i = 0; (uint)i < length; i++)
                {
                    int left = 0, right = 0;
                    for (int j = 0; j < ChannelCount; j++)
                    {
                        if ((_state.ActiveChannels & (1 << j)) == 0) continue;
                        ChannelState channel = _state.Channels[j];
                        int data = _state.Ram[(int)((channel.Position >> PositionFractionBits) & WaveRamMask)];
                        if (data == LoopMarker)
                        {
                            channel.Position = (uint)channel.LoopStart.Word << PositionFractionBits;
                            data = _state.Ram[channel.LoopStart.Word];
                        }
                        else
                            channel.Position += channel.FrequencyDelta.Word;
                        if (data == LoopMarker) continue;
                        data = (data & SampleSignBit) != 0 ? data & SampleMagnitudeMask : -(data & SampleMagnitudeMask);
                        left += (data * channel.Envelope * (channel.Pan & PanMask)) >> OutputGainShift;
                        right += (data * channel.Envelope * (channel.Pan >> PanBits)) >> OutputGainShift;
                    }
                    if (left < short.MinValue) left = short.MinValue;
                    else if (left > short.MaxValue) left = short.MaxValue;
                    if (right < short.MinValue) right = short.MinValue;
                    else if (right > short.MaxValue) right = short.MaxValue;
                    left = left * _volume / FullVolume;
                    right = right * _volume / FullVolume;
                    _output.AddDeltaFast((uint)i, left - previousLeft, right - previousRight);
                    previousLeft = left;
                    previousRight = right;
                }
                _state.LastOutput[0] = (short)previousLeft;
                _state.LastOutput[1] = (short)previousRight;
            }
            else if ((previousLeft | previousRight) != 0)
            {
                _output.AddDeltaFast(0, -previousLeft, -previousRight);
                _state.LastOutput[0] = _state.LastOutput[1] = 0;
            }
            _output.EndFrame(length);
            _state.RenderedCycles += length * _clockRatio;
        }
    }

    public void Update(uint samples)
    {
        uint clocks = unchecked((uint)_output.ClocksNeeded((int)samples));
        if (clocks > 0) GenerateSamples(clocks);
        _state.RenderedCycles = 0;
    }

}
