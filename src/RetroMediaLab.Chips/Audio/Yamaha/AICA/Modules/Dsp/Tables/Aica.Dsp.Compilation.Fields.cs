using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private sealed partial class PortableEmitter
    {
        private static readonly Dynarec.StateField[] Fields = CreateFields();

        private static Dynarec.StateField[] CreateFields()
        {
            int bytes = StateOffset(nameof(DspState.Stopped));
            var fields = new Dynarec.StateField[bytes / sizeof(uint)];
            for (int field = 0; field < fields.Length; field++)
                fields[field] = new(field, field * sizeof(uint), Dynarec.DataType.I32);
            return fields;
        }
    }
}
