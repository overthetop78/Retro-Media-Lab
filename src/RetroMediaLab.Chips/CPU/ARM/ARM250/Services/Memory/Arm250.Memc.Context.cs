using System.IO;
using Arm250MemcConstants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250MemcConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{

    private sealed partial class MemoryController
    {
        public int ContextSize => 12 + _ram.Length + Arm250MemcConstants.LogicalPageCount * 4 + Arm250MemcConstants.PhysicalPageCount * 5 + 55;

        public byte[] SaveContext()
        {
            using var stream = new MemoryStream(ContextSize);
            using var writer = new BinaryWriter(stream);
            writer.Write(0x4d454d01u);
            writer.Write(_ram.Length);
            writer.Write(_rom.Length);
            writer.Write(_ram);
            foreach (int slot in _logicalSlots) writer.Write(slot);
            foreach (uint word in _camWords) writer.Write(word);
            foreach (bool valid in _camValid) writer.Write(valid);
            writer.Write(Control);
            writer.Write(BootRomMapped);
            writer.Write(CursorEnabled);
            writer.Write(_bootLowSeen);
            writer.Write(_videoInit);
            writer.Write(_videoStart);
            writer.Write(_videoEnd);
            writer.Write(_videoPointer);
            writer.Write(_cursorInit);
            writer.Write(_cursorPointer);
            writer.Write(_soundStart);
            writer.Write(_soundEnd);
            writer.Write(_soundCurrentStart);
            writer.Write(_soundCurrentEnd);
            writer.Write(_soundPointer);
            writer.Write(_soundStartWritten);
            writer.Write(_soundEndWritten);
            writer.Write(_soundNextValid);
            writer.Write(_soundInterrupt);
            return stream.ToArray();
        }

        public bool CanLoadContext(ReadOnlySpan<byte> state) => ParseContext(state) is not null;

        public void LoadContext(ReadOnlySpan<byte> state)
        {
            var parsed = ParseContext(state) ?? throw new ArgumentException("Invalid MEMC context.", nameof(state));
            parsed._ram.CopyTo(_ram, 0);
            parsed._logicalSlots.CopyTo(_logicalSlots, 0);
            parsed._camWords.CopyTo(_camWords, 0);
            parsed._camValid.CopyTo(_camValid, 0);
            parsed._camLogical.CopyTo(_camLogical, 0);
            parsed._camPhysical.CopyTo(_camPhysical, 0);
            Control = parsed.Control;
            RefreshRamAddressing();
            BootRomMapped = parsed.BootRomMapped;
            CursorEnabled = parsed.CursorEnabled;
            _bootLowSeen = parsed._bootLowSeen;
            _videoInit = parsed._videoInit;
            _videoStart = parsed._videoStart;
            _videoEnd = parsed._videoEnd;
            _videoPointer = parsed._videoPointer;
            _cursorInit = parsed._cursorInit;
            _cursorPointer = parsed._cursorPointer;
            _soundStart = parsed._soundStart;
            _soundEnd = parsed._soundEnd;
            _soundCurrentStart = parsed._soundCurrentStart;
            _soundCurrentEnd = parsed._soundCurrentEnd;
            _soundPointer = parsed._soundPointer;
            _soundStartWritten = parsed._soundStartWritten;
            _soundEndWritten = parsed._soundEndWritten;
            _soundNextValid = parsed._soundNextValid;
            _soundInterrupt = parsed._soundInterrupt;
        }

        private MemoryController? ParseContext(ReadOnlySpan<byte> state)
        {
            if (state.Length != ContextSize) return null;
            try
            {
                using var stream = new MemoryStream(state.ToArray(), writable: false);
                using var reader = new BinaryReader(stream);
                if (reader.ReadUInt32() != 0x4d454d01u || reader.ReadInt32() != _ram.Length
                    || reader.ReadInt32() != _rom.Length) return null;
                var parsed = new MemoryController(_ram.Length, _rom);
                reader.BaseStream.ReadExactly(parsed._ram);
                int[] slots = new int[Arm250MemcConstants.LogicalPageCount];
                for (int i = 0; i < slots.Length; i++) slots[i] = reader.ReadInt32();
                for (int i = 0; i < parsed._camWords.Length; i++) parsed._camWords[i] = reader.ReadUInt32();
                for (int i = 0; i < parsed._camValid.Length; i++) parsed._camValid[i] = ReadContextFlag(reader);
                parsed.Control = reader.ReadUInt32();
                parsed.BootRomMapped = ReadContextFlag(reader);
                parsed.CursorEnabled = ReadContextFlag(reader);
                parsed._bootLowSeen = ReadContextFlag(reader);
                parsed._videoInit = reader.ReadUInt32();
                parsed._videoStart = reader.ReadUInt32();
                parsed._videoEnd = reader.ReadUInt32();
                parsed._videoPointer = reader.ReadUInt32();
                parsed._cursorInit = reader.ReadUInt32();
                parsed._cursorPointer = reader.ReadUInt32();
                parsed._soundStart = reader.ReadUInt32();
                parsed._soundEnd = reader.ReadUInt32();
                parsed._soundCurrentStart = reader.ReadUInt32();
                parsed._soundCurrentEnd = reader.ReadUInt32();
                parsed._soundPointer = reader.ReadUInt32();
                parsed._soundStartWritten = ReadContextFlag(reader);
                parsed._soundEndWritten = ReadContextFlag(reader);
                parsed._soundNextValid = ReadContextFlag(reader);
                parsed._soundInterrupt = ReadContextFlag(reader);
                if ((parsed.Control & ~Arm250MemcConstants.ControlMask) != 0) return null;
                if ((parsed._videoInit & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._videoStart & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._videoEnd & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._videoPointer & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._cursorInit & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._cursorPointer & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._soundStart & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._soundEnd & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._soundCurrentStart & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._soundCurrentEnd & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                if ((parsed._soundPointer & ~(Arm250MemcConstants.DmaAddressMask & ~15u)) != 0) return null;
                parsed.RebuildCam();
                for (int logical = 0; logical < slots.Length; logical++)
                {
                    int slot = slots[logical];
                    if (slot < Arm250MemcConstants.Unmapped || slot >= Arm250MemcConstants.PhysicalPageCount) return null;
                    if (slot >= 0 && (!parsed._camValid[slot] || parsed._camLogical[slot] != logical)) return null;
                    // Preserve the actual winner after writes to aliased CAM entries.
                    parsed._logicalSlots[logical] = slot;
                }
                return parsed;
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
        }

        private static bool ReadContextFlag(BinaryReader reader)
        {
            byte value = reader.ReadByte();
            if (value > 1) throw new InvalidDataException("Invalid MEMC flag.");
            return value != 0;
        }
    }

}
