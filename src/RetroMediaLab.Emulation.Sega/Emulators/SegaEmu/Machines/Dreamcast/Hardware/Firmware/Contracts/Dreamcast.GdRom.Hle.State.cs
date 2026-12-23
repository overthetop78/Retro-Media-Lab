using System.IO;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleContracts;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed unsafe partial class DreamcastGdRomHle
{
    private sealed class State
    {
        internal uint LastRequestId = uint.MaxValue;
        internal uint NextRequestId = 2;
        internal ReturnValue Status = ReturnValue.GDC_OK;
        internal Command Command = Command.GDCC_NONE;
        internal readonly uint[] Params = new uint[CommandWordCount];
        internal readonly uint[] Result = new uint[CommandWordCount];
        internal uint CurrentSector;
        internal uint MultiReadSector;
        internal uint MultiReadOffset;
        internal uint MultiReadCount;
        internal uint MultiReadTotal;
        internal uint MultiCallback;
        internal uint MultiCallbackArg;
        internal bool DmaTransferEnded;
        internal ulong TransferEndTime;

        internal void Serialize(BinaryWriter writer)
        {
            writer.Write(LastRequestId);
            writer.Write(NextRequestId);
            writer.Write((int)Status);
            writer.Write((uint)Command);
            foreach (uint value in Params)
                writer.Write(value);
            foreach (uint value in Result)
                writer.Write(value);
            writer.Write(CurrentSector);
            writer.Write(MultiReadSector);
            writer.Write(MultiReadOffset);
            writer.Write(MultiReadCount);
            writer.Write(MultiReadTotal);
            writer.Write(MultiCallback);
            writer.Write(MultiCallbackArg);
            writer.Write(DmaTransferEnded);
            writer.Write(TransferEndTime);
        }

        internal void Deserialize(BinaryReader reader)
        {
            LastRequestId = reader.ReadUInt32();
            NextRequestId = reader.ReadUInt32();
            Status = (ReturnValue)reader.ReadInt32();
            Command = (Command)reader.ReadUInt32();
            for (int i = 0; i < Params.Length; i++)
                Params[i] = reader.ReadUInt32();
            for (int i = 0; i < Result.Length; i++)
                Result[i] = reader.ReadUInt32();
            CurrentSector = reader.ReadUInt32();
            MultiReadSector = reader.ReadUInt32();
            MultiReadOffset = reader.ReadUInt32();
            MultiReadCount = reader.ReadUInt32();
            MultiReadTotal = reader.ReadUInt32();
            MultiCallback = reader.ReadUInt32();
            MultiCallbackArg = reader.ReadUInt32();
            DmaTransferEnded = reader.ReadBoolean();
            TransferEndTime = reader.ReadUInt64();
        }
    }
}
