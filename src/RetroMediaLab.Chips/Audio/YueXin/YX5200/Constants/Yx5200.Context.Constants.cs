namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private static class Yx5200ContextConstants
    {
        internal const int NativeSize = 22;
        internal const int SamplePositionOffset = NativeSize;
        internal const int LegacySize = NativeSize + sizeof(ulong);
        internal const uint Magic = 0x32355859;
        internal const int Version = 1;
        internal const int VersionOffset = sizeof(uint);
        internal const int SizeOffset = VersionOffset + sizeof(int);
        internal const int HeaderSize = SizeOffset + sizeof(int);
        internal const int PlaybackStateOffset = HeaderSize + LegacySize;
        internal const int TxCycleOffset = PlaybackStateOffset + 1;
        internal const int TxByteOffset = TxCycleOffset + 1;
        internal const int TxCountOffset = TxByteOffset + 1;
        internal const int DeviceOffset = TxCountOffset + sizeof(int);
        internal const int KindOffset = DeviceOffset + 1;
        internal const int FolderOffset = KindOffset + 1;
        internal const int ModeOffset = FolderOffset + sizeof(ushort);
        internal const int RandomSeedOffset = ModeOffset + 1;
        internal const int BackgroundFlagOffset = RandomSeedOffset + sizeof(int);
        internal const int BackgroundKindOffset = BackgroundFlagOffset + 1;
        internal const int BackgroundFolderOffset = BackgroundKindOffset + 1;
        internal const int BackgroundIndexOffset = BackgroundFolderOffset + sizeof(ushort);
        internal const int BackgroundModeOffset = BackgroundIndexOffset + sizeof(ushort);
        internal const int BackgroundLoopOffset = BackgroundModeOffset + 1;
        internal const int BackgroundPositionOffset = BackgroundLoopOffset + 1;
        internal const int EqualizerOffset = BackgroundPositionOffset + sizeof(ulong);
        internal const int AmplifierEnabledOffset = EqualizerOffset + 1;
        internal const int AmplifierGainOffset = AmplifierEnabledOffset + 1;
        internal const int AdKey1Offset = AmplifierGainOffset + 1;
        internal const int AdKey2Offset = AdKey1Offset + 1;
        internal const int KeyModeOffset = AdKey2Offset + 1;
        internal const int RemotePendingOffset = KeyModeOffset + 1;
        internal const int RemoteNumberOffset = RemotePendingOffset + 1;
        internal const int Size = RemoteNumberOffset + sizeof(ushort);
        internal const int RxCycleOffset = 0;
        internal const int RxCounterOffset = 1;
        internal const int RxBufferOffset = 2;
        internal const int PlaybackEnabledOffset = 12;
        internal const int PlaybackLoopOffset = 13;
        internal const int PlaybackVolumeOffset = 14;
        internal const int AudioEnabledOffset = 15;
        internal const int TrackIndexOffset = 16;
        internal const int PreviousLeftOffset = 18;
        internal const int PreviousRightOffset = 20;
    }
}
