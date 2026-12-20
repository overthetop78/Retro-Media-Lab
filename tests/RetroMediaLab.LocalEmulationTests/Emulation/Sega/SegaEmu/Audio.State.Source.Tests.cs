using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using System.Buffers.Binary;
using System.Reflection;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

public sealed class AudioStateSourceTests
{
    [Theory]
    [InlineData("PSG")]
    [InlineData("FM")]
    [InlineData("PCM")]
    [InlineData("CDDA")]
    [InlineData("ADPCM")]
    public void ActiveSourceRemainsSampleExactAcrossFourSuccessiveRestores(string source)
    {
        ISegaMachine? board = null;
        try
        {
            var resources = MachineIntegrationTests.Resources();
            bool cd = source is "PCM" or "CDDA";
            if (cd) resources = resources with { LoadFirmware = (_, memory) =>
            {
                memory.Span.Clear();
                BinaryPrimitives.WriteUInt32BigEndian(memory.Span, 0x00ff1000);
                BinaryPrimitives.WriteUInt32BigEndian(memory.Span[4..], 0x200);
                BinaryPrimitives.WriteUInt16BigEndian(memory.Span[0x200..], 0x60fe);
                return memory.Length;
            } };
            board = BoardFactory.Create(cd ? "MegaCd" : source == "ADPCM" ? "Pico" : "MegaDrive", resources);
            Assert.True(cd ? board.Load("") : board.Load("synthetic.md", MachineIntegrationTests.Program(source == "ADPCM" ? (byte)0x82 : (byte)0x80)));
            var sound = BoardField<SoundUnit>(board, "_sound");
            object cpu = global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetField("_mainCpuComponent", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;
            var bus = (ICpu68000Bus)cpu.GetType().GetField("_bus", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(cpu)!;
            if (source == "PSG")
            {
                sound.Psg.Write(0, 0x84); sound.Psg.Write(0, 0x10); sound.Psg.Write(0, 0x90);
            }
            if (source == "FM") ConfigureFm(sound);
            if (cd)
            {
                var scd = BoardField<Scd>(board, "_cdComponent");
                if (source == "PCM")
                {
                    var pcm = scd.PcmChip;
                    for (int i = 0; i < pcm.WaveRam.Length; i++) pcm.WaveRam.Span[i] = (byte)(0x81 + i % 64);
                    pcm.Write(7, 0xc0, 0); pcm.Write(0, 0xff, 0); pcm.Write(1, 0xff, 0);
                    pcm.Write(2, 0, 0); pcm.Write(3, 8, 0); pcm.Write(8, 0xfe, 0);
                }
                else
                {
                    var drive = (Cdd)typeof(CdDrive).GetField("_controller", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scd.Drive)!;
                    drive.Mount(new Disc()); drive.Index = 0; drive.Lba = 0; drive.Status = 1;
                    drive.SeekAudio(0, 0); drive.Fader.Span[0] = drive.Fader.Span[1] = 0x400;
                    scd.Registers[0x36 >> 1].High = 0;
                }
            }
            short[] audio = new short[4096];
            for (int warm = 0; warm < 2; warm++) board.RunFrame(audio);
            for (int repeat = 0; repeat < 4; repeat++)
            {
                if (source == "ADPCM")
                {
                    bus.Write16(0x800012, 0x4000);
                    bus.Write16(0x800010, 0x9f03);
                    bus.Write16(0x800010, 0x1234);
                    bus.Write16(0x800010, 0);
                }
                byte[] saved = new byte[board.StateSize]; board.SaveState(saved);
                int count = board.RunFrame(audio);
                short[] expected = audio.AsSpan(0, count * 2).ToArray();
                Assert.Contains(expected, value => value != 0);
                byte[] expectedState = new byte[board.StateSize]; board.SaveState(expectedState);
                Assert.Equal(saved.Length, board.LoadState(saved));
                Assert.Equal(count, board.RunFrame(audio));
                Assert.Equal(expected, audio.AsSpan(0, count * 2).ToArray());
                byte[] actualState = new byte[board.StateSize]; board.SaveState(actualState);
                Assert.Equal(expectedState, actualState);
            }
        }
        finally { board?.Dispose(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Ym2413MachineOwnsEnableAndRestoresPartialFmState(bool cycle)
    {
        ISegaMachine? board=null;
        try
        {
            var resources=MachineIntegrationTests.Resources();resources.Configuration.Sound.UseOpll=cycle;
            resources.Configuration.Sound.Ym2413Mode=1;
            board=BoardFactory.Create("MasterSystem",resources);
            Assert.True(board.Load("synthetic.sms",MachineIntegrationTests.Program(0x20)));
            var sound=BoardField<SoundUnit>(board,"_sound");Assert.Equal(0xf8u,sound.ReadFm(0,2));
            sound.WriteFm(0,2,1);Assert.Equal(0xf9u,sound.ReadFm(0,2));
            short[] pcm=new short[4096];
            foreach(var command in new (uint Register,uint Value)[]{(0x30,0x10),(0x10,0x80),(0x20,0x15)})
            {
                sound.WriteFm(0,0,command.Register);sound.WriteFm(180,1,command.Value);board.RunFrame(pcm);
            }
            for(int i=0;i<4;i++)board.RunFrame(pcm);
            for(int repeat=0;repeat<3;repeat++)
            {
                byte[] saved=new byte[board.StateSize];board.SaveState(saved);
                int count=board.RunFrame(pcm);short[] expected=pcm.AsSpan(0,count*2).ToArray();
                Assert.Contains(expected,v=>v!=0);
                Assert.Equal(saved.Length,board.LoadState(saved));Assert.Equal(count,board.RunFrame(pcm));
                Assert.Equal(expected,pcm.AsSpan(0,count*2).ToArray());Assert.Equal(0xf9u,sound.ReadFm(0,2));
            }
            // Synchronize the physical state before changing the machine's output latch.
            sound.WriteFm(1080,2,0);Assert.Equal(0xf8u,sound.ReadFm(1080,2));
            board.RunFrame(pcm);board.RunFrame(pcm);
            byte[] muted=new byte[board.StateSize];board.SaveState(muted);
            sound.WriteFm(0,2,1);Assert.Equal(0xf9u,sound.ReadFm(0,2));
            Assert.Equal(muted.Length,board.LoadState(muted));Assert.Equal(0xf8u,sound.ReadFm(0,2));
            sound.WriteFm(0,2,1);
            sound.ResetFm(0);
            Assert.Equal(0xf9u,sound.ReadFm(0,2));
            sound.WriteFm(0,2,0);
            sound.ResetFm(0);
            Assert.Equal(0xf8u,sound.ReadFm(0,2));
            if(cycle)
            {
                sound.ResetFm(0);
                foreach(string field in new[]{"_opllSample","_opllCycles"})
                    Assert.Equal(0,(int)typeof(SoundUnit).GetField(field,BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(sound)!);
            }
        }
        finally {board?.Dispose();}
    }





    private delegate void Ym2413CycleUpdate(Span<int> output,int count);
    [Fact]
    public void Ym2413CycleReconstructsAllLegacyAccumulatorPhases()
    {
        ISegaMachine? board=null;
        try
        {
            var resources=MachineIntegrationTests.Resources();resources.Configuration.Sound.UseOpll=true;resources.Configuration.Sound.Ym2413Mode=1;
            board=BoardFactory.Create("MasterSystem",resources);Assert.True(board.Load("synthetic.sms",MachineIntegrationTests.Program(0x20)));
            var sound=BoardField<SoundUnit>(board,"_sound");sound.WriteFm(0,2,1);
            var update=typeof(SoundUnit).GetMethod("UpdateOpll",BindingFlags.NonPublic|BindingFlags.Instance)!.CreateDelegate<Ym2413CycleUpdate>(sound);
            const int accumulator=1+RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413.Cycle.ContextSize;
            for(int phase=0;phase<18;phase++)
            {
                sound.ResetFm(0);int[] scratch=new int[36];update(scratch,phase);
                byte[] saved=new byte[sound.ContextSize];sound.SaveContext(saved);
                byte[] legacy=(byte[])saved.Clone();
                int sum=BinaryPrimitives.ReadInt32LittleEndian(legacy.AsSpan(accumulator));
                if(phase!=0)
                {
                    for(int i=0;i<phase*2;i++)BinaryPrimitives.WriteInt32LittleEndian(legacy.AsSpan(accumulator+i*4),i==0?sum-(phase*2-1):1);
                }
                int[] expected=new int[72];update(expected,36);
                sound.LoadContext(legacy);int[] actual=new int[72];update(actual,36);Assert.Equal(expected,actual);
                sound.LoadContext(saved);Assert.Equal(phase,(int)typeof(SoundUnit).GetField("_opllCycles",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(sound)!);
            }
            foreach (int latch in new[] { 0, 1, 2, 3, -1 })
            {
                byte[] saved = new byte[sound.ContextSize]; sound.SaveContext(saved);
                const int latchOffset = accumulator + 38 * sizeof(int);
                BinaryPrimitives.WriteInt32LittleEndian(saved.AsSpan(latchOffset), latch);
                sound.LoadContext(saved);
                Assert.Equal((uint)(0xf8 | (latch & 1)), sound.ReadFm(0, 2));
                sound.SaveContext(saved);
                Assert.Equal(latch & 1, BinaryPrimitives.ReadInt32LittleEndian(saved.AsSpan(latchOffset)));
            }
        }
        finally {board?.Dispose();}
    }



    private static T BoardField<T>(ISegaMachine board, string name) =>
        (T)global::RetroMediaLab.Tests.Emulation.Sega.SegaEmu.SegaBoardTestAccess.ImplementationType(board).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;

    private static void ConfigureFm(SoundUnit sound)
    {
        void Write(uint address, uint value) { sound.WriteFm(0, 0, address); sound.WriteFm(0, 1, value); }
        for (uint slot = 0; slot < 4; slot++)
        {
            uint offset = slot * 4;
            Write(0x30 + offset, 1); Write(0x40 + offset, 0); Write(0x50 + offset, 31);
            Write(0x60 + offset, 0); Write(0x70 + offset, 0); Write(0x80 + offset, 0x0f);
        }
        Write(0xb0, 7); Write(0xb4, 0xc0); Write(0xa4, 0x22); Write(0xa0, 0x69); Write(0x28, 0xf0);
    }

    private sealed class Disc : ICdDriveMedia
    {
        public IReadOnlyList<CdTrack> Tracks { get; } = [new(0, 10000, 0)];
        public int LeadOutLba => 10000;
        public bool HasSubchannel => false;
        public void ReadData(int lba, Span<byte> destination, Span<byte> subheader) { destination.Clear(); subheader.Clear(); }
        public void ReadRaw(int track, int lba, Memory<byte> destination) => destination.Span.Clear();
        public int ReadAudio(int trackIndex, long sampleFrame, Span<short> destination)
        {
            for (int i = 0; i < destination.Length; i++) destination[i] = (short)(1000 + (sampleFrame + i) % 512);
            return destination.Length / 2;
        }
        public void ReadSubchannel(int lba, Span<byte> destination) => destination.Clear();
    }

    [Fact]
    public void Ym3438ResetClearsExternalAccumulatorAndPhase()
    {
        ISegaMachine? board = null;
        try
        {
            var resources = MachineIntegrationTests.Resources();
            resources.Configuration.Sound.UseYm3438 = true;
            board = BoardFactory.Create("MegaDrive", resources);
            Assert.True(board.Load("synthetic.md", MachineIntegrationTests.Program(0x80)));
            var sound = BoardField<SoundUnit>(board, "_sound");
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            string[] fields = ["_ym3438SumLeft", "_ym3438SumRight", "_ym3438SampleLeft", "_ym3438SampleRight"];
            foreach (string field in fields) typeof(SoundUnit).GetField(field, flags)!.SetValue(sound, 456);
            typeof(SoundUnit).GetField("_ym3438Cycles", flags)!.SetValue(sound, 17);
            sound.ResetFm(0);
            foreach (string field in fields) Assert.Equal(0, (int)typeof(SoundUnit).GetField(field, flags)!.GetValue(sound)!);
            Assert.Equal(0, (int)typeof(SoundUnit).GetField("_ym3438Cycles", flags)!.GetValue(sound)!);
        }
        finally { board?.Dispose(); }
    }

    private delegate void Ym3438Update(Span<int> buffer, int length);

    [Fact]
    public void Ym3438AccumulatorRestoresAllPhasesAndRemainsReadableByHistoricalAlgorithm()
    {
        ISegaMachine? board = null;
        try
        {
            var resources = MachineIntegrationTests.Resources();
            resources.Configuration.Sound.UseYm3438 = true;
            board = BoardFactory.Create("MegaDrive", resources);
            Assert.True(board.Load("synthetic.md", MachineIntegrationTests.Program(0x80)));
            var sound = BoardField<SoundUnit>(board, "_sound");
            var update = typeof(SoundUnit).GetMethod("UpdateYm3438", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Ym3438Update>(sound);
            byte[] pristine = new byte[sound.ContextSize]; sound.SaveContext(pristine);
            const int accumulatorOffset = 1 + 1252;
            foreach (int polarity in new[] { -1, 1 })
            for (int phase = 0; phase < 24; phase++)
            {
                byte[] historical = (byte[])pristine.Clone();
                var zone = historical.AsSpan(accumulatorOffset, 108);
                short left = polarity > 0 ? short.MaxValue : short.MinValue;
                short right = polarity > 0 ? short.MinValue : short.MaxValue;
                for (int i = 0; i < 24; i++)
                {
                    BinaryPrimitives.WriteInt16LittleEndian(zone[(i * 4)..], left);
                    BinaryPrimitives.WriteInt16LittleEndian(zone[(i * 4 + 2)..], right);
                }
                BinaryPrimitives.WriteInt32LittleEndian(zone[96..], 12345);
                BinaryPrimitives.WriteInt32LittleEndian(zone[100..], -12345);
                BinaryPrimitives.WriteInt32LittleEndian(zone[104..], phase);
                sound.LoadContext(historical);
                byte[] canonical = new byte[sound.ContextSize]; sound.SaveContext(canonical);
                int sumLeft = 0, sumRight = 0;
                for (int i = 0; i < phase; i++)
                {
                    sumLeft += BinaryPrimitives.ReadInt16LittleEndian(canonical.AsSpan(accumulatorOffset + i * 4));
                    sumRight += BinaryPrimitives.ReadInt16LittleEndian(canonical.AsSpan(accumulatorOffset + i * 4 + 2));
                }
                Assert.Equal(phase * left, sumLeft); Assert.Equal(phase * right, sumRight);
                Assert.Equal(historical.AsSpan(accumulatorOffset + 96).ToArray(), canonical.AsSpan(accumulatorOffset + 96).ToArray());
                int[] expected = HistoricalOutput(historical);
                Assert.Equal(expected, HistoricalOutput(canonical));
                int[] actual = new int[192]; update(actual, 96);
                Assert.Equal(expected, actual);
                sound.LoadContext(canonical); update(actual, 96); Assert.Equal(expected, actual);
            }
        }
        finally { board?.Dispose(); }

        static int[] HistoricalOutput(byte[] context)
        {
            var chip = new RetroMediaLab.Chips.Audio.Yamaha.YM3438.Ym3438();
            chip.LoadContext(context.AsSpan(1, 1252));
            short[] accumulator = new short[48];
            for (int i = 0; i < accumulator.Length; i++) accumulator[i] = BinaryPrimitives.ReadInt16LittleEndian(context.AsSpan(1 + 1252 + i * 2));
            int l = BinaryPrimitives.ReadInt32LittleEndian(context.AsSpan(1 + 1252 + 96));
            int r = BinaryPrimitives.ReadInt32LittleEndian(context.AsSpan(1 + 1252 + 100));
            int phase = BinaryPrimitives.ReadInt32LittleEndian(context.AsSpan(1 + 1252 + 104));
            int[] output = new int[192];
            for (int i = 0; i < 96; i++)
            {
                chip.Clock(accumulator.AsSpan(phase * 2, 2));
                phase = (phase + 1) % 24;
                if (phase == 0)
                {
                    l = r = 0;
                    for (int j = 0; j < 24; j++) { l += accumulator[j * 2]; r += accumulator[j * 2 + 1]; }
                }
                output[i * 2] = l * 11; output[i * 2 + 1] = r * 11;
            }
            return output;
        }
    }
}
