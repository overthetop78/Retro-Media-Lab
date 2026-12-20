using System.IO;
using Arm250IocConstants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250IocConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{

    private sealed partial class IoController
    {
        public const int ContextSize = 4 + Arm250IocConstants.TimerCount * 8 + 22;

        public byte[] SaveContext()
        {
            using var stream = new MemoryStream(ContextSize);
            using var writer = new BinaryWriter(stream);
            writer.Write(0x494f4301u);
            foreach (var value in _timerReload) writer.Write(value);
            foreach (var value in _timerRemaining) writer.Write(value);
            foreach (var value in _timerLatched) writer.Write(value);
            writer.Write(_control);
            writer.Write(_controlInputs);
            writer.Write(_irqA);
            writer.Write(_irqB);
            writer.Write(_fiq);
            writer.Write(_maskA);
            writer.Write(_maskB);
            writer.Write(_maskFiq);
            writer.Write(_fallingPin);
            writer.Write(_risingPin);
            writer.Write(_receiveData);
            writer.Write(_receiveShift);
            writer.Write(_receiveRemaining);
            writer.Write(_receiveSignalled);
            writer.Write(_transmitData);
            writer.Write(_transmitRemaining);
            return stream.ToArray();
        }

        public bool CanLoadContext(ReadOnlySpan<byte> state) => ParseContext(state) is not null;

        public void LoadContext(ReadOnlySpan<byte> state)
        {
            var parsed = ParseContext(state) ?? throw new ArgumentException("Invalid IOC context.", nameof(state));
            parsed._timerReload.CopyTo(_timerReload, 0);
            parsed._timerRemaining.CopyTo(_timerRemaining, 0);
            parsed._timerLatched.CopyTo(_timerLatched, 0);
            _control = parsed._control;
            _controlInputs = parsed._controlInputs;
            _irqA = parsed._irqA;
            _irqB = parsed._irqB;
            _fiq = parsed._fiq;
            _maskA = parsed._maskA;
            _maskB = parsed._maskB;
            _maskFiq = parsed._maskFiq;
            _fallingPin = parsed._fallingPin;
            _risingPin = parsed._risingPin;
            _receiveData = parsed._receiveData;
            _receiveShift = parsed._receiveShift;
            _receiveRemaining = parsed._receiveRemaining;
            _receiveSignalled = parsed._receiveSignalled;
            _transmitData = parsed._transmitData;
            _transmitRemaining = parsed._transmitRemaining;
        }

        private static IoController? ParseContext(ReadOnlySpan<byte> state)
        {
            if (state.Length != ContextSize) return null;
            try
            {
                using var stream = new MemoryStream(state.ToArray(), writable: false);
                using var reader = new BinaryReader(stream);
                if (reader.ReadUInt32() != 0x494f4301u) return null;
                var parsed = new IoController();
                for (int i = 0; i < Arm250IocConstants.TimerCount; i++) parsed._timerReload[i] = reader.ReadUInt16();
                for (int i = 0; i < Arm250IocConstants.TimerCount; i++) parsed._timerRemaining[i] = reader.ReadInt32();
                for (int i = 0; i < Arm250IocConstants.TimerCount; i++) parsed._timerLatched[i] = reader.ReadUInt16();
                parsed._control = reader.ReadByte();
                parsed._controlInputs = reader.ReadByte();
                parsed._irqA = reader.ReadByte();
                parsed._irqB = reader.ReadByte();
                parsed._fiq = reader.ReadByte();
                parsed._maskA = reader.ReadByte();
                parsed._maskB = reader.ReadByte();
                parsed._maskFiq = reader.ReadByte();
                parsed._fallingPin = ReadContextFlag(reader);
                parsed._risingPin = ReadContextFlag(reader);
                parsed._receiveData = reader.ReadByte();
                parsed._receiveShift = reader.ReadByte();
                parsed._receiveRemaining = reader.ReadInt32();
                parsed._receiveSignalled = ReadContextFlag(reader);
                parsed._transmitData = reader.ReadByte();
                parsed._transmitRemaining = reader.ReadInt32();
                if ((parsed._controlInputs & ~Arm250IocConstants.ControlPins) != 0
                    || parsed._receiveRemaining < 0 || parsed._transmitRemaining < 0
                    || parsed._receiveRemaining > 65536 * Arm250IocConstants.SerialTicksPerHalfBit * Arm250IocConstants.SerialFrameHalfBits
                    || parsed._transmitRemaining > 65536 * Arm250IocConstants.SerialTicksPerHalfBit * Arm250IocConstants.SerialFrameHalfBits) return null;
                foreach (int remaining in parsed._timerRemaining)
                    if (remaining < 0 || remaining > 65536) return null;
                return parsed;
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
        }

        private static bool ReadContextFlag(BinaryReader reader)
        {
            byte value = reader.ReadByte();
            if (value > 1) throw new InvalidDataException("Invalid IOC flag.");
            return value != 0;
        }
    }

}
