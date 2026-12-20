using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Acorn.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Factories;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using ModelAMachine = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA.BbcMicroModelABoard;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using MemoryExtensionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.MemoryExtensionConstants;
using RetroMediaLab.Emulation.Acorn.Common.Exceptions;
using RetroMediaLab.Emulation.Acorn.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Functions;

namespace RetroMediaLab.Tests.Emulation;

/// <summary>Bus des cartes mémoire et configuration sans fichier ni ROM propriétaire.</summary>
public sealed class AcornEmuMemoryExtensionTests
{
    [Fact]
    public void MemoryRomMismatchRetainsItsActualCauseAsAConfigurationWarning()
    {
        var configuration = Configuration(MemoryExtensionConstants.Watford32);
        var detail = ExceptionText.Get(MemoryExtensionConstants.FirmwareMismatch, "Acorn ADFS", MemoryExtensionConstants.FirmwareBank, MemoryExtensionConstants.WatfordName);
        var cause = new EmulationException(ErrorCategory.Firmware, ErrorCode.FirmwareInvalid, detail, isLocalized: true);
        var translated = Assert.IsType<RetroMediaLab.Emulation.Exceptions.EmulationMessageException>(MessageFunctions.Translate(cause, configuration));
        Assert.Equal(EmulationMessageCode.FirmwareIncompatible, translated.MessageData.MessageCode);
        Assert.Equal(EmulationMessageSeverity.Warning, translated.MessageData.Severity);
        Assert.Equal(detail, translated.MessageData.OriginalText);
        Assert.Contains("Acorn ADFS", detail);
        Assert.Contains(MemoryExtensionConstants.FirmwareBank.ToString(System.Globalization.CultureInfo.InvariantCulture), detail);
        Assert.Contains(MemoryExtensionConstants.WatfordName, detail);
        Assert.Same(cause, translated.InnerException);
    }

    [Theory]
    [InlineData(MemoryExtensionConstants.AriesB20)]
    [InlineData(MemoryExtensionConstants.Watford32)]
    public void CardRamAndScreenRamRemainIndependentAndLowRamStaysShared(string card)
    {
        var machine = Machine(card);
        machine.Write(0x3000, 0x11);
        machine.Write(0x7fff, 0x12);
        machine.Write(MemoryExtensionConstants.ShadowRamSelect, 0x55);
        machine.Write(0x3000, 0x21);
        machine.Write(0x7fff, 0x22);
        machine.Write(0x0200, 0x33);
        machine.Write(MemoryExtensionConstants.MainRamSelect, 0xaa);
        Assert.Equal(0x11, machine.Read(0x3000));
        Assert.Equal(0x12, machine.Read(0x7fff));
        Assert.Equal(0x33, machine.Read(0x0200));
        machine.Write(MemoryExtensionConstants.ShadowRamSelect, 0);
        Assert.Equal(0x21, machine.Read(0x3000));
        Assert.Equal(0x22, machine.Read(0x7fff));
        Assert.Equal(0x33, machine.Read(0x0200));
    }

    [Theory]
    [InlineData(MemoryExtensionConstants.AriesB20)]
    [InlineData(MemoryExtensionConstants.Watford32)]
    public void CpuProgramSwitchesTheBoardThroughItsRealControlAddresses(string card)
    {
        var mos = new byte[16384]; mos[0x3ffc] = 0; mos[0x3ffd] = 2;
        var machine = new ModelAMachine(mos, new byte[16384], memoryBytes: 32768, memoryExtension: new(card));
        byte[] code = [0xa9,0x11, 0x8d,0x00,0x30, 0x8d,0xff,0xff, 0xa9,0x22, 0x8d,0x00,0x30, 0x8d,0xfe,0xff, 0xad,0x00,0x30];
        for (var i = 0; i < code.Length; i++) machine.Write((ushort)(0x0200 + i), code[i]);
        for (var i = 0; i < 7; i++) machine.Cpu.Step();
        Assert.Equal(0x11, machine.Cpu.A);
        machine.Write(MemoryExtensionConstants.ShadowRamSelect, 0);
        Assert.Equal(0x22, machine.Read(0x3000));
        Assert.Equal(0, machine.Read(0xfffc));
        Assert.Equal(2, machine.Read(0xfffd));
    }

    [Fact]
    public void WatfordFullRamSelectionIncludesZeroPageAndAnUnmappedSelectionDoesNotWrite()
    {
        var machine = Machine(MemoryExtensionConstants.Watford32);
        machine.Write(0x0002, 0x41);
        machine.Write(MemoryExtensionConstants.FullRamSelect, 0);
        Assert.Equal(0, machine.Read(0x0002));
        machine.Write(0x0002, 0x51);
        machine.Write(0x3000, 0x52);
        machine.Write(MemoryExtensionConstants.MainRamSelect, 0);
        Assert.Equal(0x41, machine.Read(0x0002));
        Assert.Equal(0, machine.Read(0x3000));
        machine.Write(0xfffd, 0);
        Assert.Equal(255, machine.Read(0x0002));
        machine.Write(0x0002, 0x61);
        machine.Write(MemoryExtensionConstants.FullRamSelect, 0);
        Assert.Equal(0x51, machine.Read(0x0002));
        Assert.Equal(0x52, machine.Read(0x3000));
    }

    [Theory]
    [InlineData(MemoryExtensionConstants.AriesB20)]
    [InlineData(MemoryExtensionConstants.Watford32)]
    public void BreakPreservesBoardStateAndColdResetClearsIt(string card)
    {
        var machine = Machine(card);
        machine.Write(MemoryExtensionConstants.ShadowRamSelect, 0);
        machine.Write(0x3000, 0x71);
        machine.Reset(false);
        Assert.Equal(0x71, machine.Read(0x3000));
        machine.Reset(true);
        Assert.Equal(0, machine.Read(0x3000));
        machine.Write(MemoryExtensionConstants.ShadowRamSelect, 0);
        Assert.Equal(0, machine.Read(0x3000));
    }

    [Fact]
    public void NoBoardKeepsOriginalRamAliasingAndDoesNotInterpretControlWrites()
    {
        var machine = new ModelAMachine(new byte[16384], new byte[16384]);
        machine.Write(0x0123, 0x81);
        machine.Write(MemoryExtensionConstants.ShadowRamSelect, 0);
        Assert.Equal(0x81, machine.Read(0x4123));
        machine.Write(MemoryExtensionConstants.FullRamSelect, 0);
        Assert.Equal(0x81, machine.Read(0x0123));
    }

    [Fact]
    public void ExpansionRequiresMainRamAndDoesNotReplaceOrEraseConfiguredRomPaths()
    {
        var factory = new AcornEmuMachineFactory();
        var engine = new Engine();
        var plain = new MachineConfiguration(MachineModel.BbcMicroModelA, core: Emulator.AcornEmu);
        var block = Assert.Single(factory.DescribeSettings(plain), b => b.Id == MemoryExtensionConstants.Group);
        Assert.False(Assert.Single(block.Fields, f => f.Id == MemoryExtensionConstants.CardOption).IsEnabled);
        Assert.Throws<ArgumentException>(() => MemoryExtensionFunctions.Read(plain with { Options = new Dictionary<string,string> { [MemoryExtensionConstants.CardOption] = MemoryExtensionConstants.AriesB20 } }));
        var configured = Configuration(MemoryExtensionConstants.Watford32);
        configured = (MachineConfiguration)engine.ApplySettings(configured, new Dictionary<string,string?> { [MemoryExtensionConstants.Firmware] = "memory.rom" });
        Assert.False(Assert.Single(factory.DescribeSettings(configured).SelectMany(b => b.Fields), f => f.Id == SettingsConstants.MainMemory).IsEnabled);
        Assert.True(Assert.Single(factory.GetFirmwareSlots(configured), slot => slot.FieldId == MemoryExtensionConstants.Firmware).IsRequired);
        var extension = Assert.Single(factory.DescribeSettings(configured), block => block.Id == MemoryExtensionConstants.Group);
        Assert.Equal(EmulationMachineTab.Extensions, extension.Tab);
        Assert.Equal(EmulationSettingsEditor.Path, Assert.Single(extension.Fields, field => field.Id == MemoryExtensionConstants.Firmware).Editor);
        configured = (MachineConfiguration)engine.ApplySettings(configured, new Dictionary<string,string?> { [MemoryExtensionConstants.CardOption] = MemoryExtensionConstants.None });
        Assert.Equal("memory.rom", configured.Options[MemoryExtensionConstants.Firmware]);
        Assert.True(Assert.Single(factory.DescribeSettings(configured).SelectMany(b => b.Fields), f => f.Id == SettingsConstants.MainMemory).IsEnabled);
        Assert.DoesNotContain(factory.DescribeSettings(configured).Where(b => b.Tab == EmulationMachineTab.Rom).SelectMany(b => b.Fields), f => f.Id == MemoryExtensionConstants.Firmware);
        Assert.Equal(0, new MemoryExtensionSettings(MemoryExtensionConstants.None).Bytes);
        Assert.Equal(20 * 1024, new MemoryExtensionSettings(MemoryExtensionConstants.AriesB20).Bytes);
        Assert.Equal(32 * 1024, new MemoryExtensionSettings(MemoryExtensionConstants.Watford32).Bytes);
    }

    [Fact]
    public void KnownMemoryFirmwareIsRejectedForTheOtherBoard()
    {
        var candidate = new EmulationFirmwareCandidate("2590596e0864b97b30050c33b21aa89bb8956204:MemoryExtension", "aries.rom", MemoryExtensionConstants.AriesName, "2.4", EmulationFirmwareCompatibility.PartiallyCompatible, MemoryExtensionConstants.Firmware);
        Assert.Equal(EmulationFirmwareCompatibility.Incompatible, MemoryExtensionFunctions.Destination(Configuration(MemoryExtensionConstants.Watford32), candidate).Compatibility);
        Assert.Equal(EmulationFirmwareCompatibility.PartiallyCompatible, MemoryExtensionFunctions.Destination(Configuration(MemoryExtensionConstants.AriesB20), candidate).Compatibility);
    }

    [Theory]
    [InlineData(MemoryExtensionConstants.None, 32, 0)]
    [InlineData(MemoryExtensionConstants.AriesB20, 52, 20)]
    [InlineData(MemoryExtensionConstants.Watford32, 64, 32)]
    public void TotalIncludesTheBoardWhileMainRamRemainsUnchanged(string card, int totalKib, int boardKib)
    {
        var configuration = Configuration(card);
        Assert.Equal(totalKib * 1024L, MemoryExtensionFunctions.TotalBytes(configuration));
        Assert.Equal("32", configuration.Options[SettingsConstants.MainMemory]);
        var field = Assert.Single(MemoryExtensionFunctions.Describe(configuration).Fields, item => item.Id == MemoryExtensionConstants.CardOption);
        Assert.Equal(boardKib * 1024L, Assert.Single(field.Choices!, choice => choice.Id == card).NumericValue);
    }

    private static MachineConfiguration Configuration(string card) => new(MachineModel.BbcMicroModelA, core: Emulator.AcornEmu, options: new Dictionary<string,string>
    {
        [SettingsConstants.MainMemory] = "32", [MemoryExtensionConstants.CardOption] = card
    });
    private static ModelAMachine Machine(string card) => new(new byte[16384], new byte[16384], memoryBytes: 32768, memoryExtension: new(card));
}
