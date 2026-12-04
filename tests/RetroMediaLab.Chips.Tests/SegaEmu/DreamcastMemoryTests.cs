using System.Runtime.InteropServices;
using System.Numerics;
using System.Reflection;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.ARM.ARMv3.ARM7;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast.Holly;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Chips.Video.NEC.PowerVr2.Vulkan;
using Vk = Silk.NET.Vulkan;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

public sealed class DreamcastMemoryTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void MapleReplyStateValidatesCountsAndPayloadBeforeGrowingItsBuffer(int scenario)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var type = typeof(RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface);
        var storage = type.GetField("_replyWords", flags)!;
        var length = type.GetField("_replyWordCount", flags)!;
        object originalStorage = storage.GetValue(null)!, originalLength = length.GetValue(null)!;
        var replies = RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.DmaOut;
        var originalReplies = replies.ToArray();
        bool reset = RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.DdtPendingReset;
        bool occupied = RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.SdckbOccupied;
        try
        {
            RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.ClearDmaReplies();
            storage.SetValue(null, Array.Empty<uint>());
            if (scenario == 3)
            {
                length.SetValue(null, RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.MaximumDmaReplyWords);
                Assert.Throws<InvalidDataException>(() =>
                    RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.ReserveDmaReply(0x0C001000, 1).ToArray());
                Assert.Empty((uint[])storage.GetValue(null)!);
                Assert.Empty(replies);
                return;
            }
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(false); writer.Write(false);
                writer.Write(scenario == 1 ? uint.MaxValue : scenario == 0 ? 2u : 1u);
                if (scenario != 1)
                {
                    writer.Write(0x0C001000u); writer.Write(256u);
                    if (scenario == 0)
                    {
                        for (uint word = 0; word < 256; word++) writer.Write(word);
                        writer.Write(0x0C002000u); writer.Write(1u); writer.Write(0x12345678u);
                        for (int port = 0; port < RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDevices.PortCount * 6; port++)
                            writer.Write((byte)RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType.None);
                    }
                }
            }
            stream.Position = 0;
            using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            if (scenario != 0)
            {
                Assert.Throws<InvalidDataException>(() =>
                    RetroMediaLab.Chips.Controllers.Sega.Maple.MapleConfiguration.DeserializeDevices(reader, 842, true));
                Assert.Empty(replies);
                Assert.Empty((uint[])storage.GetValue(null)!);
            }
            else
            {
                RetroMediaLab.Chips.Controllers.Sega.Maple.MapleConfiguration.DeserializeDevices(reader, 842, true);
                Assert.Equal(new[] { (0x0C001000u, 0, 256), (0x0C002000u, 256, 1) }, replies);
                Assert.Equal(Enumerable.Range(0, 256).Select(word => (uint)word),
                    RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.GetDmaReply(0, 256).ToArray());
                Assert.Equal(0x12345678u,
                    RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.GetDmaReply(256, 1)[0]);
            }
        }
        finally
        {
            replies.Clear(); replies.AddRange(originalReplies);
            storage.SetValue(null, originalStorage); length.SetValue(null, originalLength);
            RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.DdtPendingReset = reset;
            RetroMediaLab.Chips.Controllers.Sega.Maple.MapleInterface.SdckbOccupied = occupied;
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(17)]
    public void VulkanDescriptorWritesRejectMissingPayloadBeforeCallingTheDriver(int count)
    {
        using var device = new PvrVulkanDevice(default);
        var updates = new PvrVulkanDescriptorWrite[count];
        for (int i = 0; i < count - 1; i++)
            updates[i] = i % 2 == 0
                ? new(new Vk.DescriptorSet(1), 0, 0, Vk.DescriptorType.CombinedImageSampler,
                    new Vk.DescriptorImageInfo(new Vk.Sampler(2), new Vk.ImageView(3), Vk.ImageLayout.ShaderReadOnlyOptimal), null)
                : new(new Vk.DescriptorSet(1), 1, 0, Vk.DescriptorType.UniformBuffer, null,
                    new Vk.DescriptorBufferInfo(new Vk.Buffer(4), 0, 64));
        var failure = Assert.Throws<ArgumentException>(() => device.UpdateDescriptorSets(updates));
        Assert.Equal("updates", failure.ParamName);
        device.UpdateDescriptorSets([]);
    }

    [ThreadStatic] private static int _oitResetCalls;
    [ThreadStatic] private static uint _oitResetTarget, _oitResetValue;
    [ThreadStatic] private static nint _oitResetOffset, _oitResetSize;

    [UnmanagedCallersOnly]
    private static unsafe void RecordOitCounterReset(uint target, nint offset, nint size, void* value)
    {
        _oitResetCalls++;
        _oitResetTarget = target;
        _oitResetOffset = offset;
        _oitResetSize = size;
        _oitResetValue = *(uint*)value;
    }

    [Fact]
    public unsafe void OpenGlOitWithoutDiagnosticFunctionsStillResetsItsRenderCounter()
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var current = typeof(PvrGl).GetField("_current", flags)!;
        object? previous = current.GetValue(null);
        var ready = typeof(PvrGl4).GetField("_overflowReadbackReady", flags)!;
        var available = typeof(PvrGl4).GetField("_overflowReadbackAvailable", flags)!;
        object oldReady = ready.GetValue(null)!, oldAvailable = available.GetValue(null)!;
        _oitResetCalls = 0;
        try
        {
            ready.SetValue(null, false);
            available.SetValue(null, false);
            PvrGl.Bind(name => name == "glBufferSubData"
                ? (nint)(delegate* unmanaged<uint, nint, nint, void*, void>)&RecordOitCounterReset : 0);
            PvrGl4.CheckOverflowAndReset();
            PvrGl4.CheckOverflowAndReset();
            Assert.False((bool)available.GetValue(null)!);
            Assert.True((bool)ready.GetValue(null)!);
            Assert.Equal(2, _oitResetCalls);
            Assert.Equal((uint)PvrGl4.AtomicCounterBuffer, _oitResetTarget);
            Assert.Equal((nint)0, _oitResetOffset);
            Assert.Equal((nint)sizeof(uint), _oitResetSize);
            Assert.Equal(0u, _oitResetValue);
        }
        finally
        {
            current.SetValue(null, previous);
            ready.SetValue(null, oldReady);
            available.SetValue(null, oldAvailable);
        }
    }

    private sealed class CaptureDisposalProbe(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }

    [Fact]
    public void VulkanCaptureDisposalContinuesAfterFailures()
    {
        var calls = new List<int>();
        IDisposable[] objects =
        [
            new CaptureDisposalProbe(() => { calls.Add(1); throw new InvalidOperationException("first"); }),
            new CaptureDisposalProbe(() => { calls.Add(2); throw new InvalidOperationException("second"); }),
            new CaptureDisposalProbe(() => calls.Add(3))
        ];
        var dispose = typeof(PvrVulkanContext).GetMethod("DisposeCaptureObjects",
            BindingFlags.Static | BindingFlags.NonPublic)!;
        var failure = Assert.Throws<TargetInvocationException>(() => dispose.Invoke(null, [objects]));
        var aggregate = Assert.IsType<AggregateException>(failure.InnerException);
        Assert.Equal(2, aggregate.InnerExceptions.Count);
        Assert.Equal(new[] { 1, 2, 3 }, calls);
    }

    [Fact]
    public void OpenGlReturnedFenceCannotOutliveItsWindowOrGeneration()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var type = typeof(PvrFrameOutput).Assembly
            .GetType("RetroMediaLab.Chips.Video.NEC.PowerVr2.PvrOpenGlRenderer")!
            .GetNestedType("SharedCaptureSlot", BindingFlags.NonPublic)!;
        object slot = Activator.CreateInstance(type, flags, null, new object[] { 0 }, null)!;
        var begin = type.GetMethod("BeginGeneration", flags)!;
        var window = type.GetMethod("SetAcceptingReturn", flags)!;
        var callback = type.GetField("ReturnFence", flags)!;
        var returned = type.GetField("ReturnedFence", flags)!;
        begin.Invoke(slot, null);
        var oldReturn = (Func<nint, bool>)callback.GetValue(slot)!;
        Assert.False(oldReturn(1));
        window.Invoke(slot, [true]);
        Assert.False(oldReturn(0));
        Assert.True(oldReturn(1));
        Assert.False(oldReturn(2));
        window.Invoke(slot, [false]);
        Assert.False(oldReturn(3));
        returned.SetValue(slot, (nint)0);
        begin.Invoke(slot, null);
        window.Invoke(slot, [true]);
        Assert.False(oldReturn(4));
        var currentReturn = (Func<nint, bool>)callback.GetValue(slot)!;
        Assert.True(currentReturn(5));
        window.Invoke(slot, [false]);
        returned.SetValue(slot, (nint)0);
        for (int attempt = 0; attempt < 128; attempt++)
        {
            window.Invoke(slot, [true]);
            Parallel.Invoke(() => currentReturn(6), () => window.Invoke(slot, [false]));
            Assert.False(currentReturn(7));
            nint value = (nint)returned.GetValue(slot)!;
            Assert.True(value is 0 or 6);
            returned.SetValue(slot, (nint)0);
        }
    }

    [Fact]
    public unsafe void AicaInternalDmaBoundsBothAreasAndDoesNotReenterThroughItsRegisters()
    {
        byte[] registers = AicaMemory.RegisterBytes.ToArray();
        var platform = Sh4DreamcastRuntime.Platform;
        uint previousSize = platform.AramSize, previousMask = platform.AramMask;
        bool ownsRam = AicaInterface.Ram == null;
        byte[]? ram = ownsRam ? null : new ReadOnlySpan<byte>(AicaInterface.Ram, (int)AicaInterface.RamSize).ToArray();
        uint external = HollySystemBus.SB_ISTEXT;
        bool armInterrupt = AicaArmMemory.AicaInterrupt;
        try
        {
            if (ownsRam)
            {
                platform.AramSize = 2 * 1024 * 1024;
                platform.AramMask = platform.AramSize - 1;
                AicaInterface.RamRegion.Allocate(AicaInterface.RamSize);
            }
            AicaMemory.RegisterBytes.Clear();
            HollySystemBus.SB_ISTEXT = 0;
            new Span<byte>(AicaInterface.Ram, (int)AicaInterface.RamSize).Clear();
            void Run(uint wave, uint register, uint words, bool toWave, bool clear = false)
            {
                AicaMemory.CommonData->DMEA_hi = wave >> 16;
                AicaMemory.CommonData->DMEA_lo = (wave & 0xFFFF) >> 2;
                AicaMemory.CommonData->DRGA = register >> 2;
                AicaMemory.CommonData->DLG = words;
                AicaMemory.CommonData->DDIR = toWave ? 1u : 0u;
                AicaMemory.CommonData->DGATE = clear ? 1u : 0u;
                AicaMemory.SCIPD->Full = AicaMemory.MCIPD->Full = 0;
                Aica.WriteTimerAndInterruptRegister(0x288Cu, *(uint*)(AicaMemory.Registers + 0x288C) | 1u);
                Assert.Equal(0u, AicaMemory.CommonData->DEXE);
                Assert.Equal(1u << 4, AicaMemory.SCIPD->Full);
                Assert.Equal(1u << 4, AicaMemory.MCIPD->Full);
            }

            uint end = AicaInterface.RamSize - 4;
            *(uint*)(AicaMemory.Registers + 0x2000) = 0x1234;
            *(uint*)AicaInterface.Ram = 0x76543210;
            Run(end, 0x2000, 2, true);
            Assert.Equal(0x1234u, *(uint*)(AicaInterface.Ram + end));
            Assert.Equal(0x76543210u, *(uint*)AicaInterface.Ram);
            *(uint*)(AicaMemory.Registers + 0x2004) = 0xA5A5;
            Run(end, 0x2000, 2, false);
            Assert.Equal(0x1234u, AicaInterface.ReadAicaRegister<uint>(0x2000));
            Assert.Equal(0xA5A5u, *(uint*)(AicaMemory.Registers + 0x2004));
            Run(end, 0, 2, true, true);
            Assert.Equal(0u, *(uint*)(AicaInterface.Ram + end));
            Assert.Equal(0x76543210u, *(uint*)AicaInterface.Ram);

            *(uint*)AicaInterface.Ram = 0x3456;
            *(uint*)(AicaInterface.Ram + 4) = 0xDEADBEEF;
            *(uint*)(AicaMemory.Registers + 0x45C8) = 0xA5A5;
            Run(0, 0x45C4, 2, false);
            Assert.Equal(0x3456u, AicaInterface.ReadAicaRegister<uint>(0x45C4));
            Assert.Equal(0xA5A5u, *(uint*)(AicaMemory.Registers + 0x45C8));
            Run(0, 0x45C4, 2, false, true);
            Assert.Equal(0u, AicaInterface.ReadAicaRegister<uint>(0x45C4));
            Assert.Equal(0xA5A5u, *(uint*)(AicaMemory.Registers + 0x45C8));

            // Illegal self-modification must neither recurse nor enlarge this transfer.
            *(uint*)AicaInterface.Ram = 0x7FFD; // DEXE plus a much larger DLG.
            *(uint*)(AicaMemory.Registers + 0x2890) = 0xA5A5;
            Run(0, 0x288C, 1, false);
            Assert.Equal(0xA5A5u, *(uint*)(AicaMemory.Registers + 0x2890));
        }
        finally
        {
            if (ownsRam)
            {
                AicaInterface.RamRegion.Free();
                platform.AramSize = previousSize;
                platform.AramMask = previousMask;
            }
            else
                ram!.CopyTo(new Span<byte>(AicaInterface.Ram, ram.Length));
            registers.CopyTo(AicaMemory.RegisterBytes);
            HollySystemBus.SB_ISTEXT = external;
            AicaArmMemory.AicaInterrupt = armInterrupt;
        }
    }

    [Fact]
    public unsafe void PhysicalBlockCopiesKeepWordReadsAndContiguousOverlapSemantics()
    {
        var memory = new Sh4AddressSpace();
        void* allocation = NativeMemory.AlignedAlloc(256, 256);
        try
        {
            var bytes = new Span<byte>(allocation, 256);
            memory.MapBlock((nuint)allocation, 0x0C, 0x0C, 255);
            memory.MapBlock((nuint)allocation, 0x0D, 0x0D, 255);
            var reads = new List<(int Size, uint Address)>();
            int handler = memory.RegisterHandler(
                address => { reads.Add((1, address)); return 0xAA; },
                address => { reads.Add((2, address)); return 0xBEEF; },
                address => { reads.Add((4, address)); return 0xCCDDEEFF; }, null, null, null);
            memory.MapHandler(handler, 0x10, 0x10);
            memory.CopyBlockWithoutMmu(0x0C000000, 0x10000000, 2);
            Assert.Equal(new[] { (2, 0x10000000u) }, reads);
            Assert.Equal(new byte[] { 0xEF, 0xBE }, bytes[..2].ToArray());

            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)i;
            memory.CopyBlockWithoutMmu(0x0C000001, 0x0C000000, 5);
            Assert.Equal(new byte[] { 0, 0, 1, 2, 3, 4, 6, 7 }, bytes[..8].ToArray());
            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)i;
            memory.CopyBlockWithoutMmu(0x0C000000, 0x0D000001, 5);
            Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 5, 6, 7 }, bytes[..8].ToArray());
            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)i;
            memory.CopyBlockWithoutMmu(0x0C000010, 0x0D0000FE, 4);
            Assert.Equal(new byte[] { 254, 255, 0, 1 }, bytes.Slice(16, 4).ToArray());
        }
        finally { NativeMemory.AlignedFree(allocation); }
    }

    [Fact]
    public void MmioBoundaryAccessesPreserveHandlerWidthAndSideEffects()
    {
        var memory = new Sh4AddressSpace();
        var accesses = new List<(string Kind, uint Address, uint Value)>();
        int handler = memory.RegisterHandler(
            address => { accesses.Add(("r8", address, 0)); return 0x12; },
            address => { accesses.Add(("r16", address, 0)); return 0x3456; },
            address => { accesses.Add(("r32", address, 0)); return 0x789ABCDE; },
            (address, value) => accesses.Add(("w8", address, value)),
            (address, value) => accesses.Add(("w16", address, value)),
            (address, value) => accesses.Add(("w32", address, value)));
        memory.MapHandler(handler, 0x10, 0x10);
        Assert.Equal((ushort)0x3456, memory.Read16(0x10FFFFFE));
        Assert.Equal(0x789ABCDEu, memory.Read32(0x10FFFFFC));
        // The physical mapping API also keeps one transaction for an unaligned
        // handler access; guest CPU alignment checks are upstream of this API.
        Assert.Equal(0x789ABCDEu, memory.Read32(0x10FFFFFE));
        memory.Write16(0x10FFFFFE, 0x1122);
        memory.Write32(0x10FFFFFC, 0x33445566);
        memory.Write32(0x10FFFFFE, 0x778899AA);
        Assert.Equal(new (string, uint, uint)[]
        {
            ("r16", 0x10FFFFFE, 0), ("r32", 0x10FFFFFC, 0), ("r32", 0x10FFFFFE, 0),
            ("w16", 0x10FFFFFE, 0x1122), ("w32", 0x10FFFFFC, 0x33445566), ("w32", 0x10FFFFFE, 0x778899AA)
        }, accesses);
    }

    [Fact]
    public void GdRomDirectSectorsCompleteBeforeSubchannelNotificationAcrossTrackBoundary()
    {
        object owner = new();
        byte[] destination = new byte[3 * 2352 + 11];
        var addresses = new List<int>();
        var notifications = new List<int>();
        bool Transfer(int fad, Memory<byte> memory, byte pattern, bool success)
        {
            Assert.True(MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)memory, out var segment));
            Assert.Same(destination, segment.Array);
            Assert.Equal(5 + (fad - 150) * 2352, segment.Offset);
            addresses.Add(fad);
            memory.Span[..(success ? memory.Length : 31)].Fill(pattern);
            return success;
        }
        try
        {
            RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomMedia.Mount(owner,
                [new(1, 1, 150, 152, false), new(1, 2, 152, 153, true)],
                (fad, memory) => Transfer(fad, memory, 0xD4, true),
                (fad, memory) => Transfer(fad, memory, 0xA6, true),
                (fad, memory) => Transfer(fad, memory, 0xB5, fad != 151),
                fad =>
                {
                    int start = 5 + (fad - 150) * 2352;
                    byte pattern = fad == 150 ? (byte)0xB5 : fad == 151 ? (byte)0xD4 : (byte)0xA6;
                    int dataLength = fad == 151 ? 2048 : 2352;
                    Assert.All(destination.Skip(start).Take(dataLength), value => Assert.Equal(pattern, value));
                    if (fad == 151)
                        Assert.All(destination.Skip(start + 2048).Take(304), value => Assert.Equal(0, value));
                    notifications.Add(fad);
                    return fad == 151 ? null : Enumerable.Repeat((byte)fad, 96).ToArray();
                });
            Assert.Equal(3u, RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomMedia.ReadSector(destination.AsMemory(5, 3 * 2352), 150, 3, 2352));
            Assert.Equal(new[] { 150, 151, 151, 152 }, addresses);
            Assert.Equal(new[] { 150, 151, 152 }, notifications);
            Assert.All(destination.Take(5).Concat(destination.Skip(5 + 3 * 2352)), value => Assert.Equal(0, value));
            var subchannel = (byte[])typeof(RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomMedia)
                .GetField("Subchannel", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
            Assert.All(subchannel, value => Assert.Equal(152, value));
        }
        finally { RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomMedia.Unmount(owner); }
    }

    [Theory]
    [InlineData(0, 4096)]
    [InlineData(1, 459600)]
    [InlineData(2, 1500000)]
    public unsafe void RenderDoneUsesSh4SchedulerDeadlineAndJitter(int mode, int expected)
    {
        var space = new Sh4AddressSpace();
        var cpu = space.RecompilerContext;
        var scheduler = space.Scheduler;
        var oldSystem = space.Platform.System;
        int oldRenderId = PvrScanGenerator.RenderEndScheduleId;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        cpu.BindNativeAddress((nuint)storage);
        Sh4Context? oldActive = Sh4Context.ExchangeActive(cpu);
        TaContext? first = null, second = null;
        int id = -1;
        try
        {
            space.Platform.System = Sh4PlatformSystem.Dreamcast;
            var calls = new List<(int Cycles, int Jitter, ulong Clock)>();
            id = scheduler.Register(0, (_, cycles, jitter, _) =>
            {
                calls.Add((cycles, jitter, scheduler.Now64()));
                return 0;
            });
            PvrScanGenerator.RenderEndScheduleId = id;
            if (mode != 0)
            {
                first = new TaContext();
                first.Allocate();
                first.Tad.ThdData = first.Tad.ThdRoot + (mode == 1 ? 64 : 20000);
                if (mode == 1)
                {
                    second = new TaContext();
                    second.Allocate();
                    second.Tad.ThdData = second.Tad.ThdRoot + 32;
                    first.NextContext = second;
                }
            }
            ulong start = scheduler.Now64();
            PvrScanGenerator.ScheduleRenderDone(first);
            Assert.Equal(expected, cpu.SchedulerNext);
            cpu.SchedulerNext -= expected - 1;
            scheduler.Tick(expected - 1);
            Assert.Empty(calls);
            cpu.SchedulerNext--;
            scheduler.Tick(1);
            Assert.Empty(calls);
            cpu.SchedulerNext--;
            scheduler.Tick(1);
            Assert.Equal(new[] { (expected, 1, start + (ulong)expected + 1) }, calls);
            Assert.False(scheduler.IsScheduled(id));
        }
        finally
        {
            first?.Dispose();
            second?.Dispose();
            if (id != -1) scheduler.Unregister(id);
            PvrScanGenerator.RenderEndScheduleId = oldRenderId;
            space.Platform.System = oldSystem;
            Sh4Context.ExchangeActive(oldActive);
            cpu.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    private sealed class TaTextureTestBackend(Func<TSP, TCW, int, PvrBaseTextureCacheData?> resolve)
        : PvrRenderBackend
    {
        internal override bool Init() => true;
        internal override void Term() { }
        internal override void Process(TaContext context) => PowerVr2Ta.Parse(context, true);
        internal override bool Render() => true;
        internal override void RenderFramebuffer(in PvrFramebufferInfo info) { }
        internal override PvrBaseTextureCacheData? GetTexture(TSP tsp, TCW tcw, int area = 0) => resolve(tsp, tcw, area);
    }

    [Fact]
    public unsafe void TaRequestsKeepListOrderPaletteChangesAndInheritedStripTextures()
    {
        byte[] registers = (byte[])PvrRegisters.RegisterBytes.Clone();
        uint[] colors16 = PvrTextureConversion.Palette16Ram.ToArray();
        uint[] colors32 = PvrTextureConversion.Palette32Ram.ToArray();
        uint[] hashes16 = PvrTextureConversion.PaletteHash16.ToArray();
        uint[] hashes256 = PvrTextureConversion.PaletteHash256.ToArray();
        bool oldNeedsUpdate = PvrRegisters.PalNeedsUpdate;
        var oldBackend = PvrRenderer.Backend;
        var platform = Sh4DreamcastRuntime.Platform;
        var oldSystem = platform.System;
        uint oldSize = platform.VramSize, oldMask = platform.VramMask, oldClip = PowerVr2Ta.GetTileClip();
        var oldRenderer = PvrConfiguration.RendererType;
        int oldResolution = PvrConfiguration.RenderResolution;
        bool oldSorting = PvrConfiguration.PerStripSorting;
        var context = new TaContext();
        TaTextureTestBackend? backend = null;
        PvrMemory.Vram.Allocate(8 * 1024 * 1024);
        try
        {
            platform.System = Sh4PlatformSystem.Dreamcast;
            platform.VramSize = 8 * 1024 * 1024;
            platform.VramMask = platform.VramSize - 1;
            PvrMemory.Vram.Zero();
            PvrConfiguration.RendererType = PvrRenderType.DirectX11;
            PvrConfiguration.RenderResolution = 480;
            PvrConfiguration.PerStripSorting = false;
            PvrRegisters.REGION_BASE = 0x1000;
            PvrRegisters.FPU_PARAM_CFG = 1u << 21;
            PvrRegisters.PAL_RAM_CTRL = 3;
            PvrRegisters.Write(PvrRegisters.PALETTE_RAM_START_addr, 0xFF000000);
            var first = new DecodedTexture(default, new TCW { PixelFmt = (uint)PixelFormat.PixelPal4 });
            var second = new DecodedTexture(default, new TCW { PixelFmt = (uint)PixelFormat.PixelPal4 });
            var addresses = new List<uint>();
            var colors = new List<uint>();
            backend = new TaTextureTestBackend((tsp, tcw, area) =>
            {
                Assert.Equal(0, area);
                PvrTextureConversion.UpdatePalette();
                addresses.Add(tcw.TexAddr);
                colors.Add(PvrTextureConversion.Palette32Ram[0]);
                if (addresses.Count == 1)
                {
                    PvrRegisters.Write(PvrRegisters.PALETTE_RAM_START_addr, 0xFFFFFFFF);
                    return first;
                }
                return second;
            });
            PvrRenderer.Backend = backend;
            context.Allocate();
            uint* words = (uint*)context.Tad.ThdRoot;
            new Span<uint>(words, 104).Clear();
            int packet = 0;
            for (int list = 0; list < 2; list++)
            {
                uint* header = words + packet++ * 8;
                header[0] = new PCW { ParaType = PowerVr2Ta.ParamType_Polygon_or_Modifier_Volume,
                    ListType = list == 0 ? PowerVr2Ta.ListType_Translucent : PowerVr2Ta.ListType_Opaque,
                    Texture = 1 }.full;
                header[3] = new TCW { TexAddr = list == 0 ? 0x10u : 0x20u,
                    PixelFmt = (uint)PixelFormat.PixelPal4 }.full;
                for (int strip = 0; strip < (list == 0 ? 2 : 1); strip++)
                for (int vertex = 0; vertex < 3; vertex++)
                {
                    uint* data = words + packet++ * 8;
                    data[0] = new PCW { ParaType = PowerVr2Ta.ParamType_Vertex_Parameter,
                        EndOfStrip = vertex == 2 ? 1u : 0u }.full;
                    data[1] = BitConverter.SingleToUInt32Bits(vertex == 1 ? 10f : 0f);
                    data[2] = BitConverter.SingleToUInt32Bits(vertex == 2 ? 10f : 0f);
                    data[3] = BitConverter.SingleToUInt32Bits(1f);
                    data[6] = 0xFFFFFFFF;
                }
                packet++;
            }
            context.Tad.ThdData = context.Tad.ThdRoot + packet * 32;
            PowerVr2Ta.Parse(context, true);
            Assert.Equal(new uint[] { 0x10, 0x20 }, addresses);
            Assert.Equal(new uint[] { 0xFF000000, 0xFFFFFFFF }, colors);
            Assert.Equal(2, context.Rend.GlobalParamTr.Count);
            Assert.All(context.Rend.GlobalParamTr, polygon => Assert.Same(first, polygon.Texture));
            Assert.Same(second, context.Rend.GlobalParamOp[1].Texture);
            Assert.Equal(13, context.Rend.Verts.Count);
        }
        finally
        {
            context.Dispose();
            backend?.Dispose();
            PvrRenderer.Backend = oldBackend;
            PvrMemory.Vram.Free();
            platform.System = oldSystem;
            platform.VramSize = oldSize;
            platform.VramMask = oldMask;
            PvrConfiguration.RendererType = oldRenderer;
            PvrConfiguration.RenderResolution = oldResolution;
            PvrConfiguration.PerStripSorting = oldSorting;
            registers.CopyTo(PvrRegisters.RegisterBytes, 0);
            colors16.CopyTo(PvrTextureConversion.Palette16Ram, 0);
            colors32.CopyTo(PvrTextureConversion.Palette32Ram, 0);
            hashes16.CopyTo(PvrTextureConversion.PaletteHash16, 0);
            hashes256.CopyTo(PvrTextureConversion.PaletteHash256, 0);
            PvrRegisters.PalNeedsUpdate = oldNeedsUpdate;
            PowerVr2Ta.SetTileClip(oldClip);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TaProducerWaitsForRecyclingOrExit(bool cancel)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        FieldInfo Field(string name) => typeof(PowerVr2Ta).GetField(name, flags)!;
        var pool = (List<TaContext>)Field("ContextPool").GetValue(null)!;
        object poolMutex = Field("PoolMutex").GetValue(null)!;
        Assert.Null(PowerVr2Ta.DequeueRender());
        bool oldEnabled = PvrRenderer.IsEnabled(), oldThreaded = PvrConfiguration.ThreadedRendering;
        int oldSkip = PvrConfiguration.SkipFrame, oldAutoSkip = PvrConfiguration.AutoSkipFrame;
        int oldRenderCount = (int)Field("_renderCount").GetValue(null)!;
        bool oldFinished = (bool)Field("_frameFinished").GetValue(null)!;
        object rollback = typeof(PvrRenderer).GetField("VramRollback", flags)!.GetValue(null)!;
        FieldInfo rollbackState = rollback.GetType().GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)!;
        bool oldRollback = (bool)rollbackState.GetValue(rollback)!;
        uint oldFrame = PvrRenderer.FrameCount, oldSkipped = PowerVr2Ta.FrameSkipCount;
        TaContext? first = null, second = null;
        Thread? producer = null;
        bool producerStarted = false;
        Exception? error = null;
        bool? admitted = null;
        using var started = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        try
        {
            PvrRenderer.Enable(true);
            PvrConfiguration.ThreadedRendering = true;
            PvrConfiguration.SkipFrame = 0;
            PvrConfiguration.AutoSkipFrame = 0;
            first = new TaContext();
            first.Allocate();
            second = new TaContext();
            second.Allocate();
            Assert.True(PowerVr2Ta.QueueRender(first));
            producer = new Thread(() =>
            {
                try
                {
                    started.Set();
                    admitted = PowerVr2Ta.QueueRender(second);
                }
                catch (Exception exception) { error = exception; }
                finally { finished.Set(); }
            });
            producer.Start();
            producerStarted = true;
            Assert.True(started.Wait(TimeSpan.FromSeconds(5)));
            Assert.True(SpinWait.SpinUntil(() =>
                (producer.ThreadState & ThreadState.WaitSleepJoin) != 0, TimeSpan.FromSeconds(5)));
            Assert.False(finished.IsSet);
            Assert.Same(first, PowerVr2Ta.DequeueRender());
            PowerVr2Ta.FinishRender(cancel ? null : first);
            Assert.True(finished.Wait(TimeSpan.FromSeconds(5)));
            Assert.True(producer.Join(TimeSpan.FromSeconds(5)));
            Assert.Null(error);
            Assert.Equal(!cancel, admitted);
            Assert.Same(cancel ? first : second, PowerVr2Ta.DequeueRender());
        }
        finally
        {
            PowerVr2Ta.FinishRender(null);
            if (producerStarted)
                Assert.True(producer.Join(TimeSpan.FromSeconds(5)));
            if (PowerVr2Ta.DequeueRender() is { } queued)
                PowerVr2Ta.FinishRender(queued);
            lock (poolMutex)
            {
                if (first is not null) pool.Remove(first);
                if (second is not null) pool.Remove(second);
            }
            first?.Dispose();
            second?.Dispose();
            rollbackState.SetValue(rollback, oldRollback);
            PvrRenderer.Enable(oldEnabled);
            PvrConfiguration.ThreadedRendering = oldThreaded;
            PvrConfiguration.SkipFrame = oldSkip;
            PvrConfiguration.AutoSkipFrame = oldAutoSkip;
            Field("_renderCount").SetValue(null, oldRenderCount);
            Field("_frameFinished").SetValue(null, oldFinished);
            PvrRenderer.FrameCount = oldFrame;
            PowerVr2Ta.FrameSkipCount = oldSkipped;
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public unsafe void TaPhysicalRegionSettingsSurviveAnEmptyIntermediatePass(int geometry)
    {
        var platform = Sh4DreamcastRuntime.Platform;
        var oldSystem = platform.System;
        uint oldSize = platform.VramSize, oldMask = platform.VramMask;
        uint oldRegion = PvrRegisters.REGION_BASE, oldParam = PvrRegisters.FPU_PARAM_CFG;
        uint oldFeed = PvrRegisters.ISP_FEED_CFG, oldClip = PowerVr2Ta.GetTileClip();
        bool oldDirty = PvrRenderer.FramebufferDirty;
        var contexts = new[] { new TaContext(), new TaContext(), new TaContext() };
        int allocated = 0;
        PvrMemory.Vram.Allocate(8 * 1024 * 1024);
        try
        {
            platform.System = Sh4PlatformSystem.Dreamcast;
            platform.VramSize = 8 * 1024 * 1024;
            platform.VramMask = platform.VramSize - 1;
            PvrMemory.Vram.Zero();
            PvrRegisters.REGION_BASE = 0x1000;
            PvrRegisters.FPU_PARAM_CFG = 1u << 21;
            for (int i = 0; i < contexts.Length; i++)
            {
                contexts[i].Allocate();
                allocated++;
                if (i != 0) contexts[i - 1].NextContext = contexts[i];
                uint address = 0x1000u + (uint)i * 24;
                var region = new RegionArrayTile { PreSort = i == 1 ? 1u : 0u,
                    NoZClear = i == 2 ? 1u : 0u, LastRegion = i == 2 ? 1u : 0u };
                PvrMemory.Write32(address, region.full);
                PvrMemory.Write32(address + 8, 0x100u);
                PvrMemory.Write32(address + 16, i == 2 ? 0x100u : 0x200u);
            }
            uint* commands = (uint*)contexts[2].Tad.ThdRoot;
            new Span<uint>(commands, 72).Clear();
            commands[0] = new PCW { ParaType = PowerVr2Ta.ParamType_Polygon_or_Modifier_Volume,
                ListType = PowerVr2Ta.ListType_Opaque }.full;
            for (uint vertex = 0; vertex < 3; vertex++)
            {
                uint* packet = commands + 8 * (vertex + 1);
                packet[0] = new PCW { ParaType = PowerVr2Ta.ParamType_Vertex_Parameter,
                    EndOfStrip = vertex == 2 ? 1u : 0u }.full;
                packet[1] = BitConverter.SingleToUInt32Bits(vertex == 1 ? 10f : 0f);
                packet[2] = BitConverter.SingleToUInt32Bits(vertex == 2 ? 10f : 0f);
                packet[3] = BitConverter.SingleToUInt32Bits(1f);
                packet[6] = 0xFFFFFFFF;
            }
            if (geometry != 0)
            {
                uint* extra = commands + 40;
                extra[0] = new PCW
                {
                    ParaType = geometry == 1 ? PowerVr2Ta.ParamType_Sprite : PowerVr2Ta.ParamType_Polygon_or_Modifier_Volume,
                    ListType = geometry == 1 ? PowerVr2Ta.ListType_Translucent : PowerVr2Ta.ListType_Opaque_Modifier_Volume,
                    Volume = geometry == 2 ? 1u : 0u
                }.full;
                extra[8] = new PCW { ParaType = PowerVr2Ta.ParamType_Vertex_Parameter, EndOfStrip = 1 }.full;
                extra[11] = BitConverter.SingleToUInt32Bits(1f);
                extra[12] = BitConverter.SingleToUInt32Bits(10f);
                extra[14] = BitConverter.SingleToUInt32Bits(1f);
                extra[16] = BitConverter.SingleToUInt32Bits(10f);
                extra[17] = BitConverter.SingleToUInt32Bits(1f);
                if (geometry == 1)
                {
                    extra[18] = BitConverter.SingleToUInt32Bits(10f);
                    extra[19] = BitConverter.SingleToUInt32Bits(10f);
                }
            }
            contexts[2].Tad.ThdData = contexts[2].Tad.ThdRoot + (geometry == 0 ? 160 : 288);
            PowerVr2Ta.Parse(contexts[0], true);
            Assert.Equal(2, contexts[0].Rend.RenderPasses.Count);
            Assert.False(contexts[1].RegionSettings.AutoSort);
            Assert.True(contexts[1].RegionSettings.ZClear);
            Assert.False(contexts[1].RegionSettings.MvOpTrShared);
            RenderPass third = contexts[0].Rend.RenderPasses[1];
            Assert.True(third.AutoSort);
            Assert.False(third.ZClear);
            Assert.True(third.MvOpTrShared);
            Assert.Equal(geometry == 1 ? 11 : 7, contexts[0].Rend.Verts.Count);
            Assert.Equal(3u, contexts[0].Rend.GlobalParamOp[1].Count);
            if (geometry == 1)
            {
                Assert.Single(contexts[0].Rend.GlobalParamTr);
                Assert.Equal(4u, contexts[0].Rend.GlobalParamTr[0].Count);
                TaVertex corner = contexts[0].Rend.Verts[7];
                Assert.Equal(10f, corner.X);
                Assert.Equal(10f, corner.Y);
                Assert.Equal(1f, corner.Z);
            }
            else if (geometry == 2)
            {
                Assert.Single(contexts[0].Rend.GlobalParamMvo);
                Assert.Equal(1u, contexts[0].Rend.GlobalParamMvo[0].Count);
                ModTriangle triangle = Assert.Single(contexts[0].Rend.ModTrig);
                Assert.Equal(10f, triangle.X1);
                Assert.Equal(10f, triangle.Y2);
                Assert.Equal(1f, triangle.Z2);
            }
        }
        finally
        {
            for (int i = 0; i < allocated; i++) contexts[i].Dispose();
            PvrMemory.Vram.Free();
            platform.System = oldSystem;
            platform.VramSize = oldSize;
            platform.VramMask = oldMask;
            PvrRegisters.REGION_BASE = oldRegion;
            PvrRegisters.FPU_PARAM_CFG = oldParam;
            PvrRegisters.ISP_FEED_CFG = oldFeed;
            PvrRenderer.FramebufferDirty = oldDirty;
            PowerVr2Ta.SetTileClip(oldClip);
        }
    }

    public static IEnumerable<object[]> PaletteMipCases =>
        from pal4 in new[] { false, true }
        from vq in new[] { false, true }
        from dimensions in new (uint Width, uint Height)[] { (1, 1), (2, 2), (4, 4), (8, 8), (8, 1024), (1024, 8) }
        select new object[] { pal4, vq, dimensions.Width, dimensions.Height };

    [Theory]
    [MemberData(nameof(PaletteMipCases))]
    public unsafe void PaletteMipTilesMatchMortonOracleAndPreserveSentinels(bool pal4, bool vq,
        uint width, uint height)
    {
        uint[] previous16 = PvrTextureConversion.Palette16Ram.ToArray();
        uint[] previous32 = PvrTextureConversion.Palette32Ram.ToArray();
        uint oldIndex = PvrTextureConversion.PaletteIndex;
        byte* oldCodebook = PvrTextureConversion.VqCodebook;
        try
        {
            for (int i = 0; i < 256; i++)
            {
                PvrTextureConversion.Palette16Ram[i] = (uint)(0x1000 + i);
                PvrTextureConversion.Palette32Ram[i] = 0xFF000000u | (uint)(i * 0x010101);
            }
            PvrTextureConversion.PaletteIndex = 0;
            uint tileWidth = pal4 ? 4u : 2u, tileHeight = 4;
            int length = vq ? (int)((width * height + tileWidth * tileHeight - 1) / (tileWidth * tileHeight))
                : (int)((width * height * (pal4 ? 4u : 8u) + 7) / 8);
            byte[] input = new byte[length], dictionary = new byte[2048];
            for (int i = 0; i < length; i++)
                input[i] = vq ? (i % 2 == 0 ? (byte)0 : (byte)255)
                    : pal4 ? (byte)(((i * 3 + 1) & 15) | (((i * 5 + 10) & 15) << 4)) : (byte)(i * 17 + 3);
            for (int i = 0; i < 8; i++)
            {
                dictionary[i] = pal4 ? (byte)((2 * i) | ((2 * i + 1) << 4)) : (byte)(i * 41 + 1);
                dictionary[255 * 8 + i] = pal4 ? (byte)((15 - 2 * i) | ((14 - 2 * i) << 4))
                    : (byte)(255 - i * 23);
            }
            var oracle = typeof(PvrTextureConversion).GetMethod("TwiddleSlow", BindingFlags.NonPublic | BindingFlags.Static)!
                .CreateDelegate<Func<uint, uint, uint, uint, uint>>();
            var format = PvrTextureConversion.Formats[(int)(pal4 ? PixelFormat.PixelPal4 : PixelFormat.PixelPal8)];
            fixed (byte* bytes = input)
            fixed (byte* book = dictionary)
            {
                PvrTextureConversion.VqCodebook = book;
                VerifyPaletteTile(vq ? format.Vq32! : format.Tw32!, bytes, input, dictionary,
                    pal4, vq, width, height, oracle, i => PvrTextureConversion.Palette32Ram[i], 0xD00DFEEDu);
                VerifyPaletteTile(vq ? format.Vq! : format.Tw!, bytes, input, dictionary,
                    pal4, vq, width, height, oracle, i => (ushort)PvrTextureConversion.Palette16Ram[i], (ushort)0xA55A);
            }
        }
        finally
        {
            previous16.CopyTo(PvrTextureConversion.Palette16Ram, 0);
            previous32.CopyTo(PvrTextureConversion.Palette32Ram, 0);
            PvrTextureConversion.PaletteIndex = oldIndex;
            PvrTextureConversion.VqCodebook = oldCodebook;
        }
    }

    private static unsafe void VerifyPaletteTile<T>(PvrTextureConverter<T> convert, byte* source,
        byte[] input, byte[] dictionary, bool pal4, bool vq, uint width, uint height,
        Func<uint, uint, uint, uint, uint> oracle, Func<int, T> color, T sentinel)
        where T : unmanaged, IEquatable<T>
    {
        int level = Math.Max(1, BitOperations.Log2(width));
        uint stride = 1u << level, offset = 0;
        for (int i = 0; i < level; i++) offset += 1u << (2 * i);
        uint required = offset + (height - 1) * stride + width;
        uint allocationSide = 1, total = 1;
        while (total <= required)
        {
            allocationSide *= 2;
            total = (uint)((4UL * allocationSide * allocationSide - 1) / 3);
        }
        using var buffer = new PvrPixelBuffer<T>();
        buffer.Init(allocationSide, allocationSide, true);
        Span<T> all = new(buffer.Data(), (int)total);
        all.Fill(sentinel);
        T[] expected = new T[total];
        Array.Fill(expected, sentinel);
        buffer.SetMipmap(level);
        convert(buffer, source, width, height);
        uint tileWidth = pal4 ? 4u : 2u, tileHeight = 4;
        var xs = (uint[])typeof(PvrTextureConversion).GetField("DetwiddleX", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var ys = (uint[])typeof(PvrTextureConversion).GetField("DetwiddleY", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        for (uint y = 0; y < height; y++)
        for (uint x = 0; x < width; x++)
        {
            uint morton = oracle(x, y, width, height);
            Assert.Equal(morton, xs[(BitOperations.Log2(height) << 10) + (int)x]
                + ys[(BitOperations.Log2(width) << 10) + (int)y]);
            byte packed;
            uint index;
            if (vq)
            {
                uint tile = oracle(x / tileWidth * tileWidth, y / tileHeight * tileHeight, width, height)
                    / (tileWidth * tileHeight);
                uint within = oracle(x % tileWidth, y % tileHeight, tileWidth, tileHeight);
                packed = dictionary[input[tile] * 8 + (pal4 ? within / 2 : within)];
                index = pal4 ? (uint)(packed >> (int)((within & 1) * 4)) & 15 : packed;
            }
            else
            {
                packed = input[pal4 ? morton / 2 : morton];
                index = pal4 ? (uint)(packed >> (int)((morton & 1) * 4)) & 15 : packed;
            }
            expected[offset + y * stride + x] = color((int)index);
        }
        Assert.True(all.SequenceEqual(expected), $"{typeof(T).Name} {width}x{height}, PAL{(pal4 ? 4 : 8)}, VQ={vq}");
    }

    [Fact]
    public unsafe void MipmapOffsetsUseDestinationPixelsForAllElevenLevels()
    {
        VerifyMipmapOffsets(0xD00DFEEDu, value => (uint)value);
        VerifyMipmapOffsets((ushort)0xA55A, value => (ushort)value);
    }

    private static unsafe void VerifyMipmapOffsets<T>(T sentinel, Func<int, T> value)
        where T : unmanaged, IEquatable<T>
    {
        const uint total = 1398101;
        using var buffer = new PvrPixelBuffer<T>();
        buffer.Init(1024, 1024, true);
        T* first = buffer.Data();
        Span<T> all = new(first, (int)total);
        all.Fill(sentinel);
        T[] expected = new T[total];
        Array.Fill(expected, sentinel);
        uint offset = 0;
        for (int level = 0; level <= 10; level++)
        {
            uint side = 1u << level;
            buffer.SetMipmap(level);
            Assert.Equal((nuint)(first + offset), (nuint)buffer.Data());
            Assert.Equal((nuint)(first + offset + side * side - 1), (nuint)buffer.Data(side - 1, side - 1));
            buffer.Prel(0, 0, value(level + 1));
            buffer.Prel(side - 1, side - 1, value(level + 0x100));
            expected[offset] = value(level + 1);
            expected[offset + side * side - 1] = value(level + 0x100);
            offset += side * side;
        }
        Assert.Equal(total, offset);
        Assert.True(all.SequenceEqual(expected));
        nuint last = (nuint)buffer.Data();
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.SetMipmap(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.SetMipmap(11));
        Assert.Equal(last, (nuint)buffer.Data());
    }

    private sealed unsafe class DecodedTexture(TSP tsp, TCW tcw) : PvrBaseTextureCacheData(tsp, tcw, 0)
    {
        internal uint[] Pixels = [];
        internal override string GetId() => nameof(DecodedTexture);
        internal override bool Force32BitTexture(PvrTextureType type) => true;
        internal override void UploadToGpu(int width, int height, byte* pixels, bool mipmapped,
            bool mipmapsIncluded = false) => Pixels = new ReadOnlySpan<uint>(pixels, width * height).ToArray();
    }

    [Fact]
    public unsafe void PlanarVqProtectsOnlyCompleteDecodedRowsAndRejectsTwiddledWrap()
    {
        if (!OperatingSystem.IsWindows())
            return;
        const uint size = 8 * 1024 * 1024, start = size - 2048 - 24;
        var platform = Sh4DreamcastRuntime.Platform;
        uint oldSize = platform.VramSize, oldMask = platform.VramMask, oldFrame = PvrRenderer.FrameCount;
        uint oldTextControl = PvrRegisters.TEXT_CONTROL;
        int oldUpscale = PvrConfiguration.TextureUpscale;
        bool oldDump = PvrConfiguration.DumpTextures;
        byte* oldCodebook = PvrTextureConversion.VqCodebook;
        DecodedTexture? texture = null, twiddled = null;
        PvrMemory.Vram.Allocate(size);
        try
        {
            platform.VramSize = size;
            platform.VramMask = size - 1;
            PvrRenderer.FrameCount = 7;
            PvrRegisters.TEXT_CONTROL = 2;
            PvrConfiguration.TextureUpscale = 1;
            PvrConfiguration.DumpTextures = false;
            PvrMemory.Vram.Zero();
            new Span<byte>(PvrMemory.VramPointer + start, 8).Fill(0xFF);
            for (int i = 0; i < 24; i++)
                PvrMemory.VramPointer[start + 2048 + i] = (byte)(i & 1);
            var tsp = new TSP { TexU = 3, TexV = 1 };
            var tcw = new TCW { TexAddr = start >> 3, PixelFmt = (uint)PixelFormat.Pixel565,
                ScanOrder = 1, StrideSel = 1, VQ_Comp = 1 };
            texture = new DecodedTexture(tsp, tcw);
            Assert.True(texture.Update());
            Assert.Equal(256u, texture.Size);
            Assert.Equal(start, texture.LockBlock!.Start);
            Assert.Equal(size - 9, texture.LockBlock.End);
            Assert.Equal(64 * 16, texture.Pixels.Length);
            for (int i = 0; i < 64; i++)
                Assert.Equal(i / 4 % 2 == 0 ? uint.MaxValue : 0xFF000000u, texture.Pixels[i]);
            Assert.All(texture.Pixels.Skip(64), pixel => Assert.Equal(0u, pixel));

            PvrTextureCache.PrepareManagedWrite(start, 2);
            *(ushort*)(PvrMemory.VramPointer + start) = 0;
            Assert.Equal(7u, texture.Dirty);
            Assert.Null(texture.LockBlock);
            Assert.True(texture.Update());
            Assert.Equal(0xFF000000u, texture.Pixels[0]);
            PvrTextureCache.PrepareManagedWrite(texture.MipmapStartAddress, 1);
            PvrMemory.VramPointer[texture.MipmapStartAddress] = 1;
            Assert.Equal(7u, texture.Dirty);
            Assert.Null(texture.LockBlock);
            Assert.True(texture.Update());
            Assert.Equal(0xFF000000u, texture.Pixels[1]);

            tcw.ScanOrder = 0;
            twiddled = new DecodedTexture(tsp, tcw);
            Assert.False(twiddled.Update());
            Assert.Null(twiddled.LockBlock);
            Assert.Empty(twiddled.Pixels);
            var lastPage = texture.LockBlock;
            PvrTextureCache.PrepareManagedWrite(0, 8);
            PvrMemory.VramPointer[0] = 1;
            Assert.Equal(0u, texture.Dirty);
            Assert.Same(lastPage, texture.LockBlock);
        }
        finally
        {
            texture?.UnprotectVram();
            twiddled?.UnprotectVram();
            Sh4VirtualMemory.UnlockRegion((nuint)PvrMemory.VramPointer, size);
            PvrMemory.Vram.Free();
            platform.VramSize = oldSize;
            platform.VramMask = oldMask;
            PvrRenderer.FrameCount = oldFrame;
            PvrRegisters.TEXT_CONTROL = oldTextControl;
            PvrConfiguration.TextureUpscale = oldUpscale;
            PvrConfiguration.DumpTextures = oldDump;
            PvrTextureConversion.VqCodebook = oldCodebook;
        }
    }

    [Fact]
    public unsafe void FirstVqMipInvalidatesTextureWhoseLastLevelIsOnAnotherPage()
    {
        if (!OperatingSystem.IsWindows())
            return;
        const uint size = 8 * 1024 * 1024, start = 0x1000;
        var platform = Sh4DreamcastRuntime.Platform;
        uint oldSize = platform.VramSize, oldMask = platform.VramMask, oldFrame = PvrRenderer.FrameCount;
        int oldUpscale = PvrConfiguration.TextureUpscale;
        bool oldDump = PvrConfiguration.DumpTextures, oldMipmaps = PvrConfiguration.UseMipmaps;
        byte* oldCodebook = PvrTextureConversion.VqCodebook;
        DecodedTexture? texture = null;
        PvrMemory.Vram.Allocate(size);
        try
        {
            platform.VramSize = size;
            platform.VramMask = size - 1;
            PvrRenderer.FrameCount = 7;
            PvrConfiguration.TextureUpscale = 1;
            PvrConfiguration.DumpTextures = false;
            PvrConfiguration.UseMipmaps = true;
            PvrMemory.Vram.Zero();
            new Span<byte>(PvrMemory.VramPointer + start + 8, 8).Fill(0xFF);
            uint firstMip = start + PvrTextureCache.VqMipPoint[0];
            PvrMemory.VramPointer[firstMip] = 1;
            texture = new DecodedTexture(new TSP { TexU = 5, TexV = 5 },
                new TCW { TexAddr = start >> 3, PixelFmt = (uint)PixelFormat.Pixel565,
                    VQ_Comp = 1, MipMapped = 1 });
            Assert.NotEqual(firstMip / 4096, texture.MipmapStartAddress / 4096);
            Assert.True(texture.Update());
            Assert.Equal(uint.MaxValue, texture.Pixels[0]);
            Assert.Equal(start, texture.LockBlock!.Start);
            Assert.Equal(texture.MipmapStartAddress + texture.Size - 1, texture.LockBlock.End);
            PvrTextureCache.PrepareManagedWrite(firstMip, 1);
            PvrMemory.VramPointer[firstMip] = 0;
            Assert.Equal(7u, texture.Dirty);
            Assert.Null(texture.LockBlock);
            Assert.True(texture.Update());
            Assert.Equal(0xFF000000u, texture.Pixels[0]);
        }
        finally
        {
            texture?.UnprotectVram();
            Sh4VirtualMemory.UnlockRegion((nuint)PvrMemory.VramPointer, size);
            PvrMemory.Vram.Free();
            platform.VramSize = oldSize;
            platform.VramMask = oldMask;
            PvrRenderer.FrameCount = oldFrame;
            PvrConfiguration.TextureUpscale = oldUpscale;
            PvrConfiguration.DumpTextures = oldDump;
            PvrConfiguration.UseMipmaps = oldMipmaps;
            PvrTextureConversion.VqCodebook = oldCodebook;
        }
    }

    [Theory]
    [InlineData((uint)PixelFormat.PixelPal4, 3u, 4u, 3u)]
    [InlineData((uint)PixelFormat.PixelPal8, 0x13u, 0x20u, 0x1Fu)]
    public unsafe void PaletteHashesInvalidateOnlyTheSelectedPalette(uint format, uint selected,
        uint other, uint alias)
    {
        byte[] registers = (byte[])PvrRegisters.RegisterBytes.Clone();
        uint[] colors16 = PvrTextureConversion.Palette16Ram.ToArray();
        uint[] colors32 = PvrTextureConversion.Palette32Ram.ToArray();
        uint[] hashes16 = PvrTextureConversion.PaletteHash16.ToArray();
        uint[] hashes256 = PvrTextureConversion.PaletteHash256.ToArray();
        bool oldNeedsUpdate = PvrRegisters.PalNeedsUpdate;
        var renderer = PvrRenderer.Backend;
        bool oldRendererUpdate = renderer?.UpdatePalette ?? false;
        try
        {
            new Span<uint>(PvrRegisters.PALETTE_RAM, 1024).Clear();
            PvrRegisters.PAL_RAM_CTRL = 3;
            PvrRegisters.PalNeedsUpdate = true;
            PvrTextureConversion.UpdatePalette();
            uint Hash(uint selector) => format == (uint)PixelFormat.PixelPal4
                ? PvrTextureConversion.PaletteHash16[selector]
                : PvrTextureConversion.PaletteHash256[selector >> 4];
            DecodedTexture Texture(uint selector) => new(default,
                new TCW { PixelFmt = format, PalSelect = selector })
                { Dirty = 0, TextureType = PvrTextureType._8888, PaletteHash = Hash(selector) };
            var dependent = Texture(selected);
            var independent = Texture(other);
            var samePalette = Texture(alias);
            var gpuPalette = Texture(selected);
            gpuPalette.TextureType = PvrTextureType._8;
            Assert.False(dependent.NeedsUpdate());
            Assert.False(independent.NeedsUpdate());
            void Change(uint selector, uint color)
            {
                uint entry = format == (uint)PixelFormat.PixelPal4 ? selector << 4 : (selector >> 4) << 8;
                PvrRegisters.Write(PvrRegisters.PALETTE_RAM_START_addr + entry * 4, color);
                Assert.True(PvrRegisters.PalNeedsUpdate);
                PvrTextureConversion.UpdatePalette();
            }
            Change(selected, 0xFF123456);
            Assert.True(dependent.NeedsUpdate());
            Assert.True(samePalette.NeedsUpdate());
            Assert.False(independent.NeedsUpdate());
            Assert.False(gpuPalette.NeedsUpdate());
            dependent.PaletteHash = Hash(selected);
            samePalette.PaletteHash = Hash(alias);
            Assert.False(dependent.NeedsUpdate());
            Change(other, 0xFFCABABA);
            Assert.True(independent.NeedsUpdate());
            Assert.False(dependent.NeedsUpdate());
            Assert.False(samePalette.NeedsUpdate());
        }
        finally
        {
            registers.CopyTo(PvrRegisters.RegisterBytes, 0);
            colors16.CopyTo(PvrTextureConversion.Palette16Ram, 0);
            colors32.CopyTo(PvrTextureConversion.Palette32Ram, 0);
            hashes16.CopyTo(PvrTextureConversion.PaletteHash16, 0);
            hashes256.CopyTo(PvrTextureConversion.PaletteHash256, 0);
            PvrRegisters.PalNeedsUpdate = oldNeedsUpdate;
            if (renderer is not null) renderer.UpdatePalette = oldRendererUpdate;
        }
    }

    private sealed unsafe class YuvProtectedTexture(uint address)
        : PvrBaseTextureCacheData(default, new TCW { TexAddr = address >> 3 }, 0)
    {
        internal override string GetId() => nameof(YuvProtectedTexture);
        internal override void UploadToGpu(int width, int height, byte* pixels, bool mipmapped,
            bool mipmapsIncluded = false) => throw new InvalidOperationException();
    }

    [Theory]
    [InlineData(0x200u, false, false)]
    [InlineData(0x200u, true, false)]
    [InlineData(0x7FFFE0u, false, false)]
    [InlineData(0x7FFFE0u, true, false)]
    [InlineData(0x7FFFF0u, false, false)]
    [InlineData(0x7FFFF0u, true, false)]
    [InlineData(0x200u, false, true)]
    [InlineData(0x7FFFF0u, true, true)]
    public unsafe void YuvMacroblocksPreserveVramBoundsAndCompletion(uint start, bool sq, bool unsupported)
    {
        if (!OperatingSystem.IsWindows())
            return;
        const uint size = 8 * 1024 * 1024, mask = size - 1, yuvInterrupt = 1u << 6;
        var platform = Sh4DreamcastRuntime.Platform;
        uint oldSize = platform.VramSize, oldMask = platform.VramMask;
        uint oldFrame = PvrRenderer.FrameCount, oldNormal = HollySystemBus.SB_ISTNRM;
        var context = Sh4DreamcastRuntime.Context;
        nuint oldContextAddress = context.NativeAddress;
        uint oldPending = oldContextAddress == 0 ? 0u : context.PendingInterruptMask;
        Sh4ContextData temporaryContext = default;
        byte[] registers = (byte[])PvrRegisters.RegisterBytes.Clone();
        using var snapshot = new MemoryStream();
        using (var writer = new BinaryWriter(snapshot, System.Text.Encoding.UTF8, true))
        {
            PvrMemory.YuvSerialize(writer);
            Sh4DreamcastRuntime.AddressSpace.Interrupts.Serialize(writer);
        }
        YuvProtectedTexture? first = null, last = null;
        PvrMemory.Vram.Allocate(size);
        try
        {
            if (oldContextAddress == 0)
                context.BindNativeAddress((nuint)(&temporaryContext));
            platform.VramSize = size;
            platform.VramMask = mask;
            PvrRenderer.FrameCount = 7;
            HollySystemBus.SB_ISTNRM = 0;
            new Span<byte>(PvrMemory.VramPointer, (int)size).Fill(0xA5);
            byte[] expected = new byte[size];
            Array.Fill(expected, (byte)0xA5);
            first = new YuvProtectedTexture(0) { Dirty = 0 };
            last = new YuvProtectedTexture(size - 128) { Dirty = 0 };
            first.ProtectVram();
            last.ProtectVram();
            Assert.NotNull(first.LockBlock);
            Assert.NotNull(last.LockBlock);
            PvrRegisters.Write(PvrRegisters.TA_YUV_TEX_CTRL_addr,
                new PvrRegisters.TA_YUV_TEX_CTRL_type
                { yuv_u_size = 1, yuv_form = unsupported ? 1u : 0u }.full);
            PvrRegisters.Write(PvrRegisters.TA_YUV_TEX_BASE_addr, start);
            Assert.Equal(start, PvrRegisters.TA_YUV_TEX_BASE);

            byte[] source = new byte[2 * 384];
            for (int block = 0; block < 2; block++)
            {
                for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    source[block * 384 + y * 8 + x] = (byte)(1 + x + y + block * 3);
                    source[block * 384 + 64 + y * 8 + x] = (byte)(0xE0 + x + y + block * 2);
                    for (int quadrant = 0; quadrant < 4; quadrant++)
                        source[block * 384 + 128 + quadrant * 64 + y * 8 + x] =
                            (byte)(0x30 + quadrant * 0x30 + ((x + 2 * y + block * 3) & 15));
                }
            }
            void Submit(int burst, uint count)
            {
                fixed (byte* bytes = source)
                {
                    if (!sq)
                        PvrMemory.TaWrite(0x12800000, (Sh4StoreQueueBuffer*)(bytes + burst * 32), count);
                    else
                    {
                        Sh4StoreQueueBuffer* queues = stackalloc Sh4StoreQueueBuffer[2];
                        for (uint i = 0; i < count; i++)
                        {
                            new ReadOnlySpan<byte>(bytes + (burst + i) * 32, 32)
                                .CopyTo(new Span<byte>(queues, 32));
                            PvrMemory.TaWriteSq(0x12800000, queues);
                        }
                    }
                }
            }
            void CompareVram() => Assert.True(
                new ReadOnlySpan<byte>(PvrMemory.VramPointer, (int)size).SequenceEqual(expected));
            if (unsupported)
            {
                Submit(0, 16);
                CompareVram();
                Assert.Equal(0u, PvrRegisters.TA_YUV_TEX_CNT);
                Assert.Equal(0u, HollySystemBus.SB_ISTNRM & yuvInterrupt);
                Assert.Equal(0u, first.Dirty);
                Assert.Equal(0u, last.Dirty);
                return;
            }
            Submit(0, 11);
            CompareVram();
            Assert.Equal(0u, PvrRegisters.TA_YUV_TEX_CNT);
            Assert.Equal(0u, HollySystemBus.SB_ISTNRM & yuvInterrupt);
            Assert.Equal(0u, first.Dirty);
            Assert.Equal(0u, last.Dirty);
            for (int block = 0; block < 2; block++)
            {
                if (block == 0) Submit(11, 1);
                else Submit(12, 12);
                for (int y = 0; y < 16; y++)
                for (int pair = 0; pair < 8; pair++)
                {
                    int uv = block * 384 + y / 2 * 8 + pair;
                    int luma = block * 384 + 128 + (y / 8 * 2 + pair / 4) * 64
                        + y % 8 * 8 + pair % 4 * 2;
                    uint destination = (start + (uint)(block * 32 + y * 64 + pair * 4)) & mask;
                    expected[destination] = source[uv];
                    expected[(destination + 1) & mask] = source[luma];
                    expected[(destination + 2) & mask] = source[uv + 64];
                    expected[(destination + 3) & mask] = source[luma + 1];
                }
                CompareVram();
                Assert.Equal((uint)block + 1, PvrRegisters.TA_YUV_TEX_CNT);
                Assert.Equal(block == 0 ? 0u : yuvInterrupt, HollySystemBus.SB_ISTNRM & yuvInterrupt);
                Assert.Equal(7u, first.Dirty);
                Assert.Equal(start >= size - 32 ? 7u : 0u, last.Dirty);
            }
        }
        finally
        {
            try
            {
                first?.UnprotectVram();
                last?.UnprotectVram();
                Sh4VirtualMemory.UnlockRegion((nuint)PvrMemory.VramPointer, size);
                PvrMemory.Vram.Free();
                platform.VramSize = oldSize;
                platform.VramMask = oldMask;
                registers.CopyTo(PvrRegisters.RegisterBytes, 0);
                PvrRenderer.FrameCount = oldFrame;
                HollySystemBus.SB_ISTNRM = oldNormal;
                snapshot.Position = 0;
                using var reader = new BinaryReader(snapshot, System.Text.Encoding.UTF8, true);
                PvrMemory.YuvDeserialize(reader);
                Sh4DreamcastRuntime.AddressSpace.Interrupts.Deserialize(reader);
                context.PendingInterruptMask = oldPending;
            }
            finally { context.BindNativeAddress(oldContextAddress); }
        }
    }

    [Theory]
    [InlineData(0u, 0xD579u)]
    [InlineData(1u, 0xAAD9u)]
    [InlineData(2u, 0xBB5Du)]
    [InlineData(3u, 0x5579u)]
    public unsafe void RttValueWritersPreserveClippingStrideAndEveryVramSentinel(uint mode, uint packed)
    {
        const uint size = 8 * 1024 * 1024;
        var platform = Sh4DreamcastRuntime.Platform;
        uint oldSize = platform.VramSize, oldMask = platform.VramMask;
        PvrMemory.Vram.Allocate(size);
        try
        {
            platform.VramSize = size;
            platform.VramMask = size - 1;
            byte[] source = new byte[5 * 4 * 4];
            for (int i = 0; i < source.Length; i += 4)
            {
                source[i] = 203; source[i + 1] = 87; source[i + 2] = 171; source[i + 3] = 169;
            }
            var control = new PvrRegisters.FB_W_CTRL_type
            { fb_packmode = mode, fb_dither = 0, fb_kval = 0x80, fb_alpha_threshold = 170 };
            PvrRect[] clips =
            [
                new(new PvrInt2(-1, -1), new PvrInt2(4, 4)),
                new(new PvrInt2(1, 1), new PvrInt2(6, 6)),
                new(new PvrInt2(1, 1), new PvrInt2(0, 1)),
                new(new PvrInt2(1, 1), new PvrInt2(1, 0))
            ];
            byte[] expected = new byte[size];
            foreach (uint stride in new[] { 0u, 16u })
            foreach (uint offset in new[] { 0u, size - 1, size - 4 })
            foreach (var clip in clips)
            {
                new Span<byte>(PvrMemory.VramPointer, (int)size).Fill(0x5A);
                Array.Fill(expected, (byte)0x5A);
                int lastX = Math.Min(5, clip.Origin.X + clip.Size.X);
                int lastY = Math.Min(4, clip.Origin.Y + clip.Size.Y);
                for (int y = Math.Max(0, clip.Origin.Y); y < lastY; y++)
                for (int x = Math.Max(0, clip.Origin.X); x < lastX; x++)
                {
                    uint destination = (offset + (uint)y * (stride == 0 ? 10 : stride) + (uint)x * 2) & (size - 1);
                    expected[destination] = (byte)packed;
                    expected[(destination + 1) & (size - 1)] = (byte)(packed >> 8);
                }
                fixed (byte* pixels = source)
                    PvrTextureCache.WriteTextureToVram(5, 4, pixels, (ushort*)(PvrMemory.VramPointer + offset),
                        control, stride, clip, 2, 1, 0, 3);
                Assert.True(new ReadOnlySpan<byte>(PvrMemory.VramPointer, (int)size).SequenceEqual(expected));
            }
        }
        finally
        {
            PvrMemory.Vram.Free();
            platform.VramSize = oldSize;
            platform.VramMask = oldMask;
        }
    }

    [Fact]
    public void VulkanDescriptorManagersDiscardReleasedHandlesOnTermination()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        object[] managers = [new PvrVulkanDescriptorSetManager(), new PvrVulkanOitDescriptorSets()];
        foreach (object manager in managers)
        {
            Type type = manager.GetType();
            var terminate = type.GetMethod("Term", flags)!;
            var sets = (Dictionary<PvrVulkanPolySetKey, Vk.DescriptorSet>)
                type.GetField("_perPolyDescSets", flags)!.GetValue(manager)!;
            var frame = type.GetField("_perFrameDescSet", flags)!;
            var colors = (Vk.DescriptorSet[]?)type.GetField("_colorInputDescSets", flags)?.GetValue(manager);
            try
            {
                // Borrowed identities only: no Vulkan resources or DLL calls are created.
                sets[PvrVulkanPolySetKey.Create(false, null, null, null, null)] = new Vk.DescriptorSet(42);
                frame.SetValue(manager, new Vk.DescriptorSet(43));
                if (colors is not null)
                    Array.Fill(colors, new Vk.DescriptorSet(44));
                terminate.Invoke(manager, null);
                Assert.Empty(sets);
                Assert.Equal(0ul, ((Vk.DescriptorSet)frame.GetValue(manager)!).Handle);
                if (colors is not null)
                    Assert.All(colors, color => Assert.Equal(0ul, color.Handle));
                terminate.Invoke(manager, null);
                Assert.Empty(sets);
            }
            finally
            {
                terminate.Invoke(manager, null);
            }
        }
    }

    [Fact]
    public void VulkanPolyDescriptorIdentityUsesEveryBoundResourceValue()
    {
        Vk.DescriptorImageInfo image0 = new(new Vk.Sampler(1), new Vk.ImageView(2), Vk.ImageLayout.ShaderReadOnlyOptimal);
        Vk.DescriptorImageInfo image1 = new(new Vk.Sampler(3), new Vk.ImageView(4), Vk.ImageLayout.ShaderReadOnlyOptimal);
        Vk.DescriptorBufferInfo vertex = new(new Vk.Buffer(5), 256, 128);
        Vk.DescriptorBufferInfo light = new(new Vk.Buffer(6), 512, 64);
        var key = PvrVulkanPolySetKey.Create(false, image0, image1, vertex, light);
        var sets = new Dictionary<PvrVulkanPolySetKey, int> { [key] = 42 };
        GC.Collect(2, GCCollectionMode.Forced, true, true);
        Assert.Equal(42, sets[PvrVulkanPolySetKey.Create(false, image0, image1, vertex, light)]);
        PvrVulkanPolySetKey[] distinct =
        [
            key with { Mask = (byte)(key.Mask ^ 16) },
            key with { Sampler0 = 11 }, key with { View0 = 12 },
            key with { Sampler1 = 13 }, key with { View1 = 14 },
            key with { VertexBuffer = 15 }, key with { VertexOffset = 257 }, key with { VertexRange = 129 },
            key with { LightBuffer = 16 }, key with { LightOffset = 513 }, key with { LightRange = 65 },
            PvrVulkanPolySetKey.Create(false, image0, null, vertex, light),
            PvrVulkanPolySetKey.Create(true, null, null, vertex, null)
        ];
        foreach (var other in distinct)
        {
            Assert.NotEqual(key, other);
            Assert.True(sets.TryAdd(other, 43));
        }
        Assert.Equal(distinct.Length + 1, sets.Count);
        Assert.NotEqual(PvrVulkanPolySetKey.Create(false, null, null, null, null),
            PvrVulkanPolySetKey.Create(false, default(Vk.DescriptorImageInfo), null, null, null));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(511)]
    [InlineData(512)]
    public void AicaPartialAudioResumesAtTheExactStereoSample(int cut)
    {
        var field = typeof(AicaAudioOutput).GetField("_submit", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var previous = (AicaAudioOutput.SubmitSamples?)field.GetValue(null);
        using var original = new MemoryStream();
        using (var writer = new BinaryWriter(original, System.Text.Encoding.UTF8, true))
            AicaAudioOutput.WritePendingSamples(writer);
        var output = new List<short>();
        try
        {
            AicaAudioOutput.Bind(samples => output.AddRange(samples.ToArray()));
            void Emit(int index) => AicaAudioOutput.WriteSample((short)(-index - 1), (short)(index + 1));
            for (int i = 0; i < cut; i++)
                Emit(i);
            using var state = new MemoryStream();
            using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true))
                AicaAudioOutput.WritePendingSamples(writer);
            output.Clear();
            for (int i = cut; i < cut + 1024; i++)
                Emit(i);
            short[] continuous = output.ToArray();
            output.Clear();
            AicaAudioOutput.Reset();
            state.Position = 0;
            using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, true))
                AicaAudioOutput.ReadPendingSamples(reader);
            for (int i = cut; i < cut + 1024; i++)
                Emit(i);
            Assert.Equal(2048, continuous.Length);
            Assert.Equal(continuous, output.ToArray());
            Assert.Contains(continuous, sample => sample != 0);
        }
        finally
        {
            AicaAudioOutput.Bind(previous);
            original.Position = 0;
            using var reader = new BinaryReader(original, System.Text.Encoding.UTF8, true);
            AicaAudioOutput.ReadPendingSamples(reader);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public unsafe void AicaDspMemoryCallsPreserveSamplesAndAddressInputs(int shift)
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64)
            return;
        byte[] registers = AicaMemory.RegisterBytes.ToArray();
        AicaDsp.DspState saved = AicaDsp.State;
        bool enabled = AicaConfiguration.DspEnabled;
        bool native = AicaDsp.UseDynarec;
        var platform = Sh4DreamcastRuntime.Platform;
        uint savedRamSize = platform.AramSize;
        uint savedRamMask = platform.AramMask;
        bool ownsRam = AicaInterface.Ram == null;
        byte[]? ram = ownsRam ? null : new ReadOnlySpan<byte>(AicaInterface.Ram, (int)AicaInterface.RamSize).ToArray();
        bool initialized = false;
        try
        {
            if (ownsRam)
            {
                platform.AramSize = 2 * 1024 * 1024;
                platform.AramMask = platform.AramSize - 1;
                AicaInterface.RamRegion.Allocate(AicaInterface.RamSize);
            }
            AicaDsp.Init();
            initialized = true;
            AicaMemory.RegisterBytes.Clear();
            new Span<byte>(AicaInterface.Ram, (int)AicaInterface.RamSize).Clear();
            AicaDsp.State.RBP = 0x2000;
            AicaDsp.State.MIXS[3] = 0x20000;
            AicaMemory.DspData->COEF[0] = 0x4000;
            AicaMemory.DspData->MADRS[0] = 0x100;
            *(ushort*)(AicaInterface.Ram + 0x2200) = 0x5555;
            uint* program = AicaMemory.DspData->MPRO;
            program[1] = 0xB180;
            program[2] = 2;
            program[5] = 0xB180;
            program[6] = (uint)(0xF082 | (shift << 4)); // MRD + MWT + EWT + ADRL, table.
            program[14] = 0xA002; // Read back the stored sample.
            program[21] = 0x0042; // Delayed input into MEMS[1].
            AicaDsp.DspState before = AicaDsp.State;
            byte[] beforeRegisters = AicaMemory.RegisterBytes.ToArray();
            byte[] beforeRam = new ReadOnlySpan<byte>(AicaInterface.Ram, (int)AicaInterface.RamSize).ToArray();
            AicaMachine.ConfigureDsp(true, false);
            AicaDsp.Step();
            uint[] effects = new ReadOnlySpan<uint>(AicaMemory.DspData->EFREG, 16).ToArray();
            int[] memory = new ReadOnlySpan<int>(((AicaDsp.DspState*)AicaDsp.StateAddress)->MEMS, 32).ToArray();
            int[] mixes = new ReadOnlySpan<int>(((AicaDsp.DspState*)AicaDsp.StateAddress)->MIXS, 16).ToArray();
            byte[] delay = new ReadOnlySpan<byte>(AicaInterface.Ram, (int)AicaInterface.RamSize).ToArray();
            uint count = AicaDsp.State.MDEC_CT;
            Assert.NotEqual(0u, effects[0]);
            Assert.NotEqual(0, memory[1]);
            Assert.NotEqual((ushort)0x5555, *(ushort*)(AicaInterface.Ram + 0x2200));
            AicaDsp.State = before;
            beforeRegisters.CopyTo(AicaMemory.RegisterBytes);
            beforeRam.CopyTo(new Span<byte>(AicaInterface.Ram, beforeRam.Length));
            AicaMachine.ConfigureDsp(true, true);
            AicaDsp.Step();
            Assert.Equal(effects, new ReadOnlySpan<uint>(AicaMemory.DspData->EFREG, 16).ToArray());
            Assert.Equal(memory, new ReadOnlySpan<int>(((AicaDsp.DspState*)AicaDsp.StateAddress)->MEMS, 32).ToArray());
            Assert.Equal(mixes, new ReadOnlySpan<int>(((AicaDsp.DspState*)AicaDsp.StateAddress)->MIXS, 16).ToArray());
            Assert.Equal(delay, new ReadOnlySpan<byte>(AicaInterface.Ram, (int)AicaInterface.RamSize).ToArray());
            Assert.Equal(count, AicaDsp.State.MDEC_CT);
        }
        finally
        {
            if (initialized)
                AicaDsp.Term();
            if (ownsRam)
            {
                AicaInterface.RamRegion.Free();
                platform.AramSize = savedRamSize;
                platform.AramMask = savedRamMask;
            }
            else
                ram!.CopyTo(new Span<byte>(AicaInterface.Ram, ram!.Length));
            registers.CopyTo(AicaMemory.RegisterBytes);
            AicaMachine.ConfigureDsp(enabled, native);
            AicaDsp.State = saved;
        }
    }

    [Fact]
    public unsafe void AicaDspRecompilesTheSecondInterpretedProgram()
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64)
            return;
        byte[] registers = AicaMemory.RegisterBytes.ToArray();
        AicaDsp.DspState saved = AicaDsp.State;
        bool enabled = AicaConfiguration.DspEnabled;
        bool native = AicaDsp.UseDynarec;
        bool initialized = false;
        try
        {
            AicaDsp.Init();
            initialized = true;
            AicaMemory.RegisterBytes.Clear();
            uint* program = AicaMemory.DspData->MPRO;
            AicaMemory.DspData->COEF[0] = 0x4000;
            program[1] = 0xA000;
            program[2] = 2;
            program[6] = 0x1002;
            AicaDsp.State.MEMS[0] = 0x400000;
            AicaMachine.ConfigureDsp(true, true);
            AicaDsp.Step();
            Assert.NotEqual(0u, AicaMemory.DspData->EFREG[0]);

            AicaMachine.ConfigureDsp(true, false);
            program[6] = 0x1712; // P2: doubled previous accumulator to effect 7.
            AicaDsp.WriteProg(0x3418);
            AicaDsp.Step();
            Assert.False(AicaDsp.State.Dirty);
            AicaDsp.DspState before = AicaDsp.State;
            byte[] beforeRegisters = AicaMemory.RegisterBytes.ToArray();
            AicaDsp.Step();
            uint[] expected = new ReadOnlySpan<uint>(AicaMemory.DspData->EFREG, 16).ToArray();
            uint count = AicaDsp.State.MDEC_CT;
            Assert.NotEqual(0u, expected[7]);

            AicaDsp.State = before;
            beforeRegisters.CopyTo(AicaMemory.RegisterBytes);
            AicaMachine.ConfigureDsp(true, true);
            AicaDsp.Step();
            Assert.Equal(expected, new ReadOnlySpan<uint>(AicaMemory.DspData->EFREG, 16).ToArray());
            Assert.Equal(count, AicaDsp.State.MDEC_CT);

            new Span<uint>(program, 128 * 4).Clear();
            AicaDsp.WriteProg(0x3400);
            AicaDsp.Step();
            Assert.True(AicaDsp.State.Stopped);
            Assert.False(AicaDsp.State.Dirty);
        }
        finally
        {
            if (initialized)
                AicaDsp.Term();
            registers.CopyTo(AicaMemory.RegisterBytes);
            AicaMachine.ConfigureDsp(enabled, native);
            AicaDsp.State = saved;
        }
    }

    [Fact]
    public void AicaDspEnteringNativeInvalidatesEvenWhenDisabled()
    {
        bool enabled = AicaConfiguration.DspEnabled;
        bool native = AicaDsp.UseDynarec;
        bool dirty = AicaDsp.State.Dirty;
        try
        {
            AicaMachine.ConfigureDsp(false, false);
            AicaDsp.State.Dirty = false;
            AicaMachine.ConfigureDsp(false, false);
            Assert.False(AicaDsp.State.Dirty);
            AicaMachine.ConfigureDsp(false, true);
            Assert.True(AicaDsp.State.Dirty);
            Assert.False(AicaConfiguration.DspEnabled);
            AicaDsp.State.Dirty = false;
            AicaMachine.ConfigureDsp(true, true);
            Assert.False(AicaDsp.State.Dirty);
            Assert.True(AicaConfiguration.DspEnabled);
            AicaMachine.ConfigureDsp(true, false);
            Assert.False(AicaDsp.State.Dirty);
        }
        finally
        {
            AicaMachine.ConfigureDsp(enabled, native);
            AicaDsp.State.Dirty = dirty;
        }
    }

    [Theory]
    [InlineData(0u, 0u, 1u, false)]
    [InlineData(0u, 0u, 1u, true)]
    [InlineData(62u, 0u, 63u, false)]
    [InlineData(62u, 0u, 63u, true)]
    [InlineData(63u, 0u, 0u, false)]
    [InlineData(63u, 0u, 0u, true)]
    [InlineData(2u, 3u, 0u, false)]
    [InlineData(2u, 3u, 0u, true)]
    [InlineData(4u, 3u, 5u, false)]
    [InlineData(4u, 3u, 5u, true)]
    [InlineData(63u, 3u, 0u, false)]
    [InlineData(63u, 3u, 0u, true)]
    public unsafe void FastTlbSearchAdvancesReplacementCounterOnHitAndMiss(uint counter, uint boundary, uint expected, bool hit)
    {
        var memory = new Sh4AddressSpace();
        var context = memory.RecompilerContext;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            context.Status.MD = true;
            uint control = 0x200u | (counter << 10) | (boundary << 18);
            memory.CacheRegisters.MmuControl = control;
            if (hit)
            {
                context.Mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001174 };
                context.Mmu.SynchronizeUnifiedTlb(0);
                Assert.Equal(control, memory.CacheRegisters.MmuControl); // LDTLB itself does not advance URC.
            }
            Assert.Equal(hit ? Sh4MmuError.None : Sh4MmuError.TlbMiss,
                context.Mmu.LookupFull(0x10004, out _, out _));
            Assert.Equal((control & ~(0x3fu << 10)) | (expected << 10), memory.CacheRegisters.MmuControl);
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Theory]
    [InlineData(848)]
    [InlineData(849)]
    [InlineData(854)]
    [InlineData(855)]
    public void GdRomPioLegacyStatesPreserveUnitsAndDoNotConsumeFollowingFields(int version)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        Type type = typeof(RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomInterface)
            .GetNestedType("PioBuffer", System.Reflection.BindingFlags.NonPublic)!;
        object buffer = Activator.CreateInstance(type, nonPublic: true)!;
        var load = type.GetMethod("Deserialize", flags)!.CreateDelegate<Action<BinaryReader, int>>(buffer);
        var read = type.GetMethod("Read", flags)!.CreateDelegate<Func<ushort>>(buffer);
        using var state = new MemoryStream();
        using var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true);
        uint stored = version < 855 ? 6u : 5u;
        writer.Write(0); // NextState, unchanged enum encoding.
        writer.Write(0u);
        writer.Write(stored);
        int payloadSize = version < 849 ? 65536 : (int)stored;
        byte[] payload = new byte[payloadSize];
        for (int i = 0; i < Math.Min(payload.Length, 12); i++)
            payload[i] = (byte)(i + 1);
        writer.Write(payload);
        if (version >= 855)
            writer.Write((ushort)128);
        writer.Write(0x12345678u);
        writer.Flush();
        state.Position = 0;
        using var reader = new BinaryReader(state, System.Text.Encoding.UTF8, leaveOpen: true);
        load(reader, version);
        Assert.Equal(0x12345678u, reader.ReadUInt32());
        Assert.Equal(state.Length, state.Position);
        Assert.Equal(version < 855 ? 12u : 5u, (uint)type.GetProperty("Size", flags)!.GetValue(buffer)!);
        Assert.Equal(version < 855 ? (ushort)0 : (ushort)128, (ushort)type.GetField("PhaseLimit", flags)!.GetValue(buffer)!);
        Assert.Equal((ushort)0x0201, read());
        Assert.Equal((ushort)0x0403, read());
        Assert.Equal(version < 855 ? (ushort)0x0605 : (ushort)5, read());
        if (version < 855)
            Assert.Equal(version < 849 ? (ushort)0x0807 : (ushort)0, read());
    }

    [Theory]
    [InlineData(0u, true)]
    [InlineData(1u, true)]
    [InlineData(65536u, true)]
    [InlineData(65537u, false)]
    [InlineData(uint.MaxValue, false)]
    public void GdRomPioBufferRejectsOversizeAndStopsAtItsLogicalEnd(uint size, bool accepted)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        Type type = typeof(RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomInterface)
            .GetNestedType("PioBuffer", System.Reflection.BindingFlags.NonPublic)!;
        object buffer = Activator.CreateInstance(type, nonPublic: true)!;
        var reset = type.GetMethod("ResetSize", flags)!.CreateDelegate<Func<uint, bool>>(buffer);
        var read = type.GetMethod("Read", flags)!.CreateDelegate<Func<ushort>>(buffer);
        var write = type.GetMethod("Write", flags)!.CreateDelegate<Action<ushort>>(buffer);
        Assert.Equal(accepted, reset(size));
        Assert.Equal(accepted ? size : 0u, (uint)type.GetProperty("Size", flags)!.GetValue(buffer)!);
        uint words = accepted ? (size + 1) / 2 : 0;
        for (uint i = 0; i < words; i++)
            write(0x1234);
        Assert.True((bool)type.GetProperty("AtEnd", flags)!.GetValue(buffer)!);
        write(0xffff);
        Assert.Equal((ushort)0, read());
        Assert.Equal(words, (uint)type.GetField("_index", flags)!.GetValue(buffer)!);
        Assert.True(reset(1));
        write(0x4321);
        Assert.Equal((ushort)0, read());
        Assert.Equal(1u, (uint)type.GetField("_index", flags)!.GetValue(buffer)!);
    }

    [Theory]
    [InlineData(0, 0, 0, 1176u)]
    [InlineData(1, 1234, -4321, 6u)]
    [InlineData(2, 0, 0, 4u)]
    [InlineData(3, 0, 0, 4u)]
    public void CddaMixerHonorsPlaybackStateWithoutConsumingStoppedAudio(int status, int left, int right, uint index)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        var cdda = typeof(RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomInterface).GetField("_cdda", flags)!;
        var cursor = typeof(AicaSoundGenerator).GetField("_cddaIndex", flags)!;
        var sector = (short[])typeof(AicaSoundGenerator).GetField("CddaSector", flags)!.GetValue(null)!;
        object previousCdda = cdda.GetValue(null)!;
        object previousCursor = cursor.GetValue(null)!;
        short[] previousSector = sector.ToArray();
        try
        {
            cdda.SetValue(null, new RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomInterface.Cdda
            {
                Status = (RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomInterface.CddaStatus)status
            });
            cursor.SetValue(null, 4u);
            sector[4] = 1234;
            sector[5] = -4321;
            AicaSoundGenerator.ReadCddaSample(out int actualLeft, out int actualRight);
            Assert.Equal(left, actualLeft);
            Assert.Equal(right, actualRight);
            Assert.Equal(index, (uint)cursor.GetValue(null)!);
            if (status == 2)
            {
                cdda.SetValue(null, new RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomInterface.Cdda
                { Status = RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomInterface.CddaStatus.Playing });
                AicaSoundGenerator.ReadCddaSample(out actualLeft, out actualRight);
                Assert.Equal(1234, actualLeft);
                Assert.Equal(-4321, actualRight);
            }
            AicaSoundGenerator.InvalidateCddaSector();
            Assert.Equal(1176u, (uint)cursor.GetValue(null)!);
        }
        finally
        {
            cdda.SetValue(null, previousCdda);
            cursor.SetValue(null, previousCursor);
            previousSector.CopyTo(sector, 0);
        }
    }

    [Fact]
    public void SchedulerDefersSlotReuseAndDoesNotRearmCancelledCallbacks()
    {
        WithScheduler((scheduler, context) =>
        {
            var delivered = new List<int>();
            int first = -1, last = -1, replacement = -1;
            first = scheduler.Register(1, (tag, interval, jitter, argument) =>
            {
                delivered.Add(tag);
                scheduler.Unregister(last);
                scheduler.Unregister(first);
                replacement = scheduler.Register(3, (t, i, j, a) => { delivered.Add(t); return 0; });
                Assert.True(replacement > last);
                scheduler.Request(replacement, 100);
                return 200; // Must not resurrect this cancelled registration.
            });
            last = scheduler.Register(2, (t, i, j, a) => { delivered.Add(t); return 0; });
            scheduler.Request(first, 32);
            scheduler.Request(last, 32);
            context.SchedulerNext -= 33;
            scheduler.Tick(33);
            Assert.Equal(new[] { 1 }, delivered);
            Assert.False(scheduler.IsScheduled(first));
            Assert.True(scheduler.IsScheduled(replacement));
            Assert.Equal(first, scheduler.Register(4, (t, i, j, a) => 0));
            context.SchedulerNext -= 101;
            scheduler.Tick(101);
            Assert.Equal(new[] { 1, 3 }, delivered);
        });
    }

    [Fact]
    public void SchedulerKeepsCallbackRequestsAndReturnValueAfterListGrowth()
    {
        WithScheduler((scheduler, context) =>
        {
            int calls = 0;
            int id = -1;
            id = scheduler.Register(1, (tag, interval, jitter, argument) =>
            {
                calls++;
                if (calls == 1)
                {
                    for (int i = 0; i < 64; i++)
                        scheduler.Register(i + 2, (t, c, j, a) => 0);
                    scheduler.Request(id, 50);
                    return 100; // Existing semantics: positive return overrides that request.
                }
                return 0;
            });
            scheduler.Request(id, 32);
            context.SchedulerNext -= 33;
            scheduler.Tick(33);
            Assert.Equal(99, context.SchedulerNext);
            context.SchedulerNext -= 100;
            scheduler.Tick(100);
            Assert.Equal(2, calls);
            Assert.False(scheduler.IsScheduled(id));
        });
    }

    [Fact]
    public void SchedulerPreservesWrappedDeadlineAndPerSlotStateFormat()
    {
        WithScheduler((scheduler, context) =>
        {
            typeof(Sh4Scheduler).GetField("_futureBase",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(scheduler, 1UL << 32);
            context.SchedulerNext = 16; // Now32 = 0xfffffff0, before the 32-bit wrap.
            ulong before = scheduler.Now64();
            var delivered = new List<(int, int, int)>();
            int id = scheduler.Register(7, (tag, interval, jitter, argument) =>
            { delivered.Add((tag, interval, jitter)); return 0; });
            int later = scheduler.Register(8, (tag, interval, jitter, argument) =>
            { delivered.Add((tag, interval, jitter)); return 0; });
            scheduler.Request(id, 32);
            scheduler.Request(later, 64);
            using var state = new MemoryStream();
            using var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true);
            scheduler.Serialize(writer, id);
            writer.Flush();
            Assert.Equal(12, state.Length); // Generations are transient, not a savestate format change.
            scheduler.Request(id, -1);
            state.Position = 0;
            using var reader = new BinaryReader(state, System.Text.Encoding.UTF8, leaveOpen: true);
            scheduler.Deserialize(reader, id);
            scheduler.RecomputeNext();
            context.SchedulerNext -= 42;
            scheduler.Tick(42);
            Assert.Equal(new[] { (7, 32, 10) }, delivered);
            Assert.Equal(before + 42, scheduler.Now64());
            context.SchedulerNext -= 23;
            scheduler.Tick(23);
            Assert.Equal(new[] { (7, 32, 10), (8, 64, 1) }, delivered);
            Assert.Equal(before + 65, scheduler.Now64());
        });
    }

    private static unsafe void WithScheduler(Action<Sh4Scheduler, Sh4Context> verify)
    {
        var context = new Sh4AddressSpace().RecompilerContext;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            verify(new Sh4Scheduler(context), context);
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    public static IEnumerable<object[]> AicaTimerDivisors =>
        from timer in Enumerable.Range(0, 3)
        from divisor in Enumerable.Range(0, 8)
        select new object[] { timer, divisor };

    [Theory]
    [MemberData(nameof(AicaTimerDivisors))]
    public unsafe void AicaTimerOverflowsOnTheExactDividedSample(int timerIndex, int divisor)
    {
        byte[] previous = AicaMemory.RegisterBytes.ToArray();
        try
        {
            AicaMemory.SCIPD->Full = 0;
            AicaMemory.MCIPD->Full = 0;
            uint address = 0x2890u + (uint)timerIndex * 4;
            *(uint*)(AicaMemory.Registers + address) = 0xFFu | ((uint)divisor << 8);
            var timer = new AicaTimer();
            timer.Init(AicaMemory.Registers, (uint)timerIndex);
            int samples = 1 << divisor;
            for (int sample = 1; sample < samples; sample++)
            {
                timer.StepTimer(1);
                Assert.Equal(0u, AicaMemory.SCIPD->Full);
                Assert.Equal(0u, AicaMemory.MCIPD->Full);
                Assert.Equal(0xFF, AicaMemory.Registers[address]);
            }
            timer.StepTimer(1);
            Assert.Equal(0, AicaMemory.Registers[address]);
            uint expected = 1u << (6 + timerIndex);
            Assert.Equal(expected, AicaMemory.SCIPD->Full);
            Assert.Equal(expected, AicaMemory.MCIPD->Full);
            Assert.Equal((uint)samples, timer.MStep);
            Assert.Equal(samples, timer.CStep);
        }
        finally
        {
            previous.AsSpan().CopyTo(AicaMemory.RegisterBytes);
        }
    }

    private delegate bool FastSingleArithmetic(Sh4Context context, uint opcode, uint left, uint right, out uint result);
    private delegate bool FastDoubleArithmetic(Sh4Context context, uint opcode, ulong left, ulong right, out ulong result);

    [Fact]
    public unsafe void FastFpuSignedZerosAndRejectedInputsPreserveArchitecturalState()
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var single = typeof(Sh4Interpreter).GetMethod("TryFastSingleArithmetic", flags)!.CreateDelegate<FastSingleArithmetic>();
        var wide = typeof(Sh4Interpreter).GetMethod("TryFastDoubleArithmetic", flags)!.CreateDelegate<FastDoubleArithmetic>();
        var context = new Sh4AddressSpace().RecompilerContext;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            // Expected sign bits for +/+ , +/- , -/+ , -/- under nearest rounding.
            uint[][] expected = [[0, 0, 0, 1], [0, 0, 1, 0], [0, 1, 1, 0]];
            for (uint operation = 0; operation < 3; operation++)
            for (int combination = 0; combination < 4; combination++)
            {
                uint left = (uint)(combination >> 1) << 31;
                uint right = (uint)(combination & 1) << 31;
                context.Fpscr.Full = 0;
                Assert.True(single(context, operation, left, right, out uint result));
                Assert.Equal(expected[operation][combination] << 31, result);
                Assert.Equal(0u, context.Fpscr.Full);
                context.Fpscr.Full = 0x80000;
                Assert.True(wide(context, operation, (ulong)left << 32, (ulong)right << 32, out ulong wideResult));
                Assert.Equal((ulong)expected[operation][combination] << 63, wideResult);
                Assert.Equal(0x80000u, context.Fpscr.Full);
            }
            foreach (uint value in new uint[] { 1, 0x80000001, 0x7F800000, 0xFF800000, 0x7FBFFFFF, 0x7FC00000, 0xFFBFFFFF, 0xFFC00000 })
            for (uint operation = 0; operation < 4; operation++)
            {
                context.Fpscr.Full = 0x3F07C;
                Assert.False(single(context, operation, value, 0x3F800000, out _));
                Assert.Equal(0x3F07Cu, context.Fpscr.Full);
                Assert.False(single(context, operation, 0x3F800000, value, out _));
                Assert.Equal(0x3F07Cu, context.Fpscr.Full);
            }
            foreach (ulong value in new ulong[] { 1, 0x8000000000000001, 0x7FF0000000000000, 0xFFF0000000000000, 0x7FF7FFFFFFFFFFFF, 0x7FF8000000000000, 0xFFF7FFFFFFFFFFFF, 0xFFF8000000000000 })
            for (uint operation = 0; operation < 4; operation++)
            {
                context.Fpscr.Full = 0xBF07C;
                Assert.False(wide(context, operation, value, 0x3FF0000000000000, out _));
                Assert.Equal(0xBF07Cu, context.Fpscr.Full);
                Assert.False(wide(context, operation, 0x3FF0000000000000, value, out _));
                Assert.Equal(0xBF07Cu, context.Fpscr.Full);
            }
            foreach (uint rounding in new uint[] { 1, 2, 3 })
            for (uint operation = 0; operation < 4; operation++)
            {
                context.Fpscr.Full = rounding;
                Assert.False(single(context, operation, 0x3F800000, 0x3F800000, out _));
                Assert.Equal(rounding, context.Fpscr.Full);
                context.Fpscr.Full = rounding | 0x80000;
                Assert.False(wide(context, operation, 0x3FF0000000000000, 0x3FF0000000000000, out _));
                Assert.Equal(rounding | 0x80000, context.Fpscr.Full);
            }
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public unsafe void VectorInnerProductClassifiesGuestNanAndVectorCauses()
    {
        var context = new Sh4AddressSpace().RecompilerContext;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            Sh4Context.SetDefaultRoundingMode();
            foreach (var (a, b, mode, expected, causes) in new (uint, uint, uint, uint, Sh4FpuCause)[]
            {
                (0x3f800000, 0x3f800000, 0, 0x3f800000, Sh4FpuCause.Inexact),
                (0, 0x3f800000, 0, 0, Sh4FpuCause.Inexact | Sh4FpuCause.Underflow),
                (0x7fbfffff, 0x3f800000, 0, 0x7fbfffff, Sh4FpuCause.None),
                (0x7fc00000, 0x3f800000, 0, 0x7fbfffff, Sh4FpuCause.Invalid),
                (0, 0x7f800000, 0, 0x7fbfffff, Sh4FpuCause.Invalid),
                (0x7f800000, 0x3f800000, 0, 0x7f800000, Sh4FpuCause.None),
                (0x7f7fffff, 0x7f7fffff, 0, 0x7f800000, Sh4FpuCause.Inexact | Sh4FpuCause.Overflow),
                (1, 0x3f800000, 0, 1, Sh4FpuCause.Inexact | Sh4FpuCause.Underflow),
                (1, 0x3f800000, 0x40000, 0, Sh4FpuCause.Inexact | Sh4FpuCause.Underflow)
            })
            {
                context.Fpscr.Full = mode;
                float[] left = [BitConverter.UInt32BitsToSingle(a), 0, 0, 0];
                float[] right = [BitConverter.UInt32BitsToSingle(b), 1, 1, 1];
                Assert.Equal(expected, Sh4Interpreter.CalculateInnerProduct(context, left, right, 1, out var actualCauses));
                Assert.Equal(causes, actualCauses);
                Assert.Equal(mode, context.Fpscr.Full); // Classification must not publish partial results.
            }
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public unsafe void FusedSingleArithmeticKeepsTheProductUntilFinalRounding()
    {
        var fused = typeof(Sh4Interpreter).GetMethod("FusedMultiplyAddBits",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!
            .CreateDelegate<Func<Sh4Context, uint, uint, uint, uint>>();
        var context = new Sh4AddressSpace().RecompilerContext;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            Sh4Context.SetDefaultRoundingMode();
            uint[] values = [0, 0x80000000, 0x3f800000, 0x3f800001, 0x3f7fffff,
                0xbf800000, 0x7f7fffff, 0xff7fffff, 0x00800000, 0x00800001,
                0x33800000, 0xb3800000, 0x40000000, 0x80800000];
            foreach (uint left in values)
            foreach (uint right in values)
            foreach (uint addend in values)
                Check(left, right, addend);
            var random = new Random(0x4f4d4143);
            for (int i = 0; i < 10000; i++)
                Check(Normal(), Normal(), Normal());

            uint Normal() => ((uint)random.Next(2) << 31) | ((uint)random.Next(1, 255) << 23)
                | (uint)random.Next(0x800000);

            void Check(uint left, uint right, uint addend)
            {
                context.Fpscr.Full = 0;
                uint actual = fused(context, left, right, addend);
                uint expected = BitConverter.SingleToUInt32Bits(MathF.FusedMultiplyAdd(
                    BitConverter.UInt32BitsToSingle(left), BitConverter.UInt32BitsToSingle(right),
                    BitConverter.UInt32BitsToSingle(addend)));
                Assert.True(expected == actual,
                    $"FMAC {left:x8} * {right:x8} + {addend:x8}: {actual:x8}, expected {expected:x8}");
            }
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public unsafe void FastDoubleFpuArithmeticMatchesTheExactReferenceAndFpscr()
    {
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        var fast = typeof(Sh4Interpreter).GetMethod("TryFastDoubleArithmetic", flags)!
            .CreateDelegate<FastDoubleArithmetic>();
        var add = typeof(Sh4Interpreter).GetMethod("AddFloatingBits", flags)!
            .CreateDelegate<Func<Sh4Context, ulong, ulong, int, int, bool, ulong>>();
        var multiply = typeof(Sh4Interpreter).GetMethod("MultiplyFloatingBits", flags)!
            .CreateDelegate<Func<Sh4Context, ulong, ulong, int, int, ulong>>();
        var divide = typeof(Sh4Interpreter).GetMethod("DivideNormal", flags)!
            .CreateDelegate<Func<Sh4Context, ulong, ulong, int, int, ulong>>();
        var context = new Sh4AddressSpace().RecompilerContext;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        ulong[] values = [0, 0x8000000000000000, 0x3FF0000000000000, 0x3FF0000000000001,
            0x3FEFFFFFFFFFFFFF, 0x4000000000000000, 0x3FD5555555555555, 0xBFF0000000000000,
            0x7FEFFFFFFFFFFFFF, 0xFFEFFFFFFFFFFFFF, 0x0010000000000000, 0x0010000000000001,
            0x001FFFFFFFFFFFFF, 1, 0x7FF0000000000000, 0x7FF8000000000001, 0x3CA0000000000000];
        int[] accepted = new int[4];
        try
        {
            foreach (ulong left in values)
            foreach (ulong right in values)
            foreach (uint status in new uint[] { 0x80000, 0xBF07C })
            for (uint operation = 0; operation < 4; operation++)
            {
                context.Fpscr.Full = status;
                if (!fast(context, operation, left, right, out ulong result))
                    continue;
                uint actualFpscr = context.Fpscr.Full;
                context.Fpscr.Full = status;
                ulong expected = operation switch
                {
                    0 or 1 => add(context, left, right, 52, 1023, operation == 1),
                    2 => multiply(context, left, right, 52, 1023),
                    _ when (left & 0x7FFFFFFFFFFFFFFF) == 0 => (left ^ right) & 0x8000000000000000,
                    _ => divide(context, left, right, 52, 1023)
                };
                if (operation == 3 && (left & 0x7FFFFFFFFFFFFFFF) == 0)
                    context.Fpscr.PublishCauses(Sh4FpuCause.None);
                Assert.Equal(expected, result);
                Assert.Equal(context.Fpscr.Full, actualFpscr);
                accepted[operation]++;
            }
            Assert.All(accepted, count => Assert.True(count > 0));
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public unsafe void FastSingleFpuArithmeticMatchesTheExactReferenceAndFpscr()
    {
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        var fast = typeof(Sh4Interpreter).GetMethod("TryFastSingleArithmetic", flags)!
            .CreateDelegate<FastSingleArithmetic>();
        var add = typeof(Sh4Interpreter).GetMethod("AddFloatingBits", flags)!
            .CreateDelegate<Func<Sh4Context, ulong, ulong, int, int, bool, ulong>>();
        var multiply = typeof(Sh4Interpreter).GetMethod("MultiplyFloatingBits", flags)!
            .CreateDelegate<Func<Sh4Context, ulong, ulong, int, int, ulong>>();
        var divide = typeof(Sh4Interpreter).GetMethod("DivideNormal", flags)!
            .CreateDelegate<Func<Sh4Context, ulong, ulong, int, int, ulong>>();
        var context = new Sh4AddressSpace().RecompilerContext;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        uint[] values = [0, 0x80000000, 0x3F800000, 0x3F800001, 0x3F7FFFFF, 0x40000000,
            0x3EAAAAAB, 0xBF800000, 0x7F7FFFFF, 0xFF7FFFFF, 0x00800000, 0x00800001,
            0x00FFFFFF, 0x00000001, 0x7F800000, 0x7FC00001, 0x33800000, 0x33000000];
        int[] accepted = new int[4];
        try
        {
            foreach (uint left in values)
            foreach (uint right in values)
            foreach (uint status in new uint[] { 0, 0x3F07C })
            for (uint operation = 0; operation < 4; operation++)
            {
                context.Fpscr.Full = status;
                if (!fast(context, operation, left, right, out uint result))
                    continue;
                uint actualFpscr = context.Fpscr.Full;
                context.Fpscr.Full = status;
                ulong expected = operation switch
                {
                    0 or 1 => add(context, left, right, 23, 127, operation == 1),
                    2 => multiply(context, left, right, 23, 127),
                    _ when (left & 0x7FFFFFFF) == 0 => (left ^ right) & 0x80000000,
                    _ => divide(context, left, right, 23, 127)
                };
                if (operation == 3 && (left & 0x7FFFFFFF) == 0)
                    context.Fpscr.PublishCauses(Sh4FpuCause.None);
                Assert.Equal((uint)expected, result);
                Assert.Equal(context.Fpscr.Full, actualFpscr);
                accepted[operation]++;
            }
            Assert.All(accepted, count => Assert.True(count > 0));
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public void FastTlbFlushInvalidatesHardwareEntriesBeforeDirectLookup()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001174 };
        mmu.InstructionTlb[0] = mmu.UnifiedTlb[0];
        mmu.FlushTable();
        Assert.False(mmu.UnifiedTlb[0].Valid);
        Assert.False(mmu.InstructionTlb[0].Valid);
        Assert.True(mmu.UnifiedTlb[0].Dirty);
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        Assert.Equal(-1, find(0x10000));
    }

    [Fact]
    public void FastTlbRestoreRebuildsHardwareSlotsWithoutEnablingTheMmu()
    {
        var memory = new Sh4AddressSpace();
        var mmu = memory.RecompilerContext.Mmu;
        memory.CacheRegisters.MmuControl = 1;
        Assert.False(mmu.Enabled);
        mmu.UnifiedTlb[17] = new Sh4TlbEntry { Address = 0x00400000, Data = 0x0C001174 };
        using var state = new MemoryStream();
        using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Serialize(writer);
        state.Position = 0;
        using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Deserialize(reader, 857);
        Assert.False(mmu.Enabled);
        Assert.Equal(1u, memory.CacheRegisters.MmuControl);
        Assert.Equal(state.Length, state.Position);
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        Assert.Equal(17, find(0x00400004));
    }

    [Fact]
    public void FastTlbDuplicateHardwareTranslationsRetainTheirPhysicalSlots()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        mmu.UnifiedTlb[7] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001174 };
        mmu.UnifiedTlb[23] = mmu.UnifiedTlb[7];
        synchronize(7);
        synchronize(23);
        var overlaps = typeof(Sh4Mmu).GetField("_checkUnifiedOverlaps", flags)!;
        Assert.True((bool)overlaps.GetValue(mmu)!);
        Assert.Equal(7, find(0x10004));
        Assert.Equal(Sh4MmuError.TlbMultiHit, mmu.LookupFull(0x10004, out _, out _));
        mmu.UnifiedTlb[7].Data &= ~0x100u;
        synchronize(7);
        Assert.False((bool)overlaps.GetValue(mmu)!);
        Assert.Equal(23, find(0x10004));
        Assert.Equal(Sh4MmuError.None, mmu.LookupFull(0x10004, out _, out uint address));
        Assert.Equal(0x0C001004u, address);
        Assert.Empty((Array)typeof(Sh4Mmu).GetField("_fullTable", flags)!.GetValue(mmu)!);
    }

    [Fact]
    public unsafe void FastTlbWindowsCeFallbackChargesCyclesThenYieldsToHardware()
    {
        var memory = new Sh4AddressSpace();
        var context = memory.RecompilerContext;
        var mmu = context.Mmu;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            context.Status.MD = true;
            context.CycleCounter = 1000;
            memory.CacheRegisters.MmuControl = 1;
            Assert.Equal(Sh4MmuError.None, mmu.TranslateStoreQueue(0xE0000000,
                Sh4MmuAccess.DataWrite, out uint fallback));
            Assert.Equal(0x0E000000u, fallback);
            Assert.Equal(836, context.CycleCounter);
            mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0xE0000000, Data = 0x0C001174 };
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!.Invoke(mmu, [1]);
            Assert.Equal(Sh4MmuError.None, mmu.TranslateStoreQueue(0xE0000000,
                Sh4MmuAccess.DataWrite, out uint hardware));
            Assert.Equal(0x0C001000u, hardware);
            Assert.Equal(836, context.CycleCounter);
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public void FastTlbRestoredHardwareMappingOverridesWindowsCeTranslation()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var origins = (bool[])typeof(Sh4Mmu).GetField("_windowsCeUnified", flags)!.GetValue(mmu)!;
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001174 };
        mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C002174 };
        origins[1] = true;
        using var state = new MemoryStream();
        using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Serialize(writer);
        state.Position = 0;
        using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Deserialize(reader, 857);
        Assert.Equal(65536, ((Array)typeof(Sh4Mmu).GetField("_fullTable", flags)!.GetValue(mmu)!).Length);
        Assert.Equal(4096, ((Array)typeof(Sh4Mmu).GetField("_entryBuckets", flags)!.GetValue(mmu)!).Length);
        Assert.Equal(Sh4MmuError.None, mmu.TranslateInstruction(0x10004, out uint instruction));
        Assert.Equal(0x0C001004u, instruction);
        Assert.Equal(Sh4MmuError.None, mmu.TranslateData(0x10004, false, out uint data));
        Assert.Equal(instruction, data);
        Assert.Equal(Sh4MmuError.None, mmu.TranslateData(0x10004, true, out _));
    }

    [Theory]
    [InlineData(856, false)]
    [InlineData(857, true)]
    public void FastTlbRestoresWindowsCeProvenanceWithVersionedLayout(int version, bool expected)
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var origins = (bool[])typeof(Sh4Mmu).GetField("_windowsCeUnified", flags)!.GetValue(mmu)!;
        origins[0] = true;
        origins[63] = true;
        using var state = new MemoryStream();
        using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Serialize(writer);
        if (version < 857)
            state.SetLength(state.Length - sizeof(ulong));
        Array.Clear(origins);
        state.Position = 0;
        using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Deserialize(reader, version);
        Assert.Equal(state.Length, state.Position);
        Assert.Equal(expected, origins[0]);
        Assert.Equal(expected, origins[63]);
        Assert.All(origins[1..63], origin => Assert.False(origin));
    }

    [Fact]
    public void FastTlbMissWithoutRamReturnsGuestMiss()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        Assert.Equal(Sh4MmuError.TlbMiss, mmu.LookupFull(0x10000, out _, out _));
        var read = typeof(Sh4Mmu).GetMethod("ReadWindowsCeRam32",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .CreateDelegate<Func<uint, uint>>(mmu);
        Assert.Equal(0u, read(0x0cffffff));
    }

    [Theory]
    [InlineData(0xE0000001u, 1u, false, 3u, true, (int)Sh4MmuError.BadAddress)]
    [InlineData(0xE0000000u, 0x201u, false, 3u, true, (int)Sh4MmuError.BadAddress)]
    [InlineData(0xE0000000u, 1u, true, 2u, true, (int)Sh4MmuError.Protected)]
    [InlineData(0xE0000000u, 1u, true, 3u, false, (int)Sh4MmuError.FirstWrite)]
    [InlineData(0xE0000000u, 1u, true, 3u, true, (int)Sh4MmuError.None)]
    public unsafe void FastTlbStoreQueueChecksAlignmentSqmdAndWriteRights(
        uint address, uint control, bool supervisor, uint protection, bool dirty, int expected)
    {
        var memory = new Sh4AddressSpace();
        var context = memory.RecompilerContext;
        var mmu = context.Mmu;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            context.Status.MD = supervisor;
            memory.CacheRegisters.MmuControl = control;
            mmu.UnifiedTlb[0] = new Sh4TlbEntry
            {
                Address = 0xE0000000,
                Data = 0x0C001110u | (protection << 5) | (dirty ? 4u : 0u)
            };
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!.Invoke(mmu, [0]);
            Assert.Equal((Sh4MmuError)expected,
                mmu.TranslateStoreQueue(address, Sh4MmuAccess.DataWrite, out _));
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public unsafe void FastTlbRecentSupervisorPageBecomesProtectedInUserMode()
    {
        var memory = new Sh4AddressSpace();
        var context = memory.RecompilerContext;
        var mmu = context.Mmu;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            context.Status.MD = true;
            mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001134 };
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!.Invoke(mmu, [0]);
            Assert.Equal(Sh4MmuError.None, mmu.TranslateInstruction(0x10004, out _));
            Assert.Equal(Sh4MmuError.None, mmu.TranslateData(0x10004, false, out _));
            context.Status.MD = false;
            Assert.Equal(Sh4MmuError.Protected, mmu.TranslateInstruction(0x10004, out _));
            Assert.Equal(Sh4MmuError.Protected, mmu.TranslateData(0x10004, false, out _));
            Assert.Equal(Sh4MmuError.Protected, mmu.TranslateData(0x10004, true, out _));
            Assert.Equal(Sh4MmuError.BadAddress, mmu.TranslateData(0xC0010004, false, out _));
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public void FastTlbAsidFlushIncludesTranslationsAboveThirtyTwoMiB()
    {
        var memory = new Sh4AddressSpace();
        var mmu = memory.RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var pages = (uint[])typeof(Sh4Mmu).GetField("_addressLookupTable", flags)!.GetValue(mmu)!;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var lookup = typeof(Sh4Mmu).GetMethod("LookupForDynarec", flags)!;
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x08000000, Data = 0x0C001174 };
        mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0x7BFFF000, Data = 0x0C002174 };
        synchronize(0);
        synchronize(1);
        Assert.Equal(0x0C001000L, (long)lookup.Invoke(mmu, [0x08000000u, 0u, 0u, true])!);
        Assert.Equal(0x0C002000L, (long)lookup.Invoke(mmu, [0x7BFFF000u, 0u, 0u, true])!);
        // The last 64 MiB use direct operand-cache addressing, not a UTLB mapping.
        Assert.Equal(0x7FFFF000L, (long)lookup.Invoke(mmu, [0x7FFFF000u, 0u, 0u, true])!);
        Assert.Equal(0x0C001000L, (long)lookup.Invoke(mmu, [0x08000000u, 0u, 0u, true])!);
        Assert.Equal(3, (int)typeof(Sh4Mmu).GetField("_publishedNativeGroupCount", flags)!.GetValue(mmu)!);
        pages[0x80000000u >> 12] = 0x80000000;
        var writePteh = memory.CacheRegisters.GetType().GetMethod("WritePageTableEntryHigh", flags)!
            .CreateDelegate<Action<uint, uint>>(memory.CacheRegisters);
        writePteh(0xFF000000, 0x00400000);
        Assert.Equal(0x0C001000u, pages[0x08000000 >> 12]);
        Assert.Equal(0x0C002000u, pages[0x7bfff000 >> 12]);
        Assert.Equal(0x7FFFF000u, pages[0x7ffff000 >> 12]);
        writePteh(0xFF000000, 0x00400001);
        Assert.Equal(0u, pages[0x08000000 >> 12]);
        Assert.Equal(0u, pages[0x7ffff000 >> 12]);
        Assert.Equal(0u, pages[0x7bfff000 >> 12]);
        Assert.Equal(0x80000000u, pages[0x80000000u >> 12]);
        Assert.Equal(0, (int)typeof(Sh4Mmu).GetField("_publishedNativeGroupCount", flags)!.GetValue(mmu)!);
    }

    [Fact]
    public void FastTlbOverlapRejectsRecentFetchReadAndWrite()
    {
        var memory = new Sh4AddressSpace();
        var mmu = memory.RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001174 };
        synchronize(0);
        Assert.Equal(Sh4MmuError.None, mmu.TranslateInstruction(0x10004, out _));
        mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C002174 };
        synchronize(1);
        Assert.Equal(Sh4MmuError.TlbMultiHit, mmu.TranslateInstruction(0x10004, out _));
        Assert.Equal(Sh4MmuError.TlbMultiHit, mmu.TranslateData(0x10004, false, out _));
        Assert.Equal(Sh4MmuError.TlbMultiHit, mmu.TranslateData(0x10004, true, out _));
        mmu.UnifiedTlb[1].Data &= ~0x100u;
        synchronize(1);
        Assert.Equal(Sh4MmuError.None, mmu.TranslateInstruction(0x10004, out uint instruction));
        Assert.Equal(0x0C001004u, instruction);
        Assert.Equal(Sh4MmuError.None, mmu.TranslateData(0x10004, false, out _));
        Assert.Equal(Sh4MmuError.None, mmu.TranslateData(0x10004, true, out _));
    }

    [Theory]
    [InlineData(2u, false, (int)Sh4MmuError.Protected)]
    [InlineData(3u, false, (int)Sh4MmuError.FirstWrite)]
    [InlineData(3u, true, (int)Sh4MmuError.None)]
    public void FastTlbWritesRespectProtectionAndDirty(uint protection, bool dirty, int expected)
    {
        var memory = new Sh4AddressSpace();
        var mmu = memory.RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        mmu.UnifiedTlb[0] = new Sh4TlbEntry
        {
            Address = 0x10000,
            Data = 0x0C001110u | (protection << 5) | (dirty ? 4u : 0u)
        };
        synchronize(0);
        Assert.Equal(Sh4MmuError.None, mmu.TranslateData(0x10004, false, out uint physical));
        Assert.Equal(0x0C001004u, physical);
        var lookup = typeof(Sh4Mmu).GetMethod("LookupForDynarec", flags)!;
        Assert.Equal(0x0C001004L, (long)lookup.Invoke(mmu, [0x10004u, 0u, 0u, true])!);
        var pages = (uint[])typeof(Sh4Mmu).GetField("_addressLookupTable", flags)!.GetValue(mmu)!;
        Assert.Equal(protection == 3 && dirty ? 0x0C001000u : 0u, pages[0x10]);
        Assert.Equal((Sh4MmuError)expected, mmu.TranslateData(0x10004, true, out _));
    }

    [Fact]
    public void FastTlbKeepsFourOneKibMappingsDistinct()
    {
        var memory = new Sh4AddressSpace();
        var mmu = memory.RecompilerContext.Mmu;
        uint[] attributes = [0x40, 0x64, 0x60, 0x44]; // RO/clean, RW/dirty, RW/clean, RO/dirty.
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        for (int i = 0; i < 4; i++)
        {
            mmu.UnifiedTlb[i] = new Sh4TlbEntry
            {
                Address = 0x10000u + (uint)i * 1024,
                Data = (0x0C001100u + (uint)i * 4096) | attributes[i]
            };
            synchronize(i);
        }
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < 4; i++)
            {
                uint address = 0x10010u + (uint)i * 1024;
                Assert.Equal(Sh4MmuError.None, mmu.TranslateInstruction(address, out uint instruction));
                Assert.Equal(0x0C001010u + (uint)i * 4096, instruction);
                Assert.Equal(Sh4MmuError.None, mmu.TranslateData(address, false, out uint data));
                Assert.Equal(instruction, data);
                Assert.Equal(i == 1 ? Sh4MmuError.None : i == 2 ? Sh4MmuError.FirstWrite : Sh4MmuError.Protected,
                    mmu.TranslateData(address, true, out _));
            }
        var nativeLookup = typeof(Sh4Mmu).GetMethod("LookupForDynarec", flags)!;
        var pages = (uint[])typeof(Sh4Mmu).GetField("_addressLookupTable", flags)!.GetValue(mmu)!;
        for (int i = 0; i < 4; i++)
        {
            uint address = 0x10010u + (uint)i * 1024;
            Assert.Equal(0x0C001010L + i * 4096,
                (long)nativeLookup.Invoke(mmu, [address, 0u, 0u, true])!);
            Assert.Equal(0u, pages[address >> 12]);
        }
    }

    [Fact]
    public void FastTlbPrivateEntriesAtSameVpnRemainDistinct()
    {
        var memory = new Sh4AddressSpace();
        var mmu = memory.RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10001, Data = 0x0C001110 };
        mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0x10002, Data = 0x0C002110 };
        synchronize(0);
        synchronize(1);
        foreach (uint asid in new uint[] { 1, 2, 1, 2 })
        {
            memory.CacheRegisters.PageTableEntryHigh = asid;
            Assert.Equal(Sh4MmuError.None, mmu.LookupFull(0x10004, out _, out uint physical));
            Assert.Equal(0x0C000004u + asid * 0x1000, physical);
        }
        mmu.UnifiedTlb[0].Data &= ~0x100u;
        synchronize(0);
        memory.CacheRegisters.PageTableEntryHigh = 2;
        Assert.Equal(Sh4MmuError.None, mmu.LookupFull(0x10004, out _, out uint remaining));
        Assert.Equal(0x0C002004u, remaining);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public unsafe void FastTlbSupervisorOverrideRequiresSvAndMd(bool supervisor, bool sv, bool expected)
    {
        var memory = new Sh4AddressSpace();
        var context = memory.RecompilerContext;
        var mmu = context.Mmu;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            context.Status.MD = supervisor;
            memory.CacheRegisters.MmuControl = sv ? 0x100u : 0u;
            memory.CacheRegisters.PageTableEntryHigh = 2;
            var entry = new Sh4TlbEntry { Address = 0x10001, Data = 0x0C001110 };
            Assert.Equal(expected, mmu.Match(0x10000, entry));
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
                .CreateDelegate<Func<int, bool>>(mmu);
            var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
                .CreateDelegate<Func<uint, int>>(mmu);
            mmu.UnifiedTlb[0] = entry;
            synchronize(0);
            Assert.Equal(expected, find(0x10000) >= 0);
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public void FastTlbSharedEntryRemainsVisibleUnderAnotherAsid()
    {
        var memory = new Sh4AddressSpace();
        var mmu = memory.RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10001, Data = 0x0C001112 };
        mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0x20002, Data = 0x0C002110 };
        synchronize(0);
        synchronize(1);
        memory.CacheRegisters.PageTableEntryHigh = 2;
        Assert.True(find(0x10000) >= 0);
        Assert.True(find(0x20000) >= 0);
        Assert.Equal(Sh4MmuError.None, mmu.LookupFull(0x20004, out _, out uint privateAddress));
        Assert.Equal(0x0C002004u, privateAddress);
        memory.CacheRegisters.PageTableEntryHigh = 3;
        Assert.True(find(0x10000) >= 0);
        Assert.Equal(-1, find(0x20000));
        Assert.Equal(Sh4MmuError.None, mmu.LookupFull(0x10004, out _, out uint sharedAddress));
        Assert.Equal(0x0C001004u, sharedAddress);
    }

    [Fact]
    public void FastTlbRepeatedReplacementReusesCacheStorage()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        Assert.Equal(64, mmu.UnifiedTlb.Length);
        Assert.Single((Array)typeof(Sh4Mmu).GetField("_recent", flags)!.GetValue(mmu)!);
        Assert.NotEmpty((uint[])typeof(Sh4Mmu).GetField("_addressLookupTable", flags)!.GetValue(mmu)!);
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        for (int i = 0; i < 65538; i++)
        {
            uint page = (i & 1) == 0 ? 0x10000u : 0x30000u;
            mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = page, Data = 0x0C001110 };
            synchronize(0);
            Assert.True(find(page) >= 0);
            Assert.Equal(-1, find(page ^ 0x20000u));
        }
        Assert.Equal(0, (int)typeof(Sh4Mmu).GetField("_fullTableSize", flags)!.GetValue(mmu)!);
        Assert.Empty((Array)typeof(Sh4Mmu).GetField("_fullTable", flags)!.GetValue(mmu)!);
    }

    [Fact]
    public void FastTlbRestoreDiscardsDerivedTranslations()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        var pages = (uint[])typeof(Sh4Mmu).GetField("_addressLookupTable", flags)!.GetValue(mmu)!;
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001110 };
        synchronize(0);
        using var state = new MemoryStream();
        using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Serialize(writer);
        mmu.UnifiedTlb[0].Address = 0x30000;
        synchronize(0);
        pages[0x30] = 0x0C001000;
        state.Position = 0;
        using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Deserialize(reader, 857);
        Assert.Equal(state.Length, state.Position);
        Assert.Equal(0x10000u, mmu.UnifiedTlb[0].Address);
        Assert.Equal(-1, find(0x30000));
        Assert.Equal(0u, pages[0x30]);
        synchronize(0);
        Assert.True(find(0x10000) >= 0);
    }

    [Fact]
    public void FastTlbReplacementClearsBothNativeRangesAndPreservesNeighbor()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var pages = (uint[])typeof(Sh4Mmu).GetField("_addressLookupTable", flags)!.GetValue(mmu)!;
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C000180 };
        synchronize(0);
        Array.Fill(pages, 0x0C000000u, 0x10, 0x31);
        mmu.UnifiedTlb[0].Address = 0x30000;
        synchronize(0);
        Assert.All(pages[0x10..0x20], value => Assert.Equal(0u, value));
        Assert.All(pages[0x30..0x40], value => Assert.Equal(0u, value));
        Assert.Equal(0x0C000000u, pages[0x40]);
        Array.Fill(pages, 0x0C000000u, 0x30, 0x10);
        mmu.UnifiedTlb[0].Data &= ~0x100u;
        synchronize(0);
        Assert.All(pages[0x30..0x40], value => Assert.Equal(0u, value));
        Assert.Equal(0x0C000000u, pages[0x40]);
    }

    [Fact]
    public void FastTlbReplacementRemovesOldIdentityAndRejectsInvalidEntries()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001110 };
        mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0x20000, Data = 0x0C002110 };
        synchronize(0);
        synchronize(1);
        Assert.True(find(0x10000) >= 0);
        Assert.True(find(0x20000) >= 0);
        mmu.UnifiedTlb[0].Address = 0x30000;
        synchronize(0);
        Assert.Equal(-1, find(0x10000));
        Assert.True(find(0x30000) >= 0);
        Assert.True(find(0x20000) >= 0);
        mmu.UnifiedTlb[0].Data &= ~0x100u;
        synchronize(0);
        Assert.Equal(-1, find(0x30000));
        Assert.True(find(0x20000) >= 0);
    }

    [Fact]
    public unsafe void Arm7PendingFiqIsTakenOnlyWhenTheNextFetchIsDue()
    {
        var run = typeof(Arm7Di).GetMethod("RunInterpreter",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .CreateDelegate<Action<uint>>();
        var registers = Arm7Di.Reg.ToArray();
        var previous = (Arm7Di.Enabled, Arm7Di.Arm7ClockTicks, Arm7Di.ArmMode,
            Arm7Di.ArmIrqEnable, Arm7Di.ArmFiqEnable);
        var platform = Sh4DreamcastRuntime.Platform;
        uint oldMask = platform.AramMask;
        bool ownsRam = AicaInterface.Ram == null;
        if (ownsRam)
            AicaInterface.RamRegion.Allocate(4096);
        platform.AramMask = 4095;
        uint first = AicaArmMemory.ReadMemory<uint>(0x100);
        uint vector = AicaArmMemory.ReadMemory<uint>(0x1C);
        uint branch = AicaArmMemory.ReadMemory<uint>(0x20);
        uint store = AicaArmMemory.ReadMemory<uint>(0x28);
        uint swi = AicaArmMemory.ReadMemory<uint>(0x2C);
        var irqState = (AicaArmMemory.E68kOutput, AicaArmMemory.AicaInterrupt);
        try
        {
            Arm7Di.Reg.Clear();
            Arm7Di.Enabled = true;
            Arm7Di.ArmMode = 0x10;
            Arm7Di.ArmFiqEnable = true;
            Arm7Di.ArmNextPC = 0x100;
            Arm7Di.Arm7ClockTicks = 0;
            AicaArmMemory.WriteMemory(0x100, 0x03A00001u); // MOVEQ r0,#1 with Z clear
            AicaArmMemory.WriteMemory(0x1C, 0xE1A0100Fu); // MOV r1,pc

            run(1);
            Assert.Equal(0u, Arm7Di.Reg[0].I);
            Assert.Equal(0x104u, Arm7Di.ArmNextPC);
            Assert.Equal(5, Arm7Di.Arm7ClockTicks);

            Arm7Di.Reg[(int)Arm7Register.INTR_PEND].I = 1;
            run(5);
            Assert.Equal(0, Arm7Di.Arm7ClockTicks);
            Assert.Equal(0x10, Arm7Di.ArmMode);
            Assert.Equal(0x104u, Arm7Di.ArmNextPC);

            run(1);
            Assert.Equal(0x11, Arm7Di.ArmMode);
            Assert.Equal(0x108u, Arm7Di.Reg[14].I);
            Assert.Equal(0x24u, Arm7Di.Reg[1].I);
            Assert.Equal(0x20u, Arm7Di.ArmNextPC);
            Assert.Equal(5, Arm7Di.Arm7ClockTicks);
            AicaArmMemory.WriteMemory(0x20, 0xEA000000u); // B 0x28
            AicaArmMemory.WriteMemory(0x2C, 0xEF000000u); // SWI 0
            AicaArmMemory.WriteMemory(0x28, 0xE5823000u); // STR r3,[r2]
            Arm7Di.Reg[2].I = 0x802D04; // AICA interrupt acknowledge
            Arm7Di.Reg[3].I = 1;
            AicaArmMemory.AicaInterrupt = false;
            AicaArmMemory.E68kOutput = true;
            run(6);
            Assert.Equal(0x28u, Arm7Di.ArmNextPC);
            Assert.Equal(8, Arm7Di.Arm7ClockTicks);
            run(8);
            Assert.True(AicaArmMemory.E68kOutput);
            Assert.Equal(0x28u, Arm7Di.ArmNextPC);
            run(1);
            Assert.False(AicaArmMemory.E68kOutput);
            Assert.Equal(0x2Cu, Arm7Di.ArmNextPC);
            Assert.Equal(8, Arm7Di.Arm7ClockTicks);
            run(9);
            Assert.Equal(0x13, Arm7Di.ArmMode);
            Assert.Equal(8u, Arm7Di.ArmNextPC);
            Assert.Equal(8, Arm7Di.Arm7ClockTicks);
        }
        finally
        {
            AicaArmMemory.WriteMemory(0x100, first);
            AicaArmMemory.WriteMemory(0x1C, vector);
            AicaArmMemory.WriteMemory(0x20, branch);
            AicaArmMemory.WriteMemory(0x2C, swi);
            AicaArmMemory.WriteMemory(0x28, store);
            (AicaArmMemory.E68kOutput, AicaArmMemory.AicaInterrupt) = irqState;
            platform.AramMask = oldMask;
            if (ownsRam)
                AicaInterface.RamRegion.Free();
            registers.AsSpan().CopyTo(Arm7Di.Reg);
            (Arm7Di.Enabled, Arm7Di.Arm7ClockTicks, Arm7Di.ArmMode,
                Arm7Di.ArmIrqEnable, Arm7Di.ArmFiqEnable) = previous;
        }
    }

    [Theory]
    [InlineData(0xE1B00061u, false, 1u, true, 6u)]
    [InlineData(0xE1B00061u, true, 0x80000001u, true, 6u)]
    [InlineData(0xE1B0021Fu, false, 0x208u, false, 7u)]
    public void Arm7MovsReadsCarryAndPipelinePc(uint opcode, bool carryIn, uint expected, bool carryOut, uint cycles)
    {
        var before = Arm7Di.Reg.ToArray();
        try
        {
            Arm7Di.Reg[1].I = 3;
            Arm7Di.Reg[2].I = 1;
            Arm7Di.Reg[15].I = 0x100;
            Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.C = carryIn;
            uint ticks = Arm7Di.Reg[(int)Arm7Register.CYCL_CNT].I;
            Arm7Di.Interpret(opcode);
            Assert.Equal(expected, Arm7Di.Reg[0].I);
            Assert.Equal(carryOut, Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.C);
            Assert.Equal(unchecked(ticks - cycles), Arm7Di.Reg[(int)Arm7Register.CYCL_CNT].I);
        }
        finally
        {
            before.AsSpan().CopyTo(Arm7Di.Reg);
        }
    }

    [Theory]
    [InlineData(0, 0, true, 0x80000001u, true)]
    [InlineData(0, 1, false, 2u, true)]
    [InlineData(0, 31, false, 0x80000000u, false)]
    [InlineData(0, 32, false, 0u, true)]
    [InlineData(0, 33, true, 0u, false)]
    [InlineData(1, 32, false, 0u, true)]
    [InlineData(2, 255, false, uint.MaxValue, true)]
    [InlineData(3, 0, false, 0x80000001u, false)]
    [InlineData(3, 0, true, 0x80000001u, true)]
    [InlineData(3, 32, false, 0x80000001u, true)]
    [InlineData(3, 64, false, 0x80000001u, true)]
    [InlineData(3, 33, false, 0xC0000000u, true)]
    public void Arm7MovsRegisterShift(int type, int amount, bool carryIn, uint expected, bool carryOut)
    {
        var previous = Arm7Di.Reg.ToArray();
        try
        {
            Arm7Di.Reg[1].I = 0x80000001;
            Arm7Di.Reg[2].I = (uint)amount;
            Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.C = carryIn;
            uint ticks = Arm7Di.Reg[(int)Arm7Register.CYCL_CNT].I;
            Arm7Di.Interpret(0xE1B00211u | ((uint)type << 5));
            Assert.Equal(expected, Arm7Di.Reg[0].I);
            Assert.Equal(carryOut, Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.C);
            Assert.Equal(expected == 0, Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.Z);
            Assert.Equal((int)expected < 0, Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.N);
            Assert.Equal(unchecked(ticks - 7), Arm7Di.Reg[(int)Arm7Register.CYCL_CNT].I);
            Assert.Equal(0x80000001u, Arm7Di.Reg[1].I);
            Assert.Equal((uint)amount, Arm7Di.Reg[2].I);
        }
        finally
        {
            previous.AsSpan().CopyTo(Arm7Di.Reg);
        }
    }

    [Theory]
    [InlineData(0, 0x11)]
    [InlineData(1, 0x11)]
    [InlineData(2, 0x11)]
    [InlineData(3, 0x11)]
    [InlineData(0, 0x12)]
    [InlineData(1, 0x12)]
    [InlineData(2, 0x12)]
    [InlineData(3, 0x12)]
    [InlineData(0, 0x13)]
    [InlineData(1, 0x13)]
    [InlineData(2, 0x13)]
    [InlineData(3, 0x13)]
    public unsafe void Arm7LdmWithPcRestoresUserStatusAndBank(int addressing, int mode)
    {
        const uint baseAddress = 0x100;
        const uint savedStatus = 0xA0000090;
        bool increment = (addressing & 1) != 0;
        bool before = (addressing & 2) != 0;
        uint first = increment ? baseAddress : baseAddress - 8;
        if (increment == before)
            first += 4;

        var registers = Arm7Di.Reg.ToArray();
        var previous = (Arm7Di.ArmMode, Arm7Di.ArmIrqEnable, Arm7Di.ArmFiqEnable);
        var platform = Sh4DreamcastRuntime.Platform;
        uint oldMask = platform.AramMask;
        bool ownsRam = AicaInterface.Ram == null;
        if (ownsRam)
            AicaInterface.RamRegion.Allocate(4096);
        platform.AramMask = 4095;
        uint firstWord = AicaArmMemory.ReadMemory<uint>(first);
        uint secondWord = AicaArmMemory.ReadMemory<uint>(first + 4);
        try
        {
            Arm7Di.ArmMode = mode;
            Arm7Di.Reg[1].I = baseAddress;
            Arm7Di.Reg[13].I = 0x200;
            Arm7Di.Reg[(int)Arm7Register.R13_USR].I = 0x304;
            Arm7Di.Reg[(int)Arm7Register.RN_SPSR].I = savedStatus;
            AicaArmMemory.WriteMemory(first, 0x12345678u);
            AicaArmMemory.WriteMemory(first + 4, 0x407u);

            Arm7Di.Interpret(0xE8718001u | ((uint)addressing << 23));

            Assert.Equal(0x12345678u, Arm7Di.Reg[0].I);
            Assert.Equal(increment ? baseAddress + 8 : baseAddress - 8, Arm7Di.Reg[1].I);
            Assert.Equal(0x404u, Arm7Di.ArmNextPC);
            Assert.Equal(0x408u, Arm7Di.Reg[15].I);
            Assert.Equal(0x10, Arm7Di.ArmMode);
            Assert.Equal(savedStatus, Arm7Di.Reg[(int)Arm7Register.RN_CPSR].I);
            Assert.False(Arm7Di.ArmIrqEnable);
            Assert.True(Arm7Di.ArmFiqEnable);
            Assert.Equal(0x304u, Arm7Di.Reg[13].I);
        }
        finally
        {
            AicaArmMemory.WriteMemory(first, firstWord);
            AicaArmMemory.WriteMemory(first + 4, secondWord);
            platform.AramMask = oldMask;
            if (ownsRam)
                AicaInterface.RamRegion.Free();
            registers.AsSpan().CopyTo(Arm7Di.Reg);
            (Arm7Di.ArmMode, Arm7Di.ArmIrqEnable, Arm7Di.ArmFiqEnable) = previous;
        }
    }

    [Fact]
    public void Sh4OpcodeCyclePenaltiesFollowMmuAndExecutionUnitTransitions()
    {
        const ushort load = 0x6002;
        const ushort nop = 0x0009;
        const ushort div0u = 0x0019;
        const ushort sleep = 0x001B;
        var context = new Sh4AddressSpace().RecompilerContext;
        var enabled = typeof(Sh4Mmu).GetProperty(nameof(Sh4Mmu.Enabled),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var cycles = new Sh4Cycles();
        cycles.Initialize(context);

        int[] penalties = new int[5];
        bool[] mmuStates = [false, true, false, true, false];
        for (int i = 0; i < penalties.Length; i++)
        {
            enabled.SetValue(context.Mmu, mmuStates[i]);
            penalties[i] = cycles.CountCycles(load);
        }
        Assert.Equal(new[] { 3, 6, 3, 1, 1 }, penalties);

        cycles.Reset();
        ushort[] sequence = [nop, div0u, div0u, sleep, nop, nop, sleep];
        Assert.Equal(new[] { 1, 0, 1, 4, 1, 0, 4 }, sequence.Select(cycles.CountCycles));
    }

    [Fact]
    public void Sh4FloatingPointDefaultsAreAppliedIndependentlyOnEachThread()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            return;

        const uint roundingMask = 0x300;
        uint originalMode = ControlFloatingPoint(0, 0);
        uint workerMode = roundingMask;
        var thread = new Thread(() =>
        {
            uint workerOriginal = ControlFloatingPoint(0, 0);
            try
            {
                ControlFloatingPoint(roundingMask, roundingMask);
                Sh4Context.SetDefaultRoundingMode();
                workerMode = ControlFloatingPoint(0, 0) & roundingMask;
            }
            finally
            {
                ControlFloatingPoint(workerOriginal, roundingMask);
            }
        });

        try
        {
            Sh4Context.SetDefaultRoundingMode();
            thread.Start();
            thread.Join();
            Assert.Equal(0u, workerMode);
        }
        finally
        {
            if (thread.IsAlive)
                thread.Join();
            ControlFloatingPoint(originalMode, roundingMask);
        }
    }

    [DllImport("ucrtbase.dll", EntryPoint = "_controlfp", CallingConvention = CallingConvention.Cdecl)]
    private static extern uint ControlFloatingPoint(uint value, uint mask);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public unsafe void DmaContinuesThroughRamMirrorAtEitherEndOfTheCopy(bool mirroredSource)
    {
        const uint ramSize = 16 * 1024 * 1024;
        const uint vramSize = 8 * 1024 * 1024;
        const uint aramSize = 2 * 1024 * 1024;
        const uint mirror = 0x0CFFFFFC;
        const uint contiguous = 0x0C001000;
        var platform = Sh4DreamcastRuntime.Platform;
        var previous = (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
            platform.AramSize, platform.AramMask);
        var memory = Sh4DreamcastRuntime.AddressSpace;
        try
        {
            (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                platform.AramSize, platform.AramMask) =
                (ramSize, ramSize - 1, vramSize, vramSize - 1, aramSize, aramSize - 1);
            memory.ReserveAddressSpace();
            memory.InitializeMappings();
            memory.InitializeAddressMap();
            memory.MapBlockMirror(memory.RamBuffer, 0x0C, 0x0F, ramSize);
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var readWindowsCe = typeof(Sh4Mmu).GetMethod("ReadWindowsCeRam32", flags)!
                .CreateDelegate<Func<uint, uint>>(memory.RecompilerContext.Mmu);
            memory.Write8WithoutMmu(0x0CFFFFFF, 0x12);
            memory.Write8WithoutMmu(0x0C000000, 0x34);
            memory.Write8WithoutMmu(0x0C000001, 0x56);
            memory.Write8WithoutMmu(0x0C000002, 0x78);
            Assert.Equal(0x78563412u, readWindowsCe(0x0CFFFFFF));
            memory.Write32WithoutMmu(0x0c001010, 0x0badf00d);
            memory.Write8WithoutMmu(0x0c001014, 0xaa);
            Assert.Equal(0x0badf00du, readWindowsCe(0x0c001010));
            Assert.Equal(0xaa0badf0u, readWindowsCe(0x0c001011));
            for (int i = 0; i < 8; i++)
                memory.Write8WithoutMmu(0x0cfffffcu + (uint)i, (byte)(0x11 * (i + 1)));
            Assert.Equal(0x44332211u, readWindowsCe(0x0cfffffc));
            Assert.Equal(0x55443322u, readWindowsCe(0x0cfffffd));
            Assert.Equal(0x66554433u, readWindowsCe(0x0cfffffe));
            Assert.Equal(0x77665544u, readWindowsCe(0x0cffffff));
            Assert.Equal(0x5544, memory.Read16(0x0cffffff));
            Assert.Equal(0x66554433u, memory.Read<uint>(0x0cfffffe));
            Assert.Equal(0x8877665544332211ul, memory.Read<ulong>(0x0cfffffc));
            memory.Write(0x0cffffff, (ushort)0xa1b2);
            Assert.Equal(0xb2, memory.Read8(0x0cffffff));
            Assert.Equal(0xa1, memory.Read8(0x0d000000));
            memory.Write(0x0cfffffe, 0x10203040u);
            Assert.Equal(0x10203040u, memory.Read32(0x0cfffffe));
            memory.Write(0x0cfffffc, 0x0123456789abcdeful);
            Assert.Equal(0x0123456789abcdeful, memory.Read64(0x0cfffffc));
            Assert.Equal(0x01234567u, memory.Read32(0x0d000000));
            uint source = mirroredSource ? mirror : contiguous;
            uint destination = mirroredSource ? contiguous : mirror;
            memory.Write32WithoutMmu(source, 0x12345678);
            memory.Write32WithoutMmu(source + 4, 0xABCDEF01);
            memory.Write32WithoutMmu(destination - 4, 0x11223344);
            memory.Write32WithoutMmu(destination + 8, 0x55667788);

            memory.CopyBlockWithoutMmu(destination, source, 8);

            Assert.Equal(0x12345678u, memory.Read32WithoutMmu(destination));
            Assert.Equal(0xABCDEF01u, memory.Read32WithoutMmu(destination + 4));
            Assert.Equal(0x11223344u, memory.Read32WithoutMmu(destination - 4));
            Assert.Equal(0x55667788u, memory.Read32WithoutMmu(destination + 8));

            // Different source/destination boundaries must not extend either direct view.
            memory.MapBlock(memory.RamBuffer + 0x200000, 0x30, 0x30, 0xFFFF);
            for (uint i = 0; i < 12; i++)
                memory.Write8WithoutMmu(0x0CFFFFFA + i, (byte)(0x40 + i));
            memory.Write8WithoutMmu(0x3000FFFB, 0xA5);
            memory.Write8WithoutMmu(0x30010008, 0x5A);
            memory.CopyBlockWithoutMmu(0x3000FFFC, 0x0CFFFFFA, 12);
            for (uint i = 0; i < 12; i++)
                Assert.Equal((byte)(0x40 + i), memory.Read8WithoutMmu(0x3000FFFC + i));
            Assert.Equal(0xA5, memory.Read8WithoutMmu(0x3000FFFB));
            Assert.Equal(0x5A, memory.Read8WithoutMmu(0x30010008));
            Assert.True(memory.GetMemoryPointer(0x0CFFFFFF, 1) != null);
            Assert.True(memory.GetWritableMemoryPointer(0x0CFFFFFF, 2) == null);
            Assert.True(memory.GetMemoryPointer(0x0C000001, uint.MaxValue) == null);
            Assert.True(memory.GetMemoryPointer(0x20000000, 4) == null);
            memory.WriteBlockWithoutMmu(0x20000000, null, 0);

            var reads = new List<(int Width, uint Address)>();
            var writes = new List<(int Width, uint Address, uint Value)>();
            int handler = memory.RegisterHandler(
                address => { reads.Add((1, address)); return 0x80; },
                address => { reads.Add((2, address)); return 0x8001; },
                address => { reads.Add((4, address)); return 0xDEADBEEF; },
                (address, value) => writes.Add((1, address, value)),
                (address, value) => writes.Add((2, address, value)),
                (address, value) => writes.Add((4, address, value)));
            memory.MapHandler(handler, 0x20, 0x20);
            Assert.Equal((sbyte)-128, memory.Read<sbyte>(0x20000000));
            Assert.Equal((short)-32767, memory.Read<short>(0x20000000));
            Assert.Equal(0x8001, memory.Read16(0x20000000));
            Assert.Equal(0xDEADBEEFDEADBEEFul, memory.Read64(0x20000000));
            Assert.Equal(new[] { (1, 0x20000000u), (2, 0x20000000u), (2, 0x20000000u),
                (4, 0x20000000u), (4, 0x20000004u) }, reads);
            memory.Write8(0x20000000, 0x12);
            memory.Write16(0x20000000, 0x3456);
            memory.Write32(0x20000000, 0x789ABCDE);
            memory.Write64(0x20000000, 0x0123456789ABCDEF);
            Assert.Equal(new[] { (1, 0x20000000u, 0x12u), (2, 0x20000000u, 0x3456u),
                (4, 0x20000000u, 0x789ABCDEu), (4, 0x20000000u, 0x89ABCDEFu),
                (4, 0x20000004u, 0x01234567u) }, writes);
            memory.MapBlock(memory.RamBuffer, 0x1F, 0x1F, ramSize - 1);
            memory.Write32(0x1FFFFFFC, 0x11223344);
            reads.Clear();
            Assert.Equal(0xDEADBEEF11223344ul, memory.Read64(0x1FFFFFFC));
            Assert.Equal(new[] { (4, 0x20000000u) }, reads);
            writes.Clear();
            memory.Write64(0x1FFFFFFC, 0x55667788AABBCCDD);
            Assert.Equal(0xAABBCCDDu, memory.Read32(0x1FFFFFFC));
            Assert.Equal(new[] { (4, 0x20000000u, 0x55667788u) }, writes);

            reads.Clear();
            writes.Clear();
            memory.CopyBlockWithoutMmu(0x20000000, 0x20000000, 0);
            Assert.Empty(reads);
            Assert.Empty(writes);
            memory.CopyBlockWithoutMmu(0x0C002000, 0x20000000, 7);
            Assert.Equal(new[] { (4, 0x20000000u), (2, 0x20000004u), (1, 0x20000006u) }, reads);
            Assert.Equal(0xDEADBEEFu, memory.Read32WithoutMmu(0x0C002000));
            Assert.Equal(0x8001, memory.Read16(0x0C002004));
            Assert.Equal(0x80, memory.Read8WithoutMmu(0x0C002006));
            for (uint i = 0; i < 11; i++)
                memory.Write8WithoutMmu(0x0C003000 + i, (byte)(i + 1));
            writes.Clear();
            memory.CopyBlockWithoutMmu(0x1FFFFFFC, 0x0C003000, 11);
            Assert.Equal(0x04030201u, memory.Read32WithoutMmu(0x1FFFFFFC));
            Assert.Equal(new[] { (4, 0x20000000u, 0x08070605u),
                (2, 0x20000004u, 0x0A09u), (1, 0x20000006u, 0x0Bu) }, writes);
        }
        finally
        {
            try
            {
                memory.TerminateAddressMap();
            }
            finally
            {
                memory.ReleaseAddressSpace();
                (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                    platform.AramSize, platform.AramMask) = previous;
            }
        }
    }

    [Fact]
    public unsafe void NativeStoreQueueWritesTheLastRamBurstThroughAMirror()
    {
        if (!OperatingSystem.IsWindows() ||
            System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture !=
            System.Runtime.InteropServices.Architecture.X64)
            return;

        const uint ramSize = 16 * 1024 * 1024;
        const uint vramSize = 8 * 1024 * 1024;
        const uint aramSize = 2 * 1024 * 1024;
        const uint burst = 32;
        var platform = Sh4DreamcastRuntime.Platform;
        var previous = (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
            platform.AramSize, platform.AramMask);
        var memory = Sh4DreamcastRuntime.AddressSpace;
        try
        {
            (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                platform.AramSize, platform.AramMask) =
                (ramSize, ramSize - 1, vramSize, vramSize - 1, aramSize, aramSize - 1);
            memory.ReserveAddressSpace();
            Assert.True(memory.VirtualMemoryEnabled);
            memory.InitializeMappings();
            memory.InitializeAddressMap();
            memory.MapBlockMirror(memory.RamBuffer, 0x0C, 0x0F, ramSize);
            memory.CacheRegisters.WriteQueueAddress(Sh4MemoryMappedRegisters.QueueAddress0, 3u << 2);
            memory.CacheRegisters.WriteQueueAddress(Sh4MemoryMappedRegisters.QueueAddress1, 3u << 2);

            var context = memory.RecompilerContext;
            context.StoreQueues[..(int)burst].Fill(0x55);
            context.StoreQueues[(int)burst..].Fill(0xA6);
            var write = (delegate* unmanaged<uint, nint, void>)context.StoreQueueWriter;
            write(0xE1FFFFE0, (nint)context.NativeAddress);

            var lastBurst = new ReadOnlySpan<byte>((void*)(memory.RamBuffer + ramSize - burst), (int)burst);
            Assert.True(lastBurst.SequenceEqual(context.StoreQueues[(int)burst..]));
            Assert.Equal(0, *(byte*)memory.RamBuffer);
            Assert.Equal(0, *(byte*)(memory.RamBuffer + ramSize - burst - 1));

            var writes = new List<(uint Address, uint Value)>();
            int handler = memory.RegisterHandler(_ => 0, _ => 0, _ => 0,
                (_, _) => { }, (_, _) => { }, (address, value) => writes.Add((address, value)));
            memory.MapHandler(handler, 0x14, 0x14);
            memory.CacheRegisters.WriteQueueAddress(Sh4MemoryMappedRegisters.QueueAddress1, 5u << 2);
            write = (delegate* unmanaged<uint, nint, void>)context.StoreQueueWriter;
            write(0xE0000020, (nint)context.NativeAddress);
            Assert.Equal(8, writes.Count);
            for (uint word = 0; word < 8; word++)
                Assert.Equal((0x14000020 + word * 4, 0xA6A6A6A6u), writes[(int)word]);
            write(0xE0000100, (nint)context.NativeAddress);
            Assert.Equal(0x55555555u, memory.Read32WithoutMmu(0x0C000100));
            Assert.Equal(8, writes.Count);
        }
        finally
        {
            try
            {
                memory.TerminateAddressMap();
            }
            finally
            {
                memory.ReleaseAddressSpace();
                (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                    platform.AramSize, platform.AramMask) = previous;
            }
        }
    }

    [Fact]
    public unsafe void RenderToTextureUsesClippedSourceRowsAndWrapsAtEndOfVram()
    {
        const uint vramSize = 4096;
        var platform = Sh4DreamcastRuntime.Platform;
        uint previousSize = platform.VramSize;
        uint previousMask = platform.VramMask;
        PvrMemory.Vram.Allocate(vramSize);
        try
        {
            platform.VramSize = vramSize;
            platform.VramMask = vramSize - 1;
            PvrMemory.Vram.Zero();

            var source = new byte[4 * 3 * 4];
            source[(4 + 1) * 4] = 255;
            source[(4 + 2) * 4 + 1] = 255;
            source[(8 + 1) * 4 + 2] = 255;
            var clip = new PvrRect(new PvrInt2(1, 1), new PvrInt2(2, 2));
            var control = new PvrRegisters.FB_W_CTRL_type { fb_packmode = 1 };
            byte* vram = PvrMemory.VramPointer;
            fixed (byte* pixels = source)
                PvrTextureCache.WriteTextureToVram(4, 3, pixels, (ushort*)(vram + vramSize - 12),
                    control, 8, clip);

            Assert.Equal(0xF800, *(ushort*)(vram + vramSize - 2));
            Assert.Equal(0x07E0, *(ushort*)vram);
            Assert.Equal(0x001F, *(ushort*)(vram + 6));
            Assert.Equal(0, *(ushort*)(vram + vramSize - 4));
            Assert.Equal(0, *(ushort*)(vram + 2));
        }
        finally
        {
            PvrMemory.Vram.Free();
            platform.VramSize = previousSize;
            platform.VramMask = previousMask;
        }
    }

    [Theory]
    [InlineData(0u, true, 0xD579u)]
    [InlineData(0u, false, 0xD559u)]
    [InlineData(1u, true, 0xAAD9u)]
    [InlineData(1u, false, 0xAAB9u)]
    [InlineData(2u, true, 0xBB5Du)]
    [InlineData(2u, false, 0xAA5Cu)]
    [InlineData(3u, true, 0x5579u)]
    [InlineData(3u, false, 0x5559u)]
    [InlineData(6u, true, 0xA9AB57CBu)]
    [InlineData(6u, false, 0xA9AB57CBu)]
    public unsafe void RenderToTexturePackersPreserveRoundingAndSplitPixels(uint mode, bool round, uint packed)
    {
        const uint size = 4096;
        var platform = Sh4DreamcastRuntime.Platform;
        uint previousSize = platform.VramSize, previousMask = platform.VramMask;
        bool previousEmulate = PvrConfiguration.EmulateFramebuffer;
        PvrMemory.Vram.Allocate(size);
        try
        {
            platform.VramSize = size;
            platform.VramMask = size - 1;
            PvrConfiguration.EmulateFramebuffer = true;
            uint pixelSize = mode == 6 ? 4u : 2u;
            byte[] source = [0, 0, 0, 0, 203, 87, 171, 169, 203, 87, 171, 170];
            var control = new PvrRegisters.FB_W_CTRL_type
            {
                fb_packmode = mode, fb_dither = round ? 0u : 1u,
                fb_kval = 0x80, fb_alpha_threshold = 170
            };
            var clip = new PvrRect(new PvrInt2(1, 0), new PvrInt2(2, 1));
            byte* vram = PvrMemory.VramPointer;
            foreach (uint offset in new[] { size - 1, size - 3, size - 4 })
            {
                new Span<byte>(vram, (int)size).Fill(0x5a);
                byte[] expected = new byte[size];
                Array.Fill(expected, (byte)0x5a);
                for (uint pixel = 0; pixel < 2; pixel++)
                {
                    uint value = mode == 3 && pixel == 1 ? packed | 0x8000u
                        : mode == 6 && pixel == 1 ? 0xAAAB57CBu : packed;
                    for (uint b = 0; b < pixelSize; b++)
                        expected[(offset + pixel * pixelSize + b) & (size - 1)] = (byte)(value >> (int)(b * 8));
                }
                fixed (byte* pixels = source)
                    PvrTextureCache.WriteTextureToVram(3, 1, pixels, (ushort*)(vram + offset - pixelSize),
                        control, 0, clip, 2, 1, 0, 3);
                Assert.True(new ReadOnlySpan<byte>(vram, (int)size).SequenceEqual(expected));
            }
        }
        finally
        {
            PvrMemory.Vram.Free();
            platform.VramSize = previousSize;
            platform.VramMask = previousMask;
            PvrConfiguration.EmulateFramebuffer = previousEmulate;
        }
    }
}
