using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private static readonly Dynarec.StateField[] Fields = CreateFields();

        private static Dynarec.StateField[] CreateFields()
        {
            var fields = new List<Dynarec.StateField>();
            for (int word = 0; word < CompilationConstants.StateWords; word++)
            {
                bool wide = word is CompilationConstants.ModeWord or CompilationConstants.VariantWord;
                fields.Add(new(fields.Count, word * sizeof(uint),
                    wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32));
                if (wide) word++;
            }
            return fields.ToArray();
        }
    }
}
