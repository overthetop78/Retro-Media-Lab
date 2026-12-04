using System.Buffers.Binary;
using System.Reflection;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

public sealed class Mega32XIntegrationTests
{
    [Fact]
    public void CartridgeReadsKeepBytesWordsLongsMirrorsAndFetchWaits()
    {
        SegaBoard? board = null;
        try
        {
            byte[] rom = Program(); Array.Resize(ref rom, 0x300000);
            for (int i = 0x1000; i < rom.Length; i++) rom[i] = (byte)(i ^ i >> 16);
            board = BoardFactory.Create("ThirtyTwoX", MachineIntegrationTests.Resources()); Assert.True(board.Load("mirror.32x", rom));
            var soc = board.Adapter32X!.Master;
            byte ByteAt(uint offset) => rom[(offset & 0x3fffff) % (uint)rom.Length];
            foreach (uint offset in new uint[] { 0, 0x1000, 0x2ffffe, 0x300000, 0x3ffffc, 0x3ffffe })
            {
                uint address = 0x02000000 + offset;
                Assert.Equal(ByteAt(offset), soc.Read8(address));
                Assert.Equal((ushort)(ByteAt(offset) << 8 | ByteAt(offset + 1)), soc.Read16(address));
                uint value = (uint)ByteAt(offset) << 24 | (uint)ByteAt(offset + 1) << 16 | (uint)ByteAt(offset + 2) << 8 | ByteAt(offset + 3);
                Assert.Equal(value, soc.Read32(address));
                Assert.Equal(soc.Read16(address), soc.Fetch16(address, out int waits)); Assert.Equal(6, waits);
            }
            var bus = new RetroMediaLab.Chips.Controllers.Hitachi.SH7095.Sh7095.CpuBus(soc);
            Assert.True(bus.TryMapFetch(0x02401234, out var memory, out uint start, out int mappedWaits));
            Assert.Equal(0x02400000u, start); Assert.Equal(0x400000, memory.Length); Assert.Equal(6, mappedWaits);
            Assert.Equal(ByteAt(0x1234), memory.Span[0x1234]);
        }
        finally { board?.Dispose(); }
    }

    [Fact]
    public void CartridgeBankWindowsPreserveAllFourSelections()
    {
        SegaBoard? board = null;
        try
        {
            byte[] rom = Program(); Array.Resize(ref rom, 0x400000);
            BinaryPrimitives.WriteUInt16BigEndian(rom.AsSpan(0x8000), 0xbeef);
            for (int bank = 0; bank < 4; bank++)
                BinaryPrimitives.WriteUInt16BigEndian(rom.AsSpan(bank * 0x100000 + 0x1000), (ushort)(0xa000 + bank));
            board = BoardFactory.Create("ThirtyTwoX", MachineIntegrationTests.Resources()); Assert.True(board.Load("banks.32x", rom));
            var bus = Bus(board); bus.Write16(0xa15100, 3);
            for (int bank = 0; bank < 4; bank++)
            {
                bus.Write16(0xa15104, (uint)bank);
                Assert.Equal((uint)(0xa000 + bank), bus.ReadMapped16(0x901000));
                Assert.Equal(0xbeefu, bus.ReadMapped16(0x888000));
            }

        }
        finally { board?.Dispose(); }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void PwmSh2DeadlineAndDreqSurviveIndependentIrqAcknowledgement(bool compiled, bool native)
    {
        SegaBoard? board = null;
        try
        {
            board = BoardFactory.Create("ThirtyTwoX", MachineIntegrationTests.Resources());
            Assert.True(board.Load("pwm.32x", Program()));
            var bus = Bus(board);
            bus.Write16(0xa15100, 3);
            var adapter = board.Adapter32X!;
            adapter.Master.Cpu.UseCompiledBlocks = adapter.Slave.Cpu.UseCompiledBlocks = compiled;
            adapter.Master.Cpu.UseX64RegisterBlocks = adapter.Slave.Cpu.UseX64RegisterBlocks = native;
            adapter.Master.Write16(0x20004030, 0x185);
            bus.Write16(0xa15130, 0);
            Assert.Equal(0x180, adapter.Pwm.Read(0, 0));
            bus.Write16(0xa15130, 0xff05);
            Assert.Equal(0x185, adapter.Pwm.Read(0, 0));
            adapter.Master.Write16(0x20004032, 101);
            var coreBus = new RetroMediaLab.Chips.Controllers.Hitachi.SH7095.Sh7095.CpuBus(adapter.Master);
            Assert.Equal(100UL, coreBus.NextEventCycle);
            byte[] pwmState = new byte[RetroMediaLab.Chips.Audio.Sega.PWM32X.Pwm32X.ContextSize];
            adapter.Pwm.SaveContext(pwmState);
            uint now = BinaryPrimitives.ReadUInt32LittleEndian(pwmState.AsSpan(72));
            adapter.Master.Write16(0x06000300, 100);
            adapter.Master.Write16(0x06000302, 200);
            adapter.Master.Write16(0x06000304, 300);
            adapter.Master.Write32(0xffffff90, 0x06000300);
            adapter.Master.Write32(0xffffff94, 0x20004038);
            adapter.Master.Write32(0xffffff98, 3);
            adapter.Master.Write32(0xffffff9c, 0x1401); // increment source, word, external request
            adapter.Master.Write32(0xffffffb0, 1);
            adapter.Synchronize(now + 260);
            adapter.Pwm.SaveContext(pwmState);
            Assert.True(adapter.Pwm.InterruptPending, $"cycles={adapter.Master.Cpu.Cycles}/{adapter.Slave.Cpu.Cycles}, next={adapter.Pwm.NextEventTime}, tick={BinaryPrimitives.ReadUInt32LittleEndian(pwmState.AsSpan(72))}, control={adapter.Pwm.Read(0, 0):X}");
            Assert.True(adapter.Master.Dreq[1]);
            Assert.True(adapter.Slave.Dreq[1]);
            Assert.Equal(0u, adapter.Master.Read32(0xffffff98));
            Assert.Equal(0x8000, adapter.Pwm.Read(8, now + 260) & 0x8000);
            Assert.Equal(99, BinaryPrimitives.ReadUInt16LittleEndian(pwmState.AsSpan(52)));
            Assert.Equal(199, BinaryPrimitives.ReadUInt16LittleEndian(pwmState.AsSpan(54)));
            Assert.Equal(299, BinaryPrimitives.ReadUInt16LittleEndian(pwmState.AsSpan(56)));
            adapter.Master.Write16(0x2000401c, 0);
            Assert.False(adapter.Pwm.InterruptPending);
            Assert.True(adapter.Master.Dreq[1]);
            adapter.Master.Write16(0x20004030, 0x105);
            Assert.False(adapter.Master.Dreq[1]);
            Assert.False(adapter.Slave.Dreq[1]);
        }
        finally { board?.Dispose(); }
    }

    internal static byte[] Program()
    {
        byte[] rom = MachineIntegrationTests.Program(0x80); "SEGA 32X        "u8.CopyTo(rom.AsSpan(0x100));
        void Put(int offset, uint value) => BinaryPrimitives.WriteUInt32BigEndian(rom.AsSpan(offset), value);
        Put(0x3d4, 0x800); Put(0x3d8, 0x200); Put(0x3dc, 32); Put(0x3e0, 0x06000200); Put(0x3e4, 0x06000210);
        Put(0x3e8, 0x06000000); Put(0x3ec, 0x06000000);
        new byte[] { 0xe0, 0x11, 0xc2, 0x0a, 0xaf, 0xfe, 0x00, 0x09 }.CopyTo(rom, 0x800);
        new byte[] { 0xe0, 0x22, 0xc2, 0x0b, 0xaf, 0xfe, 0x00, 0x09 }.CopyTo(rom, 0x810);
        return rom;
    }
    private static ICpu68000Bus Bus(SegaBoard board)
    {
        object cpu = typeof(SegaBoard).GetField("_mainCpuComponent", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;
        return (ICpu68000Bus)cpu.GetType().GetField("_bus", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(cpu)!;
    }
    [Fact]
    public void PollingAdjacentWordsAtDifferentInstructionsSleepsAndWakesOnWrite()
    {
        SegaBoard? board = null;
        try
        {
            board = BoardFactory.Create("ThirtyTwoX", MachineIntegrationTests.Resources()); Assert.True(board.Load("synthetic.32x", Program()));
            var bus = Bus(board); bus.Write16(0xa15100, 3); bus.Write16(0xa15120, 0x1111); bus.Write16(0xa15122, 0x2222);
            var adapter = board.Adapter32X!; var cpu = adapter.Master.Cpu;
            for (int i = 0; i < 12; i++)
            {
                cpu.ProgramCounter = 0x06000100; cpu.Idle(6); Assert.Equal(0x1111, adapter.Master.Read16(0x20004020));
                cpu.ProgramCounter = 0x06000102; cpu.Idle(6); Assert.Equal(0x2222, adapter.Master.Read16(0x20004022));
            }
            var polling = (bool[])adapter.GetType().GetField("_polling", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(adapter)!;
            Assert.True(polling[0]); bus.Write16(0xa15122, 0x1234); Assert.False(polling[0]);
        }
        finally { board?.Dispose(); }
    }

    [Fact]
    public void CommandInterruptRequestsCanBeWithdrawnIndependently()
    {
        SegaBoard? board = null;
        try
        {
            board = BoardFactory.Create("ThirtyTwoX", MachineIntegrationTests.Resources()); Assert.True(board.Load("synthetic.32x", Program()));
            var bus = Bus(board);
            bus.Write16(0xa15100, 3);
            var adapter = board.Adapter32X!;
            adapter.Master.Write16(0x20004000, 2); adapter.Slave.Write16(0x20004000, 2);
            adapter.Master.Cpu.StatusRegister = adapter.Slave.Cpu.StatusRegister = 0;
            bus.Write16(0xa15102, 3); Assert.Equal(3u, bus.Read16(0xa15102));
            Assert.True(adapter.Master.Cpu.InterruptReady); Assert.True(adapter.Slave.Cpu.InterruptReady);
            bus.Write16(0xa15102, 0); Assert.Equal(0u, bus.Read16(0xa15102));
            Assert.False(adapter.Master.Cpu.InterruptReady); Assert.False(adapter.Slave.Cpu.InterruptReady);
            bus.Write16(0xa15102, 2); Assert.Equal(2u, bus.Read16(0xa15102));
            Assert.False(adapter.Master.Cpu.InterruptReady); Assert.True(adapter.Slave.Cpu.InterruptReady);
            bus.Write8(0xa15103, 1); Assert.Equal(1u, bus.Read16(0xa15102));
            bus.Write8(0xa15102, 0); Assert.Equal(1u, bus.Read16(0xa15102));
            bus.Write8(0xa15103, 0); Assert.Equal(0u, bus.Read16(0xa15102));
        }
        finally { board?.Dispose(); }
    }

    [Fact]
    public void AdapterRegistersAndBothProcessorsWorkThroughTheMachineBus()
    {
        SegaBoard? board = null;
        try
        {
            board = BoardFactory.Create("ThirtyTwoX", MachineIntegrationTests.Resources()); Assert.True(board.Load("synthetic.32x", Program()));
            Assert.True(board.Has32X); var bus = Bus(board); Assert.Equal(0x4d41u, bus.Read16(0xa130ec)); Assert.Equal(0x5253u, bus.Read16(0xa130ee));
            bus.Write16(0xa15100, 3); Assert.Equal(3u, bus.Read16(0xa15100) & 3);
            Assert.Equal(0xe011u, bus.ReadMapped16(0x880800));
            short[] audio = new short[4096]; for (int i = 0; i < 5; i++) board.RunFrame(audio);
            Assert.Equal(0x11u, bus.Read16(0xa1512a)); Assert.Equal(0x22u, bus.Read16(0xa1512e));
            Assert.InRange(board.Adapter32X!.Master.Cpu.ProgramCounter, 0x06000200u, 0x06000208u);
            Assert.InRange(board.Adapter32X.Slave.Cpu.ProgramCounter, 0x06000210u, 0x06000218u);
            bus.Write8(0xa10009, 0x40); bus.Write8(0xa10003, 0x40); board.Input.DigitalInputs[0] = 0;
            uint released = bus.Read8(0xa10003); board.Input.DigitalInputs[0] = 16; uint pressed = bus.Read8(0xa10003);
            Assert.NotEqual(released, pressed);
        }
        finally { board?.Dispose(); }
    }
    [Fact]
    public void ReplacementBootstrapUsesTheRegistersWithoutACartridge()
    {
        SegaBoard? board = null;
        try
        {
            board = BoardFactory.Create("ThirtyTwoX", MachineIntegrationTests.Resources()); Assert.True(board.Load(""));
            var bus = Bus(board); uint vector = bus.Read16(0); bus.Write16(0xa15100, 3);
            Assert.Equal(vector, bus.Read16(0)); Assert.Equal(vector, bus.ReadMapped16(0));
            Assert.Equal(0x20004000u, board.Adapter32X!.Master.Cpu.GlobalBase);
            Assert.Equal(0x20004000u, board.Adapter32X.Slave.Cpu.GlobalBase);
        }
        finally { board?.Dispose(); }
    }
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void MachineStateIncludesThe32XAndRejectsCorruptionBeforeMutation(bool compiled, bool native)
    {
        SegaBoard? board = null;
        try
        {
            board = BoardFactory.Create("ThirtyTwoX", MachineIntegrationTests.Resources()); Assert.True(board.Load("synthetic.32x", Program()));
            var bus = Bus(board); bus.Write16(0xa15100, 3); short[] audio = new short[4096];
            board.Adapter32X!.Master.Cpu.UseCompiledBlocks = board.Adapter32X.Slave.Cpu.UseCompiledBlocks = compiled;
            board.Adapter32X.Master.Cpu.UseX64RegisterBlocks = board.Adapter32X.Slave.Cpu.UseX64RegisterBlocks = native;
            for (int frame = 0; frame < 3; frame++) board.RunFrame(audio);
            board.Adapter32X.Master.Write16(0x20004030, 0x185);
            board.Adapter32X.Master.Write16(0x20004032, 1001);
            board.Adapter32X.Master.Write16(0x20004038, 250);
            board.Adapter32X.Master.Write16(0x20004038, 750);
            byte[] saved = new byte[board.StateSize]; Assert.Equal(saved.Length, board.SaveState(saved));
            int frames = board.RunFrame(audio);
            short[] expectedPcm = audio.AsSpan(0, frames * 2).ToArray();
            Assert.Contains(expectedPcm, sample => sample != 0);
            byte[] expected = new byte[board.StateSize]; board.SaveState(expected);
            Assert.Equal(saved.Length, board.LoadState(saved));
            Assert.Equal(frames, board.RunFrame(audio));
            Assert.Equal(expectedPcm, audio.AsSpan(0, frames * 2).ToArray());
            byte[] replay = new byte[board.StateSize]; board.SaveState(replay); Assert.Equal(expected, replay);
            for (int repeat = 0; repeat < 3; repeat++)
            {
                Assert.Equal(saved.Length, board.LoadState(saved));
                Assert.Equal(frames, board.RunFrame(audio));
                Assert.Equal(expectedPcm, audio.AsSpan(0, frames * 2).ToArray());
                board.SaveState(replay); Assert.Equal(expected, replay);
            }
            byte[] corrupt = saved.ToArray();
            int offset = saved.Length - RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.ContextSize;
            corrupt[offset] ^= 0xff; Assert.Equal(0, board.LoadState(corrupt));
            byte[] after = new byte[board.StateSize]; board.SaveState(after); Assert.Equal(replay, after);
        }
        finally { board?.Dispose(); }
    }

    [Theory, InlineData(false), InlineData(true)]
    public void CompiledSdramOpcodesStayCachedWhenUnchangedAndRefreshWhenWritten(bool byteWrite)
    {
        SegaBoard? board = null;
        try
        {
            board = BoardFactory.Create("ThirtyTwoX", MachineIntegrationTests.Resources());
            Assert.True(board.Load("synthetic.32x", Program()));
            Bus(board).Write16(0xa15100, 3);
            var master = board.Adapter32X!.Master;
            master.MemoryMode = RetroMediaLab.Chips.Controllers.Hitachi.SH7095.Sh7095MemoryMode.DirectMapped;
            master.Cpu.UseCompiledBlocks = true;
            Assert.Equal(0xe011, master.Read16(0x06000200));

            void ExecuteFirstOpcode()
            {
                master.Cpu.ProgramCounter = 0x06000200;
                master.Cpu.R[0] = 0;
                master.Execute(1);
            }
            void WriteOpcode(byte lowByte)
            {
                if (byteWrite) master.Write8(0x06000201, lowByte);
                else master.Write16(0x06000200, (ushort)(0xe000 | lowByte));
            }

            ExecuteFirstOpcode();
            Assert.Equal(17u, master.Cpu.R[0]);
            long compiledBlocks = master.Cpu.CompiledBlockBuildCount;
            Assert.True(compiledBlocks > 0);

            WriteOpcode(0x11);
            ExecuteFirstOpcode();
            Assert.Equal(17u, master.Cpu.R[0]);
            Assert.Equal(compiledBlocks, master.Cpu.CompiledBlockBuildCount);

            WriteOpcode(0x2a);
            ExecuteFirstOpcode();
            Assert.Equal(42u, master.Cpu.R[0]);
            Assert.True(master.Cpu.CompiledBlockBuildCount > compiledBlocks);
        }
        finally { board?.Dispose(); }
    }
}

