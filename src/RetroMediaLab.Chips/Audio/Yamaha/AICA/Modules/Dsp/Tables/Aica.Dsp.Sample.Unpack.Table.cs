namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private static class SampleUnpackTable
    {
        internal static readonly int[] Values = Create();
        internal static nint Address
        {
            get { fixed (int* values = Values) return (nint)values; }
        }

        private static int[] Create()
        {
            var values = GC.AllocateArray<int>(ushort.MaxValue + 1, pinned: true);
            for (int value = 0; value < values.Length; value++)
                values[value] = UnpackValue((ushort)value);
            return values;
        }
    }
}
