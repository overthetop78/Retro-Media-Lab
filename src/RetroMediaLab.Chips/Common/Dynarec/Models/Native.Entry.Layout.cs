namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal readonly record struct SavedRegister(int Register, int DwarfRegister, int CfaOffset, int Bytes, bool Vector);
    internal sealed record EntryLayout(
        Target Target, int StackBytes, int FrameBytes, int ContextRegister, int ScratchRegister,
        int[] GeneralRegisters, int[] VectorRegisters, SavedRegister[] Saved)
    {
        internal static EntryLayout For(Target target) => For(target, compactEntry: false);

        internal static EntryLayout For(Target target, bool compactEntry)
        {
            if (compactEntry &&
                (target.Architecture != Architecture.X64 ||
                 target.Convention != CallingConvention.WindowsX64))
                throw new ArgumentException(AbiErrors.Platform);
            Abi abi = target.Abi;
            var saved = new List<SavedRegister>();
            switch (target.Architecture)
            {
                case Architecture.X86:
                {
                    int[] general = [3, 5, 6, 7];
                    for (int i = 0; i < general.Length; i++)
                        saved.Add(new(general[i], general[i], checked((i + 2) * sizeof(uint)), sizeof(uint), false));
                    int stack = abi.CallStackBytesForPayload(2 * sizeof(uint), general.Length * sizeof(uint));
                    return new(target, stack, checked(sizeof(uint) + general.Length * sizeof(uint) + stack),
                        6, 7, general, [], saved.ToArray());
                }
                case Architecture.X64:
                {
                    bool windows = target.Convention == CallingConvention.WindowsX64;
                    int[] general = windows ? [3, 5, 6, 7, 12, 13, 14, 15] : [3, 5, 12, 13, 14, 15];
                    int[] vectors = windows && !compactEntry
                        ? Enumerable.Range(6, 10).ToArray() : [];
                    int stack = abi.CallStackBytesForPayload(
                        checked(abi.ShadowBytes + vectors.Length * 2 * sizeof(ulong)),
                        general.Length * sizeof(ulong));
                    int frame = checked(sizeof(ulong) + general.Length * sizeof(ulong) + stack);
                    for (int i = 0; i < general.Length; i++)
                        saved.Add(new(general[i], X64Dwarf(general[i]), checked((i + 2) * sizeof(ulong)), sizeof(ulong), false));
                    for (int i = 0; i < vectors.Length; i++)
                        saved.Add(new(vectors[i], 17 + vectors[i],
                            checked(frame - abi.ShadowBytes - i * 2 * sizeof(ulong)), 2 * sizeof(ulong), true));
                    return new(target, stack, frame, 15, 14, general, vectors, saved.ToArray());
                }
                case Architecture.Arm64:
                {
                    int[] general = Enumerable.Range(19, 10).ToArray();
                    int[] vectors = Enumerable.Range(8, 8).ToArray();
                    int saves = checked((general.Length + vectors.Length) * sizeof(ulong));
                    int frame = checked(saves + 2 * sizeof(ulong));
                    for (int i = 0; i < general.Length; i++)
                        saved.Add(new(general[i], general[i], saves - i * sizeof(ulong), sizeof(ulong), false));
                    for (int i = 0; i < vectors.Length; i++)
                        saved.Add(new(vectors[i], 64 + vectors[i],
                            vectors.Length * sizeof(ulong) - i * sizeof(ulong), sizeof(ulong), true));
                    saved.Add(new(29, 29, frame, sizeof(ulong), false));
                    saved.Add(new(30, 30, frame - sizeof(ulong), sizeof(ulong), false));
                    return new(target, 0, frame, 28, 27, general, vectors, saved.ToArray());
                }
                default:
                    throw new PlatformNotSupportedException(AbiErrors.Platform);
            }
        }

        private static int X64Dwarf(int register) => register switch
        {
            0 => 0, 1 => 2, 2 => 1, 3 => 3, 4 => 7, 5 => 6, 6 => 4, 7 => 5,
            >= 8 and <= 15 => register,
            _ => throw new ArgumentOutOfRangeException(nameof(register))
        };
    }
}
