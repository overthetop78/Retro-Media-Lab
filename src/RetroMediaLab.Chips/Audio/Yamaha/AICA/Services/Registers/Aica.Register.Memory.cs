namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe class AicaRegisterMemory
{
    internal static T Read<T>(byte* array, uint address) where T : unmanaged =>
        *(T*)(array + (address & ~((uint)sizeof(T) - 1)));

    internal static void Write<T>(byte* array, uint address, T data) where T : unmanaged =>
        *(T*)(array + (address & ~((uint)sizeof(T) - 1))) = data;
}
