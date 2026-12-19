namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitStateLoad(int offset, Location result)
        {
            LoadGeneral(Context, FrameOffsets.State, StateScratch, IntPtr.Size);
            if (result.IsVector)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                LoadVector(StateScratch, offset, destination, result.Type);
                WriteVector(result, destination);
            }
            else
            {
                Arm64.Register destination = result.Kind == LocationKind.Register
                    ? (Arm64.Register)result.Register : Arm64.Register.X0;
                LoadGeneral(StateScratch, offset, destination, Bytes(result.Type));
                WriteGeneral(result, destination);
            }
        }

        private void EmitStateStore(int offset, Location source)
        {
            if (source.IsVector)
            {
                int value = ReadVector(source, VectorScratch);
                LoadGeneral(Context, FrameOffsets.State, StateScratch, IntPtr.Size);
                StoreVector(value, StateScratch, offset, source.Type);
            }
            else
            {
                Arm64.Register value = ReadGeneral(source, Arm64.Register.X0);
                LoadGeneral(Context, FrameOffsets.State, StateScratch, IntPtr.Size);
                StoreGeneral(value, StateScratch, offset, Bytes(source.Type));
            }
        }
    }
}
