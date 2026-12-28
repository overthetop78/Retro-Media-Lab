using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;
using Xunit;

namespace RetroMediaLab.Chips.Tests.Audio.Yamaha.AICA;

public sealed unsafe class Arm7DiSampleBoundaryTests
{
    private static void RunProgram(bool native, Action<Aica> exercise)
    {
        const int ramSize = 2 * 1024 * 1024;
        var core = new Aica();
        try
        {
            core.Port.ConfigureRam(ramSize, ramSize - 1);
            core.Port.RamRegion.Allocate(ramSize);
            core.ClearMemory();
            core.SoundGenerator.Init();
            core.Dsp.Init();
            core.Reset(false);
            core.Arm.UseDynarec = native;
            core.Arm.Enable(true);
            // ADD R0, R0, #1 costs six cycles. Each sample has 512 cycles.
            new Span<uint>(core.Port.Ram, 512).Fill(0xE2800001u);
            exercise(core);
        }
        finally
        {
            core.SoundGenerator.SampleOutput = null;
            try { core.Term(); }
            finally { core.Port.RamRegion.Free(); }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ArithmeticStopsAtEachSampleEvenInsideABlock(bool native)
    {
        RunProgram(native, core =>
        {
            var values = new List<uint>();
            core.SoundGenerator.SampleOutput = (_, _) => values.Add(core.Arm.Reg[0].I);
            core.Arm.Run(3);
            Assert.Equal(new uint[] { 86, 171, 256 }, values);
            Assert.Equal(1024u, core.Arm.ArmNextPC);
            Assert.Equal(3u, core.Arm.LastAdvancedSamples);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ExitAndResumeKeepTheCycleCarry(bool first, bool second)
    {
        RunProgram(first, core =>
        {
            var cpu = core.Arm;
            core.SoundGenerator.SampleOutput = (_, _) => cpu.RequestExecutionExit();
            cpu.Run(3);
            Assert.Equal(1u, cpu.LastAdvancedSamples);
            Assert.Equal(344u, cpu.ArmNextPC);
            core.SoundGenerator.SampleOutput = null;
            cpu.UseDynarec = second;
            cpu.Run(2);
            Assert.Equal(2u, cpu.LastAdvancedSamples);
            Assert.Equal(256u, cpu.Reg[0].I);
            Assert.Equal(1024u, cpu.ArmNextPC);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OverwrittenInstructionIsFetchedOnReentry(bool native)
    {
        RunProgram(native, core =>
        {
            core.Arm.Run(1);
            ((uint*)core.Port.Ram)[86] = 0xE2800005u; // ADD R0, R0, #5
            core.Arm.Run(1);
            Assert.Equal(175u, core.Arm.Reg[0].I);
            Assert.Equal(684u, core.Arm.ArmNextPC);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SampleInterruptSavesTheNextInstructionAtTheBoundary(bool native)
    {
        RunProgram(native, core =>
        {
            var cpu = core.Arm;
            cpu.ArmFiqEnable = true;
            core.Port.WriteAicaRegister(0x289Cu, 0x400u); // SCIEB, SAMPLE_DONE
            cpu.Run(2);
            Assert.Equal(0x11, cpu.ArmMode);
            Assert.Equal(348u, cpu.Reg[(int)Arm7Register.RN_LR].I);
            Assert.Equal(0x1Cu + 85u * sizeof(uint), cpu.ArmNextPC);
        });
    }
}
