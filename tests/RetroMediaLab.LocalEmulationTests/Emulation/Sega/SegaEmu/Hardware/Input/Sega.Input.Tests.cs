using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu.Hardware.Input;

public sealed class SegaInputTests
{
    [Fact]
    public void TeamPlayerReportsMissingSocketsAndOmitsTheirPayload()
    {
        var adapter = new TeamPlayer();
        byte[] devices = [0, 0xff, 1, 0xff];
        adapter.Initialize(0, devices);
        Assert.Equal(new byte[] { 0, 4, 0x20, 0x24, 0x28 }, adapter.Table.Take(5));
        Assert.All(adapter.Table.Skip(5), entry => Assert.Equal(0xff, entry));
        adapter.State = 0;
        adapter.Counter = 5;
        Assert.Equal(0x0f, adapter.Read(0, devices, [0, 0, 0x123, 0]));
        adapter.Counter = 10;
        Assert.Equal(0x0c, adapter.Read(0, devices, [0, 0, 0x123, 0]));
        adapter.Counter = 13;
        Assert.Equal(0x0f, adapter.Read(0, devices, [0, 0, 0x123, 0]));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NegativeHorizontalOffsetsWrapButOffscreenAimDoesNotLatch(bool wide)
    {
        var bus = new InputBus();
        bus.Registers[11] = 8; bus.Registers[12] = wide ? (byte)1 : (byte)0;
        var input = new SegaInput(bus);
        input.PortSystems[1] = 3;
        input.Initialize(0x80, new()); input.InitializeIo(); input.ResetIo(); input.Reset();
        input.Write68K(5, 0x80);
        input.GunOffsetX = -1000;
        input.AnalogInputs[8] = 0; input.AnalogInputs[9] = 0;
        input.lightgun_refresh(4);
        Assert.NotEqual(0u, bus.HvcLatch);
        Assert.Equal(1, bus.IrqCount);
        bus.HvcLatch = 0; bus.IrqCount = 0;
        input.AnalogInputs[8] = -1;
        input.lightgun_refresh(4);
        Assert.Equal(0u, bus.HvcLatch);
        Assert.Equal(0, bus.IrqCount);
    }
    [Fact]
    public void NewContextRejectsOldFormatsWithoutMutation()
    {
        var input = Create(1, 0);
        byte[] before = Capture(input);
        byte[] obsolete = new byte[SegaInput.ContextSize]; obsolete[0] = 1;
        Assert.False(SegaInput.CanLoadContext(obsolete));
        Assert.Throws<ArgumentException>(() => input.LoadContext(obsolete));
        Assert.Equal(before, Capture(input));
        Assert.Equal(2, before[0]);
    }

    [Fact]
    public void BothMouseHandshakesSurviveRestoreIndependently()
    {
        var input = Create(2, 2);
        input.WriteMouse(0, 0x20, 0x60);
        byte first = input.ReadMouse(0), second = input.ReadMouse(4);
        Assert.NotEqual(first, second);
        byte[] saved = Capture(input);
        byte expectedFirst = input.ReadMouse(0), expectedSecond = input.ReadMouse(4);
        input.Reset(); input.LoadContext(saved);
        Assert.Equal(expectedFirst, input.ReadMouse(0));
        Assert.Equal(expectedSecond, input.ReadMouse(4));
    }

    [Fact]
    public void GraphicBoardsHaveSeparateCoordinatesAndProtocolStates()
    {
        var input = Create(10, 10);
        input.AnalogInputs[0] = 17; input.AnalogInputs[1] = 23;
        input.graphic_board_reset(4);
        Assert.Equal(17, input.AnalogInputs[0]); Assert.Equal(23, input.AnalogInputs[1]);
        Assert.Equal(128, input.AnalogInputs[8]); Assert.Equal(128, input.AnalogInputs[9]);
        input.WriteGraphicBoard(0, 0, 0x20); input.WriteGraphicBoard(0, 0, 0x40);
        byte first = input.ReadGraphicBoard(0), second = input.ReadGraphicBoard(4);
        Assert.NotEqual(first, second);
        byte[] state = Capture(input); input.Reset(); input.LoadContext(state);
        Assert.Equal(first, input.ReadGraphicBoard(0)); Assert.Equal(second, input.ReadGraphicBoard(4));
    }

    [Fact]
    public void GamepadReleaseLatencyStillUsesTheCurrentClock()
    {
        var bus = new InputBus(); var input = new SegaInput(bus);
        input.PortSystems[0] = 1; input.ConfiguredPadTypes.Fill(0);
        input.Initialize(0x80, new()); input.InitializeIo(); input.Reset();
        input.gamepad_write(0, 0, 0x40);
        input.gamepad_write(0, 0, 0);
        Assert.Equal(0x73, input.gamepad_read(0));
        bus.Cycles = 172;
        Assert.Equal(0x7f, input.gamepad_read(0));
    }

    [Fact]
    public void TerebiSignedCoordinatesKeepTheirOriginalBits()
    {
        var tablet = new TerebiOekaki { Axis = 0, Busy = 1 };
        Assert.Equal(ushort.MaxValue, tablet.Read(0x10, -1, 0));
        Assert.Equal(0, tablet.Busy);
    }

    [Fact]
    public void TeamPlayerOutOfTableReadUsesTheDocumentedSoftwareGuard()
    {
        var player = new TeamPlayer { State = 0x20, Counter = 20 };
        Assert.Equal(0x1f, player.Read(0, new byte[8], new ushort[8]));
    }

    private static SegaInput Create(byte first, byte second)
    {
        var input = new SegaInput(new InputBus());
        input.PortSystems[0] = first; input.PortSystems[1] = second;
        input.Initialize(0x80, new()); input.InitializeIo(); input.ResetIo(); input.Reset();
        return input;
    }
    private static byte[] Capture(SegaInput input)
    {
        byte[] state = new byte[SegaInput.ContextSize]; input.SaveContext(state); return state;
    }
    [Fact]
    public void SixButtonHandshakeContinuesAfterContextRestore()
    {
        SegaInput input = new(new InputBus());
        input.PortSystems[0] = 1;
        input.ConfiguredPadTypes[0] = 1;
        input.Initialize(0x80, new()); input.InitializeIo(); input.Reset();
        input.DigitalInputs[0] = 0x0f00;
        input.gamepad_write(0, 0, 64); input.gamepad_write(0, 64, 64);
        input.gamepad_write(0, 0, 64); input.gamepad_write(0, 64, 64);
        byte[] saved = new byte[SegaInput.ContextSize]; input.SaveContext(saved);
        byte[] expected = Continue(input);
        input.Reset(); input.LoadContext(saved);
        Assert.Equal(expected, Continue(input));
        Assert.True(expected.Distinct().Count() > 1);
    }

    [Fact]
    public void MousePacketResumesDuringAcknowledgementDelay()
    {
        SegaInput input = new(new InputBus());
        input.PortSystems[0] = 2;
        input.Initialize(0x80, new()); input.InitializeIo(); input.Reset();
        input.AnalogInputs[0] = -23; input.AnalogInputs[1] = 49;
        input.DigitalInputs[0] = 0x20;
        input.WriteMouse(0, 0x20, 0x60);
        input.WriteMouse(0, 0, 0x20);
        input.ReadMouse(0);
        byte[] saved = new byte[SegaInput.ContextSize]; input.SaveContext(saved);
        byte[] expected = ContinueMouse(input);
        input.Reset(); input.LoadContext(saved);
        Assert.Equal(expected, ContinueMouse(input));
        Assert.Contains(expected, value => (value & 15) == 9); // Low nibble of -23.
    }

    private static byte[] ContinueMouse(SegaInput input)
    {
        List<byte> reads = [input.ReadMouse(0), input.ReadMouse(0)];
        for (int i = 0; i < 8; i++)
        {
            input.WriteMouse(0, (byte)(i % 2 == 0 ? 0x20 : 0), 0x20);
            for (int ack = 0; ack < 3; ack++) reads.Add(input.ReadMouse(0));
        }
        return reads.ToArray();
    }

    private static byte[] Continue(SegaInput input)
    {
        List<byte> reads = [];
        for (int i = 0; i < 4; i++)
        {
            input.gamepad_write(0, 0, 64); reads.Add(input.gamepad_read(0));
            input.gamepad_write(0, 64, 64); reads.Add(input.gamepad_read(0));
        }
        return reads.ToArray();
    }

    private sealed class InputBus : ISegaInputBus
    {
        internal uint Cycles;
        internal int IrqCount;
        internal readonly byte[] Registers = new byte[32];
        public uint MainCycles => Cycles;
        public uint Z80Cycles => Cycles;
        public byte Region => 0x80;
        public int ViewportWidth => 320;
        public int ViewportHeight => 224;
        public ushort VerticalCounter => 0;
        public uint HvcLatch { get; set; }
        public byte VersionPins => 0;
        public bool BootRomMapped => false;
        public ReadOnlyMemory<byte> VdpRegisters => Registers;
        public ReadOnlyMemory<byte> HorizontalCounterTable { get; } = new byte[3420];
        public void SetPsgPanning(uint cycles, uint panning) { }
        public void SwitchSmsCartridge(byte mode) { }
        public void UpdateMainIrq(uint level) { IrqCount++; }
    }
}
