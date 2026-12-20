using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using Xunit.Abstractions;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu.Hardware.Maple;

public sealed unsafe partial class MapleFrameTests
{
    private readonly ITestOutputHelper _output;

    [Fact]
    public void JoystickResetRestoresEveryFieldWithoutReplacingItsArrays()
    {
        var state = new PlainJoystickState();
        byte[] axes = state.Joy;
        byte[] triggers = state.Trigger;
        state.Keys = 0;
        axes.AsSpan().Fill(0x31);
        triggers.AsSpan().Fill(0xff);
        state.Reset();
        Assert.Equal(uint.MaxValue, state.Keys);
        Assert.Same(axes, state.Joy);
        Assert.Same(triggers, state.Trigger);
        Assert.All(state.Joy, value => Assert.Equal(0x80, value));
        Assert.All(state.Trigger, value => Assert.Equal(0, value));
    }

    [Fact]
    public void ControllerScratchStatesAreIndependentAndResetBeforePartialInput()
    {
        var previousPlatform = DreamcastBoard.Instance.Sh4.Platform.System;
        var previousInput = MapleConfiguration.InputState[0];
        var previousArcade = MapleArcadeDevices.Devices;
        using var first = new ConditionController();
        using var second = new ConditionController();
        try
        {
            DreamcastBoard.Instance.Sh4.Platform.System = Sh4PlatformSystem.Atomiswave;
            MapleArcadeDevices.Devices = null;
            MapleConfiguration.InputState[0] = new MapleInputState();
            first.Setup(0);
            second.Setup(0);
            var field = typeof(MapleSegaController).GetField("_joystickState", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var firstState = (PlainJoystickState)field.GetValue(first)!;
            var secondState = (PlainJoystickState)field.GetValue(second)!;
            Assert.NotSame(firstState, secondState);
            Assert.NotSame(firstState.Joy, secondState.Joy);
            Assert.NotSame(firstState.Trigger, secondState.Trigger);
            firstState.Joy.AsSpan().Fill(0x31);
            firstState.Trigger.AsSpan().Fill(0xff);
            byte[] packet = Transfer(first, MapleProtocol.MDCF_GetCondition, []);
            Assert.Equal(16, packet.Length);
            Assert.Equal(0x80, firstState.Joy[(int)PlainJoystickAxis.X3]);
            Assert.Equal(0x80, firstState.Joy[(int)PlainJoystickAxis.Y3]);
            Assert.All(firstState.Trigger, value => Assert.Equal(0, value));
            Assert.All(secondState.Joy, value => Assert.Equal(0x80, value));
            Assert.All(secondState.Trigger, value => Assert.Equal(0, value));
        }
        finally
        {
            DreamcastBoard.Instance.Sh4.Platform.System = previousPlatform;
            MapleConfiguration.InputState[0] = previousInput;
            MapleArcadeDevices.Devices = previousArcade;
        }
    }

    [Fact]
    public void ControllerConditionRemainsAllocationFreeAndPreservesItsPacket()
    {
        var previousPlatform = DreamcastBoard.Instance.Sh4.Platform.System;
        var previousInput = MapleConfiguration.InputState[0];
        using var controller = new ConditionController();
        try
        {
            DreamcastBoard.Instance.Sh4.Platform.System = Sh4PlatformSystem.Dreamcast;
            MapleConfiguration.InputState[0] = new MapleInputState();
            controller.Setup(0);
            byte[] input = GC.AllocateArray<byte>(1024, pinned: true);
            byte[] response = GC.AllocateArray<byte>(1024, pinned: true);
            const int iterations = 100_000;
            const int sampleCount = 7;
            for (int i = 0; i < 20_000; i++) _ = ConditionTransfer(controller, input, response);
            byte[] expected = response[..16];
            Assert.Equal(0x03000008u, BitConverter.ToUInt32(expected));
            Assert.Equal(0x01000000u, BitConverter.ToUInt32(expected, 4));
            Assert.Equal(0x0000ffffu, BitConverter.ToUInt32(expected, 8));
            Assert.Equal(0x80808080u, BitConverter.ToUInt32(expected, 12));
            var samples = new double[sampleCount];
            ulong checksum = 0;
            for (int sample = 0; sample < samples.Length; sample++)
            {
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                for (int i = 0; i < iterations; i++) checksum += ConditionTransfer(controller, input, response);
                samples[sample] = Stopwatch.GetElapsedTime(start).TotalNanoseconds / iterations;
                Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - allocated);
            }
            Assert.NotEqual(0ul, checksum);
            Assert.Equal(expected, response[..16]);
            Array.Sort(samples);
            _output.WriteLine($"Maple.Condition: median={samples[3]:F3} ns; minimum={samples[0]:F3}; mean={samples.Average():F3}; maximum={samples[^1]:F3}; bytes/op=0; checksum={checksum}");
        }
        finally
        {
            DreamcastBoard.Instance.Sh4.Platform.System = previousPlatform;
            MapleConfiguration.InputState[0] = previousInput;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong ConditionTransfer(MapleDevice controller, byte[] input, byte[] output)
    {
        fixed (byte* p = input) fixed (byte* q = output)
        {
            ((uint*)p)[0] = MapleProtocol.MDCF_GetCondition;
            uint length = controller.RawDma((uint*)p, sizeof(uint), (uint*)q);
            ulong checksum = length;
            for (int i = 0; i < length; i++) checksum = checksum * 31 + q[i];
            return checksum;
        }
    }

    private sealed class ConditionController : MapleSegaController;
}
