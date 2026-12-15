using System.Reflection;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;

namespace RetroMediaLab.Chips.Tests.Controllers.Yamaha.SCU;
internal static class ScuDspTestState
{
    internal static object Owner(Scu scu) => typeof(Scu).GetField("_dsp", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scu)!;
    internal static object Registers(Scu scu)
    {
        return typeof(Scu).GetField("_dspHardware", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scu)!;
    }
    private static void StoreRegisters(Scu scu, object state)
    {
        typeof(Scu).GetField("_dspHardware", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(scu, state);
    }
    internal static long Value(Scu scu, string name)
    {
        object dsp = Registers(scu);
        object value = dsp.GetType().GetField(name)!.GetValue(dsp)!;
        return (long)value.GetType().GetField("All")!.GetValue(value)!;
    }

    internal static void SetValue(Scu scu, string name, long value)
    {
        object dsp = Registers(scu);
        var field = dsp.GetType().GetField(name)!;
        object state = field.GetValue(dsp)!;
        state.GetType().GetField("All")!.SetValue(state, value);
        field.SetValue(dsp, state);
        StoreRegisters(scu, dsp);
    }

    internal static void Program(Scu scu, params uint[] words)
    {
        scu.WriteLong(0x80, 0x8000);
        foreach (uint word in words)
            scu.WriteLong(0x84, word);
        scu.WriteLong(0x80, 0x8000);
        scu.WriteLong(0x80, 0x10000);
    }

    internal static void SetFlags(Scu scu, uint flags)
    {
        object dsp = Registers(scu);
        var field = dsp.GetType().GetField("ProgControlPort")!;
        object value = field.GetValue(dsp)!;
        value.GetType().GetField("All")!.SetValue(value, flags);
        field.SetValue(dsp, value);
        StoreRegisters(scu, dsp);
    }
}
