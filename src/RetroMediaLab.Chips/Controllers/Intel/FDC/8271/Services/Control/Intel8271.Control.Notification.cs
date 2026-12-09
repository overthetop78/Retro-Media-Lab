namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private int _notificationDepth;
    private bool _notificationFlushing;

    private bool _pendingDriveNotification;
    private bool _pendingInterruptNotification;
    private bool _pendingWriteDataNotification;

    private void BeginTransition()
    {
        _notificationDepth++;
    }

    private void EndTransition()
    {
        if (--_notificationDepth == 0)
            FlushNotifications();
    }

    private void NotifyDriveChanged()
    {
        if (_notificationDepth != 0 ||
            _notificationFlushing)
        {
            _pendingDriveNotification = true;
            return;
        }

        DriveSignalsChanged?.Invoke();
    }

    private void NotifyInterruptChanged()
    {
        if (_notificationDepth != 0 ||
            _notificationFlushing)
        {
            _pendingInterruptNotification = true;
            return;
        }

        NmiChanged?.Invoke(Nmi);
    }

    private void NotifyWriteDataChanged()
    {
        // Serial edges outside a critical transition must remain observable during a flush.
        if (_notificationDepth != 0)
        {
            _pendingWriteDataNotification = true;
            return;
        }

        WriteDataChanged?.Invoke(_writeData);
    }

    private void FlushNotifications()
    {
        if (_notificationFlushing)
            return;

        _notificationFlushing = true;

        try
        {
            while (_pendingWriteDataNotification ||
                   _pendingDriveNotification ||
                   _pendingInterruptNotification)
            {
                if (_pendingWriteDataNotification)
                {
                    _pendingWriteDataNotification = false;
                    WriteDataChanged?.Invoke(_writeData);
                }

                if (_pendingDriveNotification)
                {
                    _pendingDriveNotification = false;
                    DriveSignalsChanged?.Invoke();
                }

                if (_pendingInterruptNotification)
                {
                    _pendingInterruptNotification = false;
                    NmiChanged?.Invoke(Nmi);
                }
            }
        }
        finally
        {
            _notificationFlushing = false;
        }
    }
}
