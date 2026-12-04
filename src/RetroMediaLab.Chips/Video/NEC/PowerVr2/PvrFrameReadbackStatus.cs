namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;

// Request acceptance and completion of an older frame are independent.
// GPU errors are propagated as exceptions, never represented as acceptance.
[Flags]
public enum PvrFrameReadbackStatus
{
    Unsupported = 0,
    RequestAccepted = 1,
    FrameReady = 2,
    RequestRejected = 4,
    Backpressured = 8
}
