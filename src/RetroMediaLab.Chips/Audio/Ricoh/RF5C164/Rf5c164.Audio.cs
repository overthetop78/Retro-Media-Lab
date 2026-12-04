namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    private void pcm_run(uint length)
    {
        unchecked
        {
            int previousLeft = pcm.sampleOutput[0];
            int previousRight = pcm.sampleOutput[1];
            if (pcm.enabled != 0)
            {
                for (int i = 0; (uint)i < length; i++)
                {
                    int left = 0, right = 0;
                    for (int j = 0; j < 8; j++)
                    {
                        if ((pcm.status & (1 << j)) == 0) continue;
                        chan_t channel = pcm.chan[j];
                        int data = pcm.ram[(int)((channel.addr >> 11) & 0xffff)];
                        if (data == 0xff)
                        {
                            channel.addr = (uint)channel.ls.Word << 11;
                            data = pcm.ram[channel.ls.Word];
                        }
                        else
                            channel.addr += channel.fd.Word;
                        if (data == 0xff) continue;
                        data = (data & 0x80) != 0 ? data & 0x7f : -(data & 0x7f);
                        left += (data * channel.env * (channel.pan & 0x0f)) >> 5;
                        right += (data * channel.env * (channel.pan >> 4)) >> 5;
                    }
                    if (left < -32768) left = -32768;
                    else if (left > 32767) left = 32767;
                    if (right < -32768) right = -32768;
                    else if (right > 32767) right = 32767;
                    left = left * pcm_volume / 100;
                    right = right * pcm_volume / 100;
                    AddDeltaFast((uint)i, left - previousLeft, right - previousRight);
                    previousLeft = left;
                    previousRight = right;
                }
                pcm.sampleOutput[0] = (short)previousLeft;
                pcm.sampleOutput[1] = (short)previousRight;
            }
            else if ((previousLeft | previousRight) != 0)
            {
                AddDeltaFast(0, -previousLeft, -previousRight);
                pcm.sampleOutput[0] = pcm.sampleOutput[1] = 0;
            }
            EndFrame(length);
            pcm.cycles += length * ClockRatio;
        }
    }

    private void pcm_update(uint samples)
    {
        uint clocks = ClocksNeeded(samples);
        if (clocks > 0) pcm_run(clocks);
        pcm.cycles = 0;
    }

    private void AddDeltaFast(uint time, int left, int right) => _output.AddDeltaFast(time, left, right);
    private void EndFrame(uint clocks) => _output.EndFrame(clocks);
    private uint ClocksNeeded(uint samples) => unchecked((uint)_output.ClocksNeeded((int)samples));
}
