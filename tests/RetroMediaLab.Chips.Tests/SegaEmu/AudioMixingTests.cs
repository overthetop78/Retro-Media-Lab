using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Audio.Sega.PSG.Services;
using RetroMediaLab.Chips.Audio.Sega.PSG.Enums;
using RetroMediaLab.Chips.Audio.Yamaha.YM2612;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

public sealed class AudioMixingTests
{
    [Fact]
    public void PsgMixingCanMuteOneChannelWithoutChangingItsRegisters()
    {
        short[] audible = PsgTone(100), muted = PsgTone(0);
        Assert.Contains(audible, sample => sample != 0);
        Assert.All(muted, sample => Assert.Equal(0, sample));
    }

    private static short[] PsgTone(int volume)
    {
        BandLimitedBuffer output = new(1024);
        output.SetRates(53693175, 44100);
        SegaPsg psg = new(output, SegaPsgType.Integrated);
        psg.Reset(); psg.ChannelVolumes[0] = volume;
        psg.Configure(0,100,0xff);
        psg.Write(0,0x84); psg.Write(0,0x10); psg.Write(0,0x90);
        psg.EndFrame(896040); output.EndFrame(896040);
        short[] samples = new short[output.SamplesAvailable * 2];
        output.ReadSamples(samples,samples.Length / 2);
        return samples;
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void Ym2612MixingControlsEachProgrammedFmChannel(int channel)
    {
        Assert.Contains(FmTone(channel,100), sample => sample != 0);
        Assert.All(FmTone(channel,0), sample => Assert.Equal(0,sample));
    }

    private static int[] FmTone(int channel, int volume)
    {
        Ym2612 fm = new(); fm.Configure(Ym2612.Integrated); fm.Reset();
        fm.ChannelVolumes.Fill(0); fm.ChannelVolumes[channel] = volume;
        uint bank = channel < 3 ? 0u : 2u, local = (uint)channel % 3;
        void Write(uint address, uint value) { fm.Write(bank,address); fm.Write(bank + 1,value); }
        for (uint slot = 0; slot < 4; slot++)
        {
            uint offset = slot * 4 + local;
            Write(0x30 + offset,1); Write(0x40 + offset,0); Write(0x50 + offset,31);
            Write(0x60 + offset,0); Write(0x70 + offset,0); Write(0x80 + offset,0x0f);
        }
        Write(0xb0 + local,7); Write(0xb4 + local,0xc0);
        Write(0xa4 + local,0x22); Write(0xa0 + local,0x69);
        fm.Write(0,0x28); fm.Write(1,0xf0u | (uint)(channel < 3 ? channel : channel + 1));
        int[] stereo = new int[2048]; fm.Update(stereo,stereo.Length / 2);
        return stereo;
    }

    private static readonly (string Pcm, string State)[] Ym2612Reference =
    [
        ("955600D043BD2C1C794F552D4129268E4FDABD04093BCE7CE1C3406084C29D5D", "7BEFCBA1D79FD881FD334E3DB4E06C1011C3205A0F29298785D73332BA2E8201"),
        ("896810BB2CE1ECC3AC2A0326F0F1670BEA442A86E8262A74735BE39EBFB01AFB", "6FEFEFBBF7AAD3FF472784D59A51EE628EF73C4DC80B823E4965340022DE22B1"),
        ("6CD12063A95D01767076C5FF3C3C70F0908DF1E0CB33BBF82BC4F0E79394586C", "576EB0F783B408CB06B153C473412BB05BC56BAE18375AEA832A16BA8513C9F2"),
        ("1BC869B552F3EBB5022482B08904468F45F372D03719F84E68BE8C32B6F9A057", "E60F048F1647B873F574790C58059C574D42FB225426EAB2D6DE2640FF796678"),
        ("F167F63135A8005F99B39CC744DBA57FDB5487881947CA803FB5D0FC1B04FD8B", "23D02F6A96302E4CED5AF071C274903850EA11181FCD702C35032904EF2B1335"),
        ("427F0FB472E95D6F6FFAFF92C44F4430724288253C81F710CC9F88D0F89FB189", "6424F711199982137DB093D877D65D219A14E27F08FF705820FDB4ACE63003E0"),
        ("7430A047EAC5413A29573E6794848B6EF4BBDF427C5360FCC39179006E0FD176", "35D7B8ABEB7372F8FC9CA530F427720F6DB19E70F6298AF42CAE3E5E77F55E5A"),
        ("BEBC53ABFA9F55CBA337585E002B7E19DA3F227A741052CE821F16A2867E0D84", "D4F456A76A39F0D73E9C772D093B1FAB94E3B582DD23EF8F5149DEE2ABAD315E"),
        ("D0571D32DAC35F353483282C57B2C671FF8ADFFFBD560FC11D8E7FB1C945E1E1", "7BEFCBA1D79FD881FD334E3DB4E06C1011C3205A0F29298785D73332BA2E8201"),
        ("71392E37A56315640F804EB244ED979789CCE9788CE81B62C9213482DA783E91", "6FEFEFBBF7AAD3FF472784D59A51EE628EF73C4DC80B823E4965340022DE22B1"),
        ("5D1549D3C1E39F43D8DCAC8C6D71652F0565EF9C7D95D372844B65987E6B28DF", "576EB0F783B408CB06B153C473412BB05BC56BAE18375AEA832A16BA8513C9F2"),
        ("89462D40B122676E3BC16BE0F5FE0A13F944813E3A9BC064BF8872359DDEFC16", "E60F048F1647B873F574790C58059C574D42FB225426EAB2D6DE2640FF796678"),
        ("B0F9BAA7559915FF7D64F0AD9BBC755F831E89ACD09A3AD1D4917935C46F61B6", "23D02F6A96302E4CED5AF071C274903850EA11181FCD702C35032904EF2B1335"),
        ("DB707810CDCE220A0B8687F8B9DCAE0BA0E655647B632FDD13F8BCBDC7167D46", "6424F711199982137DB093D877D65D219A14E27F08FF705820FDB4ACE63003E0"),
        ("C124F2800957E8F6AEC2F3008E56DBCC4EDEC2527E02AB62B4DCFA8AA5C54BA5", "35D7B8ABEB7372F8FC9CA530F427720F6DB19E70F6298AF42CAE3E5E77F55E5A"),
        ("FF6DF8555E542946FCAACE175BD084F982159821BAE192EA7E696A20D25427F5", "D4F456A76A39F0D73E9C772D093B1FAB94E3B582DD23EF8F5149DEE2ABAD315E"),
        ("503FFA1B297A821B6244A6137D24817DB469DC1121B52341B057203B7FB59044", "7BEFCBA1D79FD881FD334E3DB4E06C1011C3205A0F29298785D73332BA2E8201"),
        ("66D83817B0461642D8C02880DA647A3E20F53F82136BA34BC01A5D12FDB72599", "6FEFEFBBF7AAD3FF472784D59A51EE628EF73C4DC80B823E4965340022DE22B1"),
        ("7B6855F3456783DCE8F7F5471435E8C961ED0CC643C7B6A2912D85B193356CD3", "576EB0F783B408CB06B153C473412BB05BC56BAE18375AEA832A16BA8513C9F2"),
        ("C2C1C3FC22B785A7CC3DEDBE61A4ECE6CA1093CC1B721479BF09128116330F14", "E60F048F1647B873F574790C58059C574D42FB225426EAB2D6DE2640FF796678"),
        ("ACCC9B0FFF6D9F00B94A67EDE938EB8B4EF6B67DF974DE5AD1BD350DBEC1D1B9", "23D02F6A96302E4CED5AF071C274903850EA11181FCD702C35032904EF2B1335"),
        ("E7F1705E0367C518CFA8F49675C3C11B5A15D62F92DD4993AD4C39313C121E78", "6424F711199982137DB093D877D65D219A14E27F08FF705820FDB4ACE63003E0"),
        ("9512FE41ADC3CDAEC7C39AAE95C0B713C37BAF9664425FB0FCA3542E9B6ADE5F", "35D7B8ABEB7372F8FC9CA530F427720F6DB19E70F6298AF42CAE3E5E77F55E5A"),
        ("5AC80D2FC3C23BCAC86A853E2C4F1F1B5A96237EBA21E25BDA3A1421C347A551", "7128B385731486FEEEA54153500FEC90D98C52763DECEE4CB179BEE0002F5B4C"),
    ];

    private static Ym2612 ProgrammedYm2612(int type, int algorithm)
    {
        var chip = new Ym2612(); chip.Configure(type); chip.Reset();
        void Write(uint bank, uint address, uint value) { chip.Write(bank, address); chip.Write(bank + 1, value); }
        Write(0, 0x22, 0x0f);
        for (int channel = 0; channel < 6; channel++)
        {
            uint bank = channel < 3 ? 0u : 2u, local = (uint)channel % 3;
            for (uint slot = 0; slot < 4; slot++)
            {
                uint offset = slot * 4 + local;
                Write(bank, 0x30 + offset, 0x71); Write(bank, 0x40 + offset, slot * 4);
                Write(bank, 0x50 + offset, 0x1f); Write(bank, 0x60 + offset, 0x89);
                Write(bank, 0x70 + offset, 3); Write(bank, 0x80 + offset, 0x45);
                Write(bank, 0x90 + offset, slot == 1 ? 0x0bu : 0u);
            }
            Write(bank, 0xb0 + local, (uint)algorithm | 0x38);
            Write(bank, 0xb4 + local, 0xf7); Write(bank, 0xa4 + local, 0x22);
            Write(bank, 0xa0 + local, (uint)(0x69 + channel * 13));
            Write(0, 0x28, 0xf0u | (uint)(channel < 3 ? channel : channel + 1));
        }
        return chip;
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void Ym2612AlgorithmsRestoreExactPcmAndState(int type)
    {
        for (int algorithm = 0; algorithm < 8; algorithm++)
        {
            var chip = ProgrammedYm2612(type, algorithm);
            chip.Update(new int[2048], 1024);
            byte[] saved = new byte[Ym2612.ContextSize]; chip.SaveContext(saved);
            int[] expected = new int[2048]; chip.Update(expected, 1024);
            byte[] expectedState = new byte[saved.Length]; chip.SaveContext(expectedState);
            for (int repeat = 0; repeat < 3; repeat++)
            {
                chip.LoadContext(saved); int[] actual = new int[2048]; chip.Update(actual, 1024);
                Assert.Equal(expected, actual);
                byte[] actualState = new byte[saved.Length]; chip.SaveContext(actualState);
                Assert.Equal(expectedState, actualState);
            }
            string pcm = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(expected.AsSpan())));
            string context = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(expectedState));
            var reference = Ym2612Reference[type * 8 + algorithm];
            Assert.Equal(reference.Pcm, pcm);
            Assert.Equal(reference.State, context);
        }
    }

    [Fact]
    public void Ym2612ConstructorMatchesExplicitDefaultInitialization()
    {
        var automatic = new Ym2612(); var explicitInit = new Ym2612();
        explicitInit.Configure(Ym2612.Discrete); explicitInit.Reset();
        byte[] a = new byte[Ym2612.ContextSize], b = new byte[Ym2612.ContextSize];
        automatic.SaveContext(a); explicitInit.SaveContext(b); Assert.Equal(a, b);
        var mask = typeof(Ym2612).GetField("op_mask", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        Assert.Equal((uint[])mask.GetValue(explicitInit)!, (uint[])mask.GetValue(automatic)!);
    }

    [Theory]
    [InlineData(-1)] [InlineData(3)] [InlineData(int.MinValue)] [InlineData(int.MaxValue)]
    public void Ym2612RejectsUnknownVariantsWithoutMutation(int type)
    {
        var chip = ProgrammedYm2612(Ym2612.Integrated, 7);
        byte[] before = new byte[Ym2612.ContextSize]; chip.SaveContext(before);
        Assert.Throws<ArgumentOutOfRangeException>(() => chip.Configure(type));
        byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
        Assert.Equal(Ym2612.Integrated, (int)typeof(Ym2612).GetField("chip_type", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(chip)!);
    }

    [Theory]
    [InlineData(2420, -1)] [InlineData(2420, 1024)]
    [InlineData(2424, 0)] [InlineData(2424, 1025)]
    [InlineData(2428, -1)] [InlineData(2428, 1025)]
    [InlineData(2432, -1)] [InlineData(2432, 256)]
    [InlineData(2436, 0)] [InlineData(2436, 15)] [InlineData(2436, 17)] [InlineData(2436, 4097)]
    [InlineData(2440, -1)] [InlineData(2440, 4097)]
    public void Ym2612RejectsInvalidTimersBeforeMutation(int offset, int value)
    {
        var chip = ProgrammedYm2612(Ym2612.Integrated, 7);
        byte[] before = new byte[Ym2612.ContextSize]; chip.SaveContext(before);
        byte[] invalid = (byte[])before.Clone();
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(offset), value);
        Assert.Throws<System.IO.InvalidDataException>(() => chip.LoadContext(invalid));
        byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
    }

    [Fact]
    public void Ym2612AcceptsTimerBoundariesAndIgnoresSerializedDetuneTable()
    {
        var chip = ProgrammedYm2612(Ym2612.Integrated, 7);
        var other = ProgrammedYm2612(Ym2612.Integrated, 7);
        byte[] saved = new byte[Ym2612.ContextSize]; chip.SaveContext(saved);
        byte[] invalidTable = (byte[])saved.Clone(); invalidTable.AsSpan(2444, 1024).Fill(0xff);
        chip.LoadContext(invalidTable);
        byte[] canonical = new byte[saved.Length]; chip.SaveContext(canonical); Assert.Equal(saved, canonical);
        int[] a = new int[512], b = new int[512]; chip.Update(a, 256); other.Update(b, 256); Assert.Equal(a, b);
        foreach (var values in new[] { new[] { 0,1024,0,0,4096,0 }, new[] { 1023,1,1024,255,16,4096 } })
        {
            byte[] boundary = (byte[])saved.Clone();
            for (int i = 0; i < values.Length; i++) System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(boundary.AsSpan(2420 + i * 4), values[i]);
            Assert.Equal(boundary.Length, chip.LoadContext(boundary));
        }
    }

    [Fact]
    public void Ym2612ConfigurationPreservesEveryMaskAndInstanceIsolation()
    {
        var first = new Ym2612(); var second = new Ym2612();
        var field = typeof(Ym2612).GetField("op_mask", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        foreach (int type in new[] { 0, 2, 1, 2, 0 })
        {
            uint[] expected = Enumerable.Repeat(uint.MaxValue, 32).ToArray();
            if (type < Ym2612.Enhanced)
                foreach (int index in new[] { 3,7,11,15,17,19,21,22,23,25,26,27,28,29,30,31 }) expected[index] = 0xffffffe0;
            first.Configure(type);
            Assert.Equal(expected, (uint[])field.GetValue(first)!);
            second.Configure(type == Ym2612.Enhanced ? Ym2612.Discrete : Ym2612.Enhanced);
            Assert.Equal(expected, (uint[])field.GetValue(first)!);
        }
    }

    [Theory]
    [InlineData(0x40)] [InlineData(0x85)]
    public void Ym2612SpecialChannelAndCsmRestoreExactPcm(int mode)
    {
        var chip = ProgrammedYm2612(Ym2612.Integrated, 7);
        void Write(uint address, uint value) { chip.Write(0, address); chip.Write(1, value); }
        for (uint slot = 0; slot < 3; slot++)
        {
            Write(0xac + slot, 0x20 + slot);
            Write(0xa8 + slot, 0x53 + slot * 31);
        }
        Write(0x24, 0xff); Write(0x25, 3); Write(0x27, (uint)mode);
        byte[] saved = new byte[Ym2612.ContextSize]; chip.SaveContext(saved);
        int[] expected = new int[256]; chip.Update(expected, 128);
        if (mode == 0x85) Assert.Equal(1u, chip.Read() & 1u);
        byte[] expectedState = new byte[saved.Length]; chip.SaveContext(expectedState);
        chip.LoadContext(saved); int[] actual = new int[256]; chip.Update(actual, 128);
        Assert.Equal(expected, actual);
        byte[] actualState = new byte[saved.Length]; chip.SaveContext(actualState); Assert.Equal(expectedState, actualState);
    }

    [Fact]
    public void Ym2612TimerBOverflowsAtItsPeriodAndCanBeAcknowledged()
    {
        var chip = new Ym2612();
        void Write(uint address, uint value) { chip.Write(0, address); chip.Write(1, value); }
        Write(0x26, 0xff); Write(0x27, 0x0a);
        chip.Update(new int[30], 15); Assert.Equal(0u, chip.Read() & 2u);
        chip.Update(new int[2], 1); Assert.Equal(2u, chip.Read() & 2u);
        Write(0x27, 0x20); Assert.Equal(0u, chip.Read() & 2u);
    }

    [Fact]
    public void Ym2612DacPreservesExactSignedEightBitLevels()
    {
        var chip = ProgrammedYm2612(Ym2612.Integrated, 7);
        chip.ChannelVolumes.Fill(0); chip.ChannelVolumes[5] = 100;
        chip.Write(0, 0x2b); chip.Write(1, 0x80);
        foreach (var value in new[] { (Data: 0u, Pcm: -8192), (Data: 128u, Pcm: 0), (Data: 255u, Pcm: 8128) })
        {
            chip.Write(0, 0x2a); chip.Write(1, value.Data);
            int[] pcm = new int[64]; chip.Update(pcm, 32);
            Assert.All(pcm, sample => Assert.Equal(value.Pcm, sample));
        }
    }


}
