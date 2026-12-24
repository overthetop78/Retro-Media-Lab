using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Enums;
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
        Sn764xx psg = new(output, Sn764xxProfile.Integrated);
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



    private static readonly (string Pcm, string State)[] Ym3438Reference =
    [
        ("456BC6D6FD9485CC35B7009D0D9B42846FB942777FA795EFC761DBED31BACBC2", "0EAE9710FA2AE8E75CD1272B8D5DF82957C8A7BC5E60FE68B58D7FAE030D4C48"),
        ("3EBB268F586239A4C6A9530D7EBB469CED810B37D16EF21A17EC6EAAD84F1D8C", "04B942A60B63530D20307595764C32671820BC16B9E3D6B581FB0FB80692D1C9"),
        ("193EA8F38D24EACE692F005A3215BAE9EEB2C924F0AC138F809D4B0478D90C30", "2A41628D70C6DAC28DFB046C29CA9C69A1893E69DDAF812928E271C339C6897D"),
        ("50A0842E11E11F42159817A9444E0ADE06D6271186CDF8A92C0B0BDCD19EEAA6", "69105C95A11D1F705DBAFCF8EC4B0426F77FAE7E371FD5D09D2A77A285D3C0EC"),
        ("56AC5F8CCB954471D704FFBA4BF9B8DBE3374A35ABF1F24E7AE405075933A7C7", "309ED094E0A8B397BC81A501372CFB72A39C70D130D013C305F2A0B8BC591FCB"),
        ("5E111BC39ADCB4187252860ACA183D90E67270924D84238202B12B853B1D22DF", "F412F2C911806559C7A9D263255ACB8BBCC8EED90C8A40DA726C6208211164BA"),
        ("5C9993B55266D876E463E2B25DB0616F5ECEA5887F8C5907B512CD4E9A28DC06", "73D26879C21C983CD2EDCCD29B9B7A07C0BB490492B76592CDF96F9D6D379755"),
        ("3F3B2EFB7D9FBE2A6F6071AF6ACDB42F7003930829A0ACC7C0B4867984066225", "75B9D65BB11DE1B359A548620D00B63F3A57F4462F194FA386BF38EC7C15CC0D"),
        ("1567413C0164DF61631ADF3365C73E6CC9DC08B5FB65E5A8AF88F1E94AEDAFEB", "1BAD53F5B823A6B6962A5FFC0C2B2A57F29F93BC3F703B51E9D724AE6EAD0268"),
        ("76735BC7DDDAB0901EAF86BB5B18A4AEA16530689890C9700F767779DAC3400E", "E3C1B80348AB2190987DDC970B502F1283AF5320B70226B905550139E0986F89"),
        ("06AC3C715EEBE9E600D69396EAFDC945BAFC03499A63075A5210DC9FEEFAE279", "AEF7C7E589EA6E58BDEF67AC8D1468B81A37E4D30007F30BF375444239F5FD04"),
        ("A03BE677F16CB43E75D58CD2ADC1F89CAB9578F820639689FE37DFCE600EFC7D", "9C5B76D3517F02C698B1FEA1A23192C87B6E0AE1ABF4D08B2B01528D80BE8621"),
        ("7707EE9EF81C32ED22A7FFD0CFBEB40E53602D829D56226B55FD8B94732E7F32", "F240E5E1ED2A080E75F33E48DB6ABAD431B9129F9EDCE21DE6AA31CC5FD2B729"),
        ("12D5EF6024E16C87F7F4D6A398373D458A0EA93BC9E51C3470A240644D318A3A", "3D353EB54C2523DB22EA24D573ED04870715AC3A5D5F13509714AC74B1882725"),
        ("49EA379A149901EFD7873C310C92E6D1F986C349864C7AADEECC6E7E6A74AE2D", "78B3A2BB42CE0E2C468E68B8CC764B46754171296F90938F7E55CB396CB8C182"),
        ("3243786778632CB9CA98DFD1A01FD1627C84689988B6DAE44024F565DDC68EE9", "4F1ABF0F5E96E4A985359069380C4599EFC97323EEFD4B1BE45896CCEC39823A"),
        ("456BC6D6FD9485CC35B7009D0D9B42846FB942777FA795EFC761DBED31BACBC2", "0EAE9710FA2AE8E75CD1272B8D5DF82957C8A7BC5E60FE68B58D7FAE030D4C48"),
        ("3EBB268F586239A4C6A9530D7EBB469CED810B37D16EF21A17EC6EAAD84F1D8C", "04B942A60B63530D20307595764C32671820BC16B9E3D6B581FB0FB80692D1C9"),
        ("193EA8F38D24EACE692F005A3215BAE9EEB2C924F0AC138F809D4B0478D90C30", "2A41628D70C6DAC28DFB046C29CA9C69A1893E69DDAF812928E271C339C6897D"),
        ("50A0842E11E11F42159817A9444E0ADE06D6271186CDF8A92C0B0BDCD19EEAA6", "69105C95A11D1F705DBAFCF8EC4B0426F77FAE7E371FD5D09D2A77A285D3C0EC"),
        ("56AC5F8CCB954471D704FFBA4BF9B8DBE3374A35ABF1F24E7AE405075933A7C7", "309ED094E0A8B397BC81A501372CFB72A39C70D130D013C305F2A0B8BC591FCB"),
        ("5E111BC39ADCB4187252860ACA183D90E67270924D84238202B12B853B1D22DF", "F412F2C911806559C7A9D263255ACB8BBCC8EED90C8A40DA726C6208211164BA"),
        ("5C9993B55266D876E463E2B25DB0616F5ECEA5887F8C5907B512CD4E9A28DC06", "73D26879C21C983CD2EDCCD29B9B7A07C0BB490492B76592CDF96F9D6D379755"),
        ("3F3B2EFB7D9FBE2A6F6071AF6ACDB42F7003930829A0ACC7C0B4867984066225", "75B9D65BB11DE1B359A548620D00B63F3A57F4462F194FA386BF38EC7C15CC0D"),
        ("1567413C0164DF61631ADF3365C73E6CC9DC08B5FB65E5A8AF88F1E94AEDAFEB", "1BAD53F5B823A6B6962A5FFC0C2B2A57F29F93BC3F703B51E9D724AE6EAD0268"),
        ("76735BC7DDDAB0901EAF86BB5B18A4AEA16530689890C9700F767779DAC3400E", "E3C1B80348AB2190987DDC970B502F1283AF5320B70226B905550139E0986F89"),
        ("06AC3C715EEBE9E600D69396EAFDC945BAFC03499A63075A5210DC9FEEFAE279", "AEF7C7E589EA6E58BDEF67AC8D1468B81A37E4D30007F30BF375444239F5FD04"),
        ("A03BE677F16CB43E75D58CD2ADC1F89CAB9578F820639689FE37DFCE600EFC7D", "9C5B76D3517F02C698B1FEA1A23192C87B6E0AE1ABF4D08B2B01528D80BE8621"),
        ("7707EE9EF81C32ED22A7FFD0CFBEB40E53602D829D56226B55FD8B94732E7F32", "F240E5E1ED2A080E75F33E48DB6ABAD431B9129F9EDCE21DE6AA31CC5FD2B729"),
        ("12D5EF6024E16C87F7F4D6A398373D458A0EA93BC9E51C3470A240644D318A3A", "3D353EB54C2523DB22EA24D573ED04870715AC3A5D5F13509714AC74B1882725"),
        ("49EA379A149901EFD7873C310C92E6D1F986C349864C7AADEECC6E7E6A74AE2D", "78B3A2BB42CE0E2C468E68B8CC764B46754171296F90938F7E55CB396CB8C182"),
        ("3243786778632CB9CA98DFD1A01FD1627C84689988B6DAE44024F565DDC68EE9", "4F1ABF0F5E96E4A985359069380C4599EFC97323EEFD4B1BE45896CCEC39823A"),
    ];

    private static RetroMediaLab.Chips.Audio.Yamaha.YM3438.Ym3438 ProgrammedYm3438(uint type, int algorithm)
    {
        var chip = new RetroMediaLab.Chips.Audio.Yamaha.YM3438.Ym3438();
        chip.Configure(type);
        chip.Reset();
        short[] tick = new short[2];
        void Write(uint bank, uint address, uint value)
        {
            chip.Write(bank, (byte)address);
            for (int i = 0; i < 24; i++) chip.Clock(tick);
            chip.Write(bank + 1, (byte)value);
            for (int i = 0; i < 24; i++) chip.Clock(tick);
        }
        Write(0, 0x22, 0x0f);
        for (int channel = 0; channel < 6; channel++)
        {
            uint bank = channel < 3 ? 0u : 2u, local = (uint)channel % 3;
            for (uint slot = 0; slot < 4; slot++)
            {
                uint offset = slot * 4 + local;
                Write(bank, 0x30 + offset, 0x71);
                Write(bank, 0x40 + offset, slot * 4);
                Write(bank, 0x50 + offset, 0x1f);
                Write(bank, 0x60 + offset, 0x89);
                Write(bank, 0x70 + offset, 1);
                Write(bank, 0x80 + offset, 0x0f);
                Write(bank, 0x90 + offset, slot == 0 ? 8u : 0u);
            }
            Write(bank, 0xb0 + local, (uint)algorithm | 0x30);
            Write(bank, 0xb4 + local, 0xf7);
            Write(bank, 0xa4 + local, 0x22);
            Write(bank, 0xa0 + local, (uint)(0x69 + channel * 7));
            Write(0, 0x28, 0xf0u | (uint)(channel < 3 ? channel : channel + 1));
        }
        return chip;
    }




    [Fact]
    public void Ym3438ReferenceAndPendingIoRestore()
    {
        for (uint variant = 0; variant < 4; variant++)
        for (int algorithm = 0; algorithm < 8; algorithm++)
        {
            var chip = ProgrammedYm3438(variant, algorithm);
            short[] pcm = new short[8192];
            for (int i = 0; i < pcm.Length; i += 2) chip.Clock(pcm.AsSpan(i, 2));
            Assert.Contains(pcm, sample => sample != 0);
            chip.Write(0, 0x22);
            chip.Clock(pcm.AsSpan(0, 2));
            byte[] saved = new byte[RetroMediaLab.Chips.Audio.Yamaha.YM3438.Ym3438.ContextSize];
            chip.SaveContext(saved);
            short[] expected = new short[4096];
            for (int i = 0; i < expected.Length; i += 2) chip.Clock(expected.AsSpan(i, 2));
            byte[] final = new byte[saved.Length]; chip.SaveContext(final);
            chip.LoadContext(saved);
            short[] actual = new short[expected.Length];
            for (int i = 0; i < actual.Length; i += 2) chip.Clock(actual.AsSpan(i, 2));
            Assert.Equal(expected, actual);
            byte[] restored = new byte[saved.Length]; chip.SaveContext(restored);
            Assert.Equal(final, restored);
            string pcmHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(expected.AsSpan())));
            string stateHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(final));
            Assert.Equal(Ym3438Reference[variant * 8 + algorithm], (pcmHash, stateHash));
        }
    }

    [Fact]
    public void Ym3438ConstructorMatchesResetAndConfigureRejectsUnknownFlags()
    {
        var chip = new RetroMediaLab.Chips.Audio.Yamaha.YM3438.Ym3438();
        byte[] initial = new byte[RetroMediaLab.Chips.Audio.Yamaha.YM3438.Ym3438.ContextSize];
        byte[] reset = new byte[initial.Length];
        chip.SaveContext(initial); chip.Reset(); chip.SaveContext(reset);
        Assert.Equal(0u, chip.ReadIrqPin());
        Assert.Equal(initial, reset);
        var type = chip.GetType().GetField("chip_type", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        for (uint flags = 0; flags < 4; flags++)
        {
            chip.Configure(flags);
            Assert.Equal(flags, (uint)type.GetValue(chip)!);
            foreach (uint invalid in new[] { 4u, 5u, uint.MaxValue })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => chip.Configure(invalid));
                Assert.Equal(flags, (uint)type.GetValue(chip)!);
                chip.SaveContext(reset); Assert.Equal(initial, reset);
            }
        }
        Assert.Throws<ArgumentException>(() => chip.Clock(new short[1]));
    }

    [Fact]
    public void Ym3438ChannelVolumesPreserveRoutingAndHardwareState()
    {
        var raw = ProgrammedYm3438(2, 7);
        var mixed = ProgrammedYm3438(2, 7);
        int[] volumes = [0, 50, 100, 150, 200, 75];
        volumes.CopyTo(mixed.ChannelVolumes);
        int[] order = [1, 5, 3, 0, 4, 2];
        short[] original = new short[2], actual = new short[2];
        for (int i = 0; i < 1536; i++)
        {
            raw.Clock(original); mixed.Clock(actual);
            int volume = volumes[order[(i % 24) / 4]];
            Assert.Equal((short)(original[0] * volume / 100), actual[0]);
            Assert.Equal((short)(original[1] * volume / 100), actual[1]);
        }
        byte[] expectedState = new byte[RetroMediaLab.Chips.Audio.Yamaha.YM3438.Ym3438.ContextSize];
        byte[] actualState = new byte[expectedState.Length];
        raw.SaveContext(expectedState); mixed.SaveContext(actualState);
        Assert.Equal(expectedState, actualState);
    }
}
