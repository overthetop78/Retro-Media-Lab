using RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;
using RetroMediaLab.Emulation.Interfaces;
using Arm250BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Hardware.Arm250.Constants.Arm250BoardConstants;
using Wd1770DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Hardware.Arm250.Services;

internal sealed partial class Arm250FloppyDrive
{
    private readonly Func<int,IEmulationDiskImage?> _images;
    private readonly IArm250Io _ioc;
    private Upc82C711 _superIo=null!;
    private readonly int[] _cylinders=new int[4];
    private readonly int[] _rotation=new int[4];
    private readonly bool[] _changed=[true,true,true,true];
    private readonly long[] _seeks=new long[4];
    internal int MechanicalSpeedPercent { get; set; } = 100;
    private bool _window;
    private bool _index;
    private bool[]? _track;
    private IEmulationDiskImage? _trackImage;
    private int _trackCylinder=-1,_trackHead=-1,_trackCellTicks;
    private bool _trackMfm;
    private static readonly IReadOnlyDictionary<string,int> MfmAttributes=new Dictionary<string,int>
        {[Wd1770DriveConstants.MfmPhysicalLayout]=1,[RetroMediaLab.Emulation.Constants.EmulationDiskEncoding.RequireCompletePhysicalTrack]=1};
    private static readonly IReadOnlyDictionary<string,int> FmAttributes=new Dictionary<string,int>
        {[Wd1770DriveConstants.FmPhysicalLayout]=1,[RetroMediaLab.Emulation.Constants.EmulationDiskEncoding.RequireCompletePhysicalTrack]=1};

    internal Arm250FloppyDrive(Func<int,IEmulationDiskImage?> images,IArm250Io ioc){_images=images;_ioc=ioc;}
    internal void Connect(Upc82C711 superIo)
    {
        _superIo=superIo;
        superIo.DiskChanged=unit=>_changed[unit];
        superIo.DriveControlChanged=ControlsChanged;
        superIo.FloppyWriteEnableChanged=CaptureWriteEnable;
        superIo.FloppyWriteDataChanged=CaptureWriteData;
    }
    internal byte Status(int unit)
    {
        // The PC drive interface has no READY pin; readiness is determined by INDEX in software.
        if(unit!=0)return 0x60;
        return (byte)(0x28|(_cylinders[unit]==0?0x10:0)|(_images(unit)?.IsReadOnly!=false?0x40:0));
    }
    internal void Step(int unit,int direction)
    {
        if(unit!=0)return;
        _cylinders[unit]=Math.Clamp(_cylinders[unit]+direction,0,Arm250BoardConstants.Cylinders-1);
        _seeks[unit]++;
        if(_images(unit) is {} image){_changed[unit]=false;image.Mechanics.Seek(_cylinders[unit],_superIo.FloppyHead);}
        _track=null;
    }
    internal void BeforeReset(){PrepareEvent();PublishWriteWindow(NowNanoseconds);}
    internal void BeforeMediaChange(int unit)
    {
        if(_writingImage is not null && _writingUnit==unit)PublishWriteWindow(NowNanoseconds);
    }
    internal void MediaChanged(int unit){_changed[unit]=true;_track=null;ControlsChanged();}
    internal bool Motor(int unit)=>_superIo.MotorEnabled(unit);
    internal bool Active(int unit)=>_superIo.SelectedDrive==unit && _superIo.FloppyActive;
    internal bool Reading(int unit)=>Active(unit)&&_superIo.FloppyReading;
    internal bool Writing(int unit)=>Active(unit)&&_superIo.FloppyWriting;
    internal long SeekSteps(int unit)=>_seeks[unit];
    internal long ReadBytes(int unit)=>_superIo.FloppyReadBytes(unit);
    internal long WrittenBytes(int unit)=>_superIo.FloppyWrittenBytes(unit);
    private void ControlsChanged()
    {
        int unit=_superIo.SelectedDrive;
        if(_writingImage is not null && (_writingUnit!=unit || !Motor(unit)))PublishWriteWindow(NowNanoseconds);
        for(int i=0;i<4;i++)_images(i)?.Mechanics.SetMotor(Motor(i));
        UpdateIndex();
        if(Motor(unit)&&_superIo.FloppyWriteEnable&&_writingImage is null){PrepareEvent();CaptureWriteEnable(CoreHalfClocks,true);}
    }
    private void UpdateIndex()
    {
        int unit=_superIo.SelectedDrive;
        bool index=Motor(unit)&&_images(unit) is not null&&_rotation[unit]<Arm250BoardConstants.IndexTicks;
        if(index==_index)return;
        _index=index;_superIo.FloppySetIndex(index);_ioc.SetFallingInput(!index);
    }
    private bool[] Track(int cellTicks)
    {
        int unit=_superIo.SelectedDrive,head=_superIo.FloppyHead,cylinder=_cylinders[unit];
        var image=_images(unit)!;bool mfm=_superIo.FloppyMfm;
        if(_track is not null && ReferenceEquals(image,_trackImage)&&cylinder==_trackCylinder&&head==_trackHead&&cellTicks==_trackCellTicks&&mfm==_trackMfm)return _track;
        var cells=new bool[Arm250BoardConstants.RevolutionTicks/cellTicks];
        if(cylinder<image.Cylinders && head<image.Heads)
        {
            uint cellNs=(uint)((long)cellTicks*1_000_000_000/Arm250BoardConstants.ReferenceClockHz);
            var revolution=image.ReadTrack(cylinder,head,mfm?Wd1770DriveConstants.MfmEncoding:Wd1770DriveConstants.FmEncoding,cellNs,Arm250BoardConstants.RevolutionNanoseconds,mfm?MfmAttributes:FmAttributes).Revolutions[0];
            ulong ns=0;
            foreach(uint interval in revolution.FluxIntervalsNanoseconds)
            {
                ns+=interval;if(ns>Arm250BoardConstants.RevolutionNanoseconds)break;
                // Recover the nearest nominal cell boundary; precompensation shifts
                // a flux edge within the cell, not to the adjacent encoded bit.
                ulong boundary=(ns+cellNs/2)/cellNs;
                if(boundary!=0 && boundary<=(ulong)cells.Length)cells[(int)boundary-1]=true;
            }
        }
        _track=cells;_trackImage=image;_trackCylinder=cylinder;_trackHead=head;_trackCellTicks=cellTicks;_trackMfm=mfm;
        return cells;
    }
}
