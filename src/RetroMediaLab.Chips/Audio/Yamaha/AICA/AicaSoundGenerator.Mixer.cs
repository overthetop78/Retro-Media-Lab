namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    private static void VolumePan(int value, uint volume, uint pan, ref int left, ref int right)
    {
        int temp = FPMul(value, VolumeLut[volume], 15);
        int scaled = FPMul(temp, VolumeLut[0xf - (pan & 0xf)], 15);
        if ((pan & 0x10) != 0)
        {
            left += temp;
            right += scaled;
        }
        else
        {
            left += scaled;
            right += temp;
        }
    }

    private struct VolumeMix
    {
        internal uint DlAtt;
        internal uint DrAtt;
        internal uint DspAtt;
        internal int* DspOut;
    }

    private const int CddaSize = 2352 / 2;
    private static readonly short[] CddaSector = new short[CddaSize];
    private static uint _cddaIndex = CddaSize;

    internal static void InvalidateCddaSector() => _cddaIndex = CddaSize;

    internal static void ReadCddaSample(out int left, out int right)
    {
        left = right = 0;
        if (GdRomAudio.CddaNoInfo)
        {
            InvalidateCddaSector();
            return;
        }
        if (!GdRomAudio.CddaPlaying)
            return;
        if (_cddaIndex >= CddaSize)
        {
            _cddaIndex = 0;
            fixed (short* sector = CddaSector)
                GdRomAudio.ReadCddaSector(sector);
        }
        if (!GdRomAudio.CddaPlaying)
            return;
        left = CddaSector[_cddaIndex++];
        right = CddaSector[_cddaIndex++];
        if (_cddaIndex == CddaSize)
            GdRomAudio.CompleteCddaSector();
    }

    internal static void Sample()
    {
        int mixLeft = 0;
        int mixRight = 0;
        AicaDsp.DspState* dspState = (AicaDsp.DspState*)AicaDsp.StateAddress;
        new Span<int>(dspState->MIXS, 16).Clear();

        Channel.StepAll(ref mixLeft, ref mixRight);

        ReadCddaSample(out int externalLeft, out int externalRight);

        AicaDspOutputVolumeRegister* volume = AicaMemory.DspOutVolume;
        VolumePan(externalLeft, volume[16].EFSDL, volume[16].EFPAN, ref mixLeft, ref mixRight);
        VolumePan(externalRight, volume[17].EFSDL, volume[17].EFPAN, ref mixLeft, ref mixRight);

        AicaDspData* dspData = AicaMemory.DspData;
        dspData->EXTS[0] = unchecked((uint)externalLeft);
        dspData->EXTS[1] = unchecked((uint)externalRight);

        if (AicaConfiguration.DspEnabled)
        {
            AicaDsp.Step();

            for (int index = 0; index < 16; index++)
                VolumePan(*(short*)(dspData->EFREG + index), volume[index].EFSDL, volume[index].EFPAN,
                    ref mixLeft, ref mixRight);
        }

#if LIBRETRO
        if (AicaInterface.MuteAudio)
#else
        if (AicaInterface.FastForwardMode || AicaInterface.MuteAudio)
#endif
            return;

        if (AicaConfiguration.VmuSound)
        {
            int beep = Beep.GetSample();
            mixLeft += beep;
            mixRight += beep;
        }

        AicaCommonData* common = AicaMemory.CommonData;
        if (common->Mono != 0)
            mixLeft = mixRight = FPs(mixLeft + mixRight, 1);

        uint masterVolume = common->MVOL;
        int value = VolumeLut[masterVolume];
        mixLeft = (int)FPMul((long)mixLeft, value, 15);
        mixRight = (int)FPMul((long)mixRight, value, 15);

        if (common->DAC18B != 0)
        {
            mixLeft = FPs(mixLeft, 2);
            mixRight = FPs(mixRight, 2);
        }

#if CLIP_WARN
        if ((short)mixLeft != mixLeft || (short)mixRight != mixRight)
            Console.Write($"Clipped mixl {mixLeft} mixr {mixRight}\n");
#endif

        mixLeft = Math.Clamp(mixLeft, -32768, 32767);
        mixRight = Math.Clamp(mixRight, -32768, 32767);

        AicaAudioOutput.WriteSample((short)mixRight, (short)mixLeft);
    }
}
