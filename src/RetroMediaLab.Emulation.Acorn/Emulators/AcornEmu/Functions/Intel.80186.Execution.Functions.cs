using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using Intel80186ExecutionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Intel80186ExecutionConstants;
using MasterSettingsConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterSettingsConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

internal static class Intel80186ExecutionFunctions
{
    internal static bool Supports(MachineConfiguration configuration)
        => MasterFunctions.IsModel(configuration)
            && MasterFunctions.CoprocessorCpu(configuration) == HardwareCpu.Intel80186;

    private static string Read(MachineConfiguration configuration)
    {
        string value = configuration.Options.GetValueOrDefault(Intel80186ExecutionConstants.Option, EmulatorConstants.Arm26Interpreter);
        _ = Mos6502ExecutionFunctions.ReadValue(value);
        return value;
    }

    internal static void Apply(IAcornMachine machine, MachineConfiguration configuration)
    {
        if (Supports(configuration)) machine.SetOption(Intel80186ExecutionConstants.Option, Read(configuration));
    }

    internal static IReadOnlyList<EmulationSettingsBlock> Append(
        MachineConfiguration configuration, IReadOnlyList<EmulationSettingsBlock> blocks)
    {
        if (!Supports(configuration)) return blocks;
        var result = blocks.ToArray();
        int cpuBlock = Array.FindIndex(result, block => block.Tab == EmulationMachineTab.Cpu);
        string blockId = cpuBlock >= 0 ? result[cpuBlock].Id : Intel80186ExecutionConstants.Option;
        var field = new EmulationSettingsField(Intel80186ExecutionConstants.Option, EmulationMachineTab.Cpu, blockId,
            MasterSettingsConstants.Master512Label, EmulationSettingsEditor.Selection, Read(configuration),
            [new(EmulatorConstants.Arm26Interpreter, EmulatorConstants.Arm26InterpreterResource),
             new(EmulatorConstants.Arm26Dynarec, EmulatorConstants.Arm26DynarecResource)],
            RequiresRestart: true);
        if (cpuBlock < 0)
            return [new(blockId, EmulationMachineTab.Cpu, SettingsConstants.ResourceCpu, [field]), .. blocks];
        result[cpuBlock] = result[cpuBlock] with { Fields = [.. result[cpuBlock].Fields, field] };
        return result;
    }
}
