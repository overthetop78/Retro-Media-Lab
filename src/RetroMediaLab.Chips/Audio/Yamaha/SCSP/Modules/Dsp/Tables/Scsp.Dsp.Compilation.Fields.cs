using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed partial class PortableEmitter
        {
            private static readonly Dynarec.StateField[] Fields = CreateFields();

            private static Dynarec.StateField[] CreateFields()
            {
                var fields = new Dynarec.StateField[Marshal.SizeOf<PortableContext>() / sizeof(uint)];
                for (int i = 0; i < fields.Length; i++)
                    fields[i] = new(i, i * sizeof(uint), Dynarec.DataType.I32);
                return fields;
            }
        }
    }
}
