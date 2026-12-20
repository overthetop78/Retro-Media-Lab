using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Constants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    private byte _parallelData;
    private byte _parallelControl;

    public Func<byte>? ParallelInput { get; set; }
    public Func<byte>? ParallelStatus { get; set; }
    public Action<byte, byte>? ParallelOutputChanged { get; set; }
    public byte ParallelDataLatch => _parallelData;
    public byte ParallelControlLatch => _parallelControl;

    public void RestoreParallelContext(byte data, byte control)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(control, Upc82C711ParallelConstants.ControlMask);
        _parallelData = data;
        _parallelControl = control;
    }

    public void ResetParallel() => _parallelData = _parallelControl = 0;

    private byte ReadParallel(int register) => register switch
    {
        Upc82C711ParallelConstants.DataRegister =>
            (_parallelControl & Upc82C711ParallelConstants.InputDirection) != 0
                ? ParallelInput?.Invoke() ?? Upc82C711ParallelConstants.OpenBus : _parallelData,
        Upc82C711ParallelConstants.StatusRegister => ParallelStatus?.Invoke() ?? Upc82C711ParallelConstants.OpenBus,
        Upc82C711ParallelConstants.ControlRegister => _parallelControl,
        _ => Upc82C711ParallelConstants.OpenBus
    };

    private void WriteParallel(int register, byte value)
    {
        if (register == Upc82C711ParallelConstants.DataRegister)
            _parallelData = value;
        else if (register == Upc82C711ParallelConstants.ControlRegister)
            _parallelControl = (byte)(value & Upc82C711ParallelConstants.ControlMask);

        if (register is Upc82C711ParallelConstants.DataRegister or Upc82C711ParallelConstants.ControlRegister)
            ParallelOutputChanged?.Invoke(_parallelData, _parallelControl);
    }
}
