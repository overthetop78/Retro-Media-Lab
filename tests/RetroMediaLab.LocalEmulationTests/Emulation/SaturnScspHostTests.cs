using System.Reflection;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

namespace RetroMediaLab.LocalEmulationTests.Emulation;

public sealed class SaturnScspHostTests
{
    private static SaturnScspHost Create(bool threads = false, int hostSpace = 0,
        Scsp.AudioOutput? output = null, Func<int>? space = null) =>
        new(new SaturnScspHost.Connections(() => 12345, space ?? (() => hostSpace),
            output ?? ((l, r, count) => { }), _ => { }),
            new Scsp.RegisterConnections(() => { }, () => 12345), false, true, threads);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MainIrqIsDeliveredOnceOnTheMachineThread(bool threads)
    {
        int calls = 0;
        int ownerThread = Environment.CurrentManagedThreadId;
        int callbackThread = 0;
        SaturnScspHost host = new(new SaturnScspHost.Connections(() => 12345,
            () => 0, (l, r, count) => { }, _ => { }),
            new Scsp.RegisterConnections(() => { calls++; callbackThread = Environment.CurrentManagedThreadId; }, () => 12345),
            false, true, threads);
        try
        {
            host.WriteWord(0x42A, 0x20);
            host.WriteWord(0x42C, 0x20);
            Assert.Equal(threads ? 0 : 1, calls);
            host.ExecuteNewScsp(1);
            host.SynchronizeSoundCpu();
            Assert.Equal(1, calls);
            Assert.Equal(ownerThread, callbackThread);
            Assert.Equal(0x20, host.Chip.ReadWord(0x42C) & 0x20);
        }
        finally { host.Dispose(); }
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 7)]
    [InlineData(true, 0)]
    [InlineData(true, 7)]
    public void Scsp2SampleProgressIsIndependentOfHostSpace(bool frameAccurate, int hostSpace)
    {
        int published = 0;
        SaturnScspHost host = Create(hostSpace: hostSpace, output: (l, r, count) => published += count);
        try
        {
            host.SetFrameAccurate(frameAccurate);
            typeof(SaturnScspHost).GetMethod("ExecuteScspCycles", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(host, new object[] { 512u });
            int generated = (int)typeof(SaturnScspHost).GetField("_newOutputPosition", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(host)!;
            int remaining = (int)typeof(SaturnScspHost).GetField("_newOutputRemaining", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(host)!;
            Assert.Equal(2, generated);
            Assert.Equal(hostSpace == 0 ? 0 : 2, published);
            Assert.Equal(2, published + remaining);
            Assert.Equal(2u, typeof(Scsp).GetField("_timerSampleCounter", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(host.Chip));
        }
        finally { host.Dispose(); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DspByteWritesDoNotQueueBackOntoTheWorker(bool threads)
    {
        SaturnScspHost host = Create(threads);
        Task? write = null;
        bool completed = false;
        try
        {
            write = Task.Run(() => { host.WriteByte(0x780, 0xAB); host.WriteByte(0x781, 0xCD); });
            try
            {
                await write.WaitAsync(TimeSpan.FromSeconds(2));
                completed = true;
            }
            catch (TimeoutException) { }
            Assert.True(completed, "DSP byte write deadlocked the SCSP2 worker.");
            Assert.Equal(0xABCD, host.Chip.ReadWord(0x780));
        }
        finally
        {
            try { host.Dispose(); }
            finally
            {
                try { if (write is not null) await write; }
                catch (ObjectDisposedException) when (!completed) { }
            }
        }
    }

    [Fact]
    public void PalSchedulingMatchesWithAndWithoutTheWorker()
    {
        (int Count, ulong Pcm, uint TimerSamples, ushort Pending) Run(bool threads)
        {
            int published = 0;
            ulong hash = 14695981039346656037;
            byte[] pcm = new byte[8820 * 4];
            for (int i = 0; i < pcm.Length; i += 4)
            { pcm[i] = 0xD2; pcm[i + 1] = 4; pcm[i + 2] = 0xD7; pcm[i + 3] = 0xF6; }
            void Read(int count, out int leadingSilence, out ReadOnlySpan<byte> first, out ReadOnlySpan<byte> second)
            { leadingSilence = 0; first = pcm.AsSpan(0, count * 4); second = ReadOnlySpan<byte>.Empty; }
            var connections = new SaturnScspHost.Connections(() => 12345, () => 8820,
                (left, right, count) =>
                {
                    for (int i = 0; i < count; i++)
                        hash = unchecked(((hash ^ (uint)left[i]) * 1099511628211 ^ (uint)right[i]) * 1099511628211);
                    published += count;
                }, _ => { });
            SaturnScspHost host = new(connections,
                new Scsp.RegisterConnections(() => { }, () => 12345) { ReadExternalBlock = Read },
                false, true, threads);
            try
            {
                host.ChangeVideoFormat(true);
                host.WriteWord(0x418, 0x03FE);
                for (int line = 0; line < 2 * 313; line++) host.ExecuteNewScsp(10);
                host.SynchronizeSoundCpu();
                uint samples = (uint)typeof(Scsp).GetField("_timerSampleCounter", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(host.Chip)!;
                return (published, hash, samples, host.Chip.ReadWord(0x420));
            }
            finally { host.Dispose(); }
        }
        var synchronous = Run(false);
        Assert.Equal(1763, synchronous.Count);
        Assert.Equal((uint)synchronous.Count, synchronous.TimerSamples);
        Assert.Equal(synchronous, Run(true));
    }

    [Fact]
    public void WorkerFailureIsPropagatedAndDisposeJoinsTheThread()
    {
        SaturnScspHost host = Create(threads: true,
            space: () => throw new InvalidOperationException("host output failure"));
        Thread worker = (Thread)typeof(SaturnScspHost).GetField("_scsp2Thread", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(host)!;
        try
        {
            Assert.Throws<InvalidOperationException>(() =>
            {
                host.ExecuteNewScsp(10);
                host.SynchronizeSoundCpu();
            });
        }
        finally { host.Dispose(); }
        Assert.False(worker.IsAlive);
    }

    [Fact]
    public void AccurateHostPublishesSamplesAndPreservesTheSampleClock()
    {
        int published=0;bool nonzero=false;
        SaturnScspHost host=new(new SaturnScspHost.Connections(()=>12345,()=>8820,
            (l,r,count)=>{published+=count;for(int i=0;i<count;i++)nonzero|=l[i]!=0||r[i]!=0;},_=>{}),
            new Scsp.RegisterConnections(()=>{},()=>12345),ScspEngine.Accurate);
        try
        {
            host.ChangeVideoFormat(true);host.WriteWord(0x400,15);
            host.WriteWord(0,0x300);host.WriteWord(12,0x100);host.WriteWord(22,0xE000);
            for(int line=0;line<313;line++)
            {
                for(int sample=0;sample<3;sample++)host.ExecuteNewScspMixer(512);
                host.Execute();
            }
            Assert.Equal(ScspEngine.Accurate,host.Chip.Engine);
            Assert.Equal(882,published);Assert.True(nonzero);
            Assert.Equal(939u,typeof(Scsp).GetField("_timerSampleCounter",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(host.Chip));
        }
        finally {host.Dispose();}
    }


}
