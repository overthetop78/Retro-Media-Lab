namespace RetroMediaLab.MediaEngine.Constants;

/// <summary>Invariant stored and user-data dimensions for supported optical sector modes.</summary>
public static class OpticalSectorConstants
{
    public const int Data2048Size = 2048;
    public const int Mode2Data2336Size = 2336;
    public const int Mode2Form1DataSize = 2048;
    public const int Mode2Form2DataSize = 2324;
    public const int RawSectorSize = 2352;
    public const int Mode1RawUserDataOffset = 16;
    public const int Mode1RawUserDataLength = 2048;
    public const int Mode2RawUserDataOffset = 16;
    public const int Mode2RawUserDataLength = 2336;
    public const int AudioSectorSize = 2352;
    public const int SubchannelSize = 96;
    public const int Q16SubchannelSize = 16;
    public const int XaSubheaderSize = 8;
    public const byte XaForm2Mask = 0x20;
    public const string StereoSamplesRequired = "Stereo samples are required.";
    public const int RawSectorWithSubchannelsSize = RawSectorSize + SubchannelSize;
    public const int XaRawDataOffset = Mode2RawUserDataOffset + XaSubheaderSize;
    public const int XaDataAndParitySize = RawSectorSize - XaRawDataOffset;
    public const int CdLeadInSectors = 150;
    public const int CdFramesPerSecond = 75;
    public const int CdSecondsPerMinute = 60;
    public const int CdMaximumTrackNumber = 99;
    public const int AudioFramesPerSector = 588;
    public const int AudioChannels = 2;
    public const int AudioBytesPerSample = sizeof(short);
    public const int AudioBytesPerFrame = AudioChannels * AudioBytesPerSample;
    public const int SubchannelCount = 8;
}
