using System.IO;
using Arm250VidcConstants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250VidcConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{

    private sealed partial class VideoController
    {
        public byte[] SaveContext()
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(0x56494401u);
            foreach (var value in _registers) writer.Write(value);
            foreach (var value in _palette) writer.Write(value);
            foreach (var value in _extendedPalette) writer.Write(value);
            foreach (var value in _stereo) writer.Write(value);
            writer.Write(_pixelClockPhase);
            writer.Write(_drawingWidth);
            writer.Write(_drawingHeight);
            writer.Write(_completedWidth);
            writer.Write(_completedHeight);
            writer.Write(_x);
            writer.Write(_line);
            writer.Write(_fieldPixels);
            writer.Write(_fieldParity);
            writer.Write(_videoBits);
            writer.Write(_cursorBits);
            writer.Write(_videoWordsFetched);
            writer.Write(_videoWordsTaken);
            writer.Write(_soundWordBytes);
            writer.Write(_soundChannel);
            writer.Write(_soundRemaining);
            writer.Write(_soundLeft);
            writer.Write(_soundRight);
            writer.Write(_videoWord);
            writer.Write(_cursorWord);
            writer.Write(_soundWord);
            writer.Write(_soundHeld);
            writer.Write(Frame);
            writer.Write(_audioLeftArea);
            writer.Write(_audioRightArea);
            writer.Write(_audioClocks);
            writer.Write(_horizontalProgrammed);
            writer.Write(_verticalProgrammed);
            writer.Write(VideoDmaRequest);
            writer.Write(CursorDmaRequest);
            writer.Write(SoundDmaRequest);
            writer.Write(Flyback);
            writer.Write(HighResolutionMonochrome);
            _videoFifo.WriteContext(writer);
            _cursorFifo.WriteContext(writer);
            _soundFifo.WriteContext(writer);
            writer.Write(_drawing); writer.Write(_completed);
            return stream.ToArray();
        }

        public bool CanLoadContext(ReadOnlySpan<byte> state) => ParseContext(state) is not null;

        public void LoadContext(ReadOnlySpan<byte> state)
        {
            var parsed = ParseContext(state) ?? throw new ArgumentException("Invalid VIDC context.", nameof(state));
            parsed._registers.CopyTo(_registers, 0);
            parsed._palette.CopyTo(_palette, 0);
            parsed._extendedPalette.CopyTo(_extendedPalette, 0);
            parsed._stereo.CopyTo(_stereo, 0);
            _pixelClockPhase = parsed._pixelClockPhase;
            _drawingWidth = parsed._drawingWidth;
            _drawingHeight = parsed._drawingHeight;
            _completedWidth = parsed._completedWidth;
            _completedHeight = parsed._completedHeight;
            _x = parsed._x;
            _line = parsed._line;
            _fieldPixels = parsed._fieldPixels;
            _fieldParity = parsed._fieldParity;
            _videoBits = parsed._videoBits;
            _cursorBits = parsed._cursorBits;
            _videoWordsFetched = parsed._videoWordsFetched;
            _videoWordsTaken = parsed._videoWordsTaken;
            _soundWordBytes = parsed._soundWordBytes;
            _soundChannel = parsed._soundChannel;
            _soundRemaining = parsed._soundRemaining;
            _soundLeft = parsed._soundLeft;
            _soundRight = parsed._soundRight;
            _videoWord = parsed._videoWord;
            _cursorWord = parsed._cursorWord;
            _soundWord = parsed._soundWord;
            _soundHeld = parsed._soundHeld;
            Frame = parsed.Frame;
            _audioLeftArea = parsed._audioLeftArea;
            _audioRightArea = parsed._audioRightArea;
            _audioClocks = parsed._audioClocks;
            _horizontalProgrammed = parsed._horizontalProgrammed;
            _verticalProgrammed = parsed._verticalProgrammed;
            VideoDmaRequest = parsed.VideoDmaRequest;
            CursorDmaRequest = parsed.CursorDmaRequest;
            SoundDmaRequest = parsed.SoundDmaRequest;
            Flyback = parsed.Flyback;
            HighResolutionMonochrome = parsed.HighResolutionMonochrome;
            _videoFifo.CopyContextFrom(parsed._videoFifo);
            _cursorFifo.CopyContextFrom(parsed._cursorFifo);
            _soundFifo.CopyContextFrom(parsed._soundFifo);
            _drawing = parsed._drawing; _completed = parsed._completed;
            RefreshTimings();
        }

        private static VideoController? ParseContext(ReadOnlySpan<byte> state)
        {
            const int maxWidth = ((int)Arm250VidcConstants.TimingMask + 1) * Arm250VidcConstants.HorizontalUnits * Arm250VidcConstants.PixelBytes;
            const int maxHeight = ((int)Arm250VidcConstants.TimingMask + 1) * Arm250VidcConstants.HorizontalUnits;
            if (state.Length < 4 || state.Length > (long)maxWidth * maxHeight * Arm250VidcConstants.PixelBytes * 2 + 4096) return null;
            try
            {
                using var stream = new MemoryStream(state.ToArray(), writable: false);
                using var reader = new BinaryReader(stream);
                if (reader.ReadUInt32() != 0x56494401u) return null;
                var parsed = new VideoController();
                for (int i = 0; i < parsed._registers.Length; i++) parsed._registers[i] = reader.ReadUInt32();
                for (int i = 0; i < parsed._palette.Length; i++) parsed._palette[i] = reader.ReadInt32();
                for (int i = 0; i < parsed._extendedPalette.Length; i++) parsed._extendedPalette[i] = reader.ReadInt32();
                for (int i = 0; i < parsed._stereo.Length; i++) parsed._stereo[i] = reader.ReadByte();
                parsed._pixelClockPhase = reader.ReadInt32();
                parsed._drawingWidth = reader.ReadInt32();
                parsed._drawingHeight = reader.ReadInt32();
                parsed._completedWidth = reader.ReadInt32();
                parsed._completedHeight = reader.ReadInt32();
                parsed._x = reader.ReadInt32();
                parsed._line = reader.ReadInt32();
                parsed._fieldPixels = reader.ReadInt32();
                parsed._fieldParity = reader.ReadInt32();
                parsed._videoBits = reader.ReadInt32();
                parsed._cursorBits = reader.ReadInt32();
                parsed._videoWordsFetched = reader.ReadInt32();
                parsed._videoWordsTaken = reader.ReadInt32();
                parsed._soundWordBytes = reader.ReadInt32();
                parsed._soundChannel = reader.ReadInt32();
                parsed._soundRemaining = reader.ReadInt32();
                parsed._soundLeft = reader.ReadInt32();
                parsed._soundRight = reader.ReadInt32();
                parsed._videoWord = reader.ReadUInt32();
                parsed._cursorWord = reader.ReadUInt32();
                parsed._soundWord = reader.ReadUInt32();
                parsed._soundHeld = reader.ReadByte();
                parsed.Frame = reader.ReadInt64();
                parsed._audioLeftArea = reader.ReadInt64();
                parsed._audioRightArea = reader.ReadInt64();
                parsed._audioClocks = reader.ReadInt64();
                parsed._horizontalProgrammed = ReadContextFlag(reader);
                parsed._verticalProgrammed = ReadContextFlag(reader);
                parsed.VideoDmaRequest = ReadContextFlag(reader);
                parsed.CursorDmaRequest = ReadContextFlag(reader);
                parsed.SoundDmaRequest = ReadContextFlag(reader);
                parsed.Flyback = ReadContextFlag(reader);
                parsed.HighResolutionMonochrome = ReadContextFlag(reader);
                parsed._videoFifo.ReadContext(reader);
                parsed._cursorFifo.ReadContext(reader);
                parsed._soundFifo.ReadContext(reader);
                parsed.RefreshTimings();
                if (parsed._pixelClockPhase < 0 || parsed._pixelClockPhase >= 6
                    || parsed._x < 0 || parsed._x > ((int)Arm250VidcConstants.TimingMask + 1) * Arm250VidcConstants.HorizontalUnits
                    || parsed._line < 0 || parsed._line > (int)Arm250VidcConstants.TimingMask + 1
                    || parsed._fieldPixels < 0 || parsed._fieldPixels > ((int)Arm250VidcConstants.TimingMask + 1) * ((int)Arm250VidcConstants.TimingMask + 1) * Arm250VidcConstants.HorizontalUnits + (int)Arm250VidcConstants.TimingMask * Arm250VidcConstants.HorizontalUnits
                    || parsed._fieldParity is < 0 or > 1 || parsed.Frame < 0
                    || parsed._videoBits is < -7 or > 32 || parsed._cursorBits is < 0 or > 32
                    || parsed._videoWordsFetched < 0 || parsed._videoWordsTaken < 0
                    || parsed._soundWordBytes is < 0 or > 4 || parsed._soundChannel is < 0 or >= Arm250VidcConstants.StereoChannels
                    || parsed._soundRemaining <= 0 || parsed._soundRemaining > ((int)Arm250VidcConstants.SoundFrequencyMask + Arm250VidcConstants.SoundPeriodOffset) * Arm250VidcConstants.SoundClockDivider
                    || parsed._audioClocks < 0) return null;
                foreach (byte position in parsed._stereo) if (position > Arm250VidcConstants.StereoPositionMask) return null;
                parsed._drawing = ReadContextSurface(reader, parsed._drawingWidth, parsed._drawingHeight);
                parsed._completed = ReadContextSurface(reader, parsed._completedWidth, parsed._completedHeight);
                return stream.Position == stream.Length ? parsed : null;
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
        }

        private static byte[] ReadContextSurface(BinaryReader reader, int width, int height)
        {
            int maxWidth = ((int)Arm250VidcConstants.TimingMask + 1) * Arm250VidcConstants.HorizontalUnits * Arm250VidcConstants.PixelBytes;
            int maxHeight = ((int)Arm250VidcConstants.TimingMask + 1) * Arm250VidcConstants.HorizontalUnits;
            long size = (long)width * height * Arm250VidcConstants.PixelBytes;
            if (width <= 0 || width > maxWidth || height <= 0 || height > maxHeight
                || size > reader.BaseStream.Length - reader.BaseStream.Position)
                throw new InvalidDataException("Invalid VIDC surface.");
            byte[] surface = new byte[(int)size]; reader.BaseStream.ReadExactly(surface); return surface;
        }

        private static bool ReadContextFlag(BinaryReader reader)
        {
            byte value = reader.ReadByte();
            if (value > 1) throw new InvalidDataException("Invalid VIDC flag.");
            return value != 0;
        }
    }

}
