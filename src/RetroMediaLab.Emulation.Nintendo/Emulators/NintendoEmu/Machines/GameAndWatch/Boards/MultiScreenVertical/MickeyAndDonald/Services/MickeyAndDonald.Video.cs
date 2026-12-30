using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald;
internal sealed partial class MickeyAndDonaldBoard
{
    private void RenderVideo()
    {
        if(!_dirty)return;_display.Begin();_display.Show("Inlay");
        var clock=_mode is MickeyAndDonaldMode.Clock or MickeyAndDonaldMode.SettingClock or MickeyAndDonaldMode.SettingAlarm;
        var seconds=_mode==MickeyAndDonaldMode.SettingAlarm||clock&&(_panel&1)!=0?_alarmSeconds:_clockSeconds;
        var value=clock?(seconds/3600%12==0?12:seconds/3600%12)*100+seconds/60%60:_mode==MickeyAndDonaldMode.BestScore?(_gameB?_bestB:_bestA):_score;
        if(!_doubleScore||_clockFrames<30||clock)for(var d=0;d<4;d++){if(clock||d==0||value>0)_display.Show("digit"+d,(value%10).ToString(System.Globalization.CultureInfo.InvariantCulture));value/=10;}
        if(clock){_display.Show("colon");_display.Show(seconds<43200?"AM":"PM");}else _display.Show(_gameB?"GameB":"GameA");
        if(_alarmEnabled)_display.Show("alarm1");if(_alarmFrames>0)_display.Show(_alarmFrames%60<30?"alarm2":"alarm3");
        if(_mickey>0)_display.Show("mickey"+_mickey);
        var donald=_mode==MickeyAndDonaldMode.Miss&&_missStep>=6?((_missStep&1)==0?4:5):_donald;
        if(_mode!=MickeyAndDonaldMode.Miss||_missStep>=6||(_missStep&1)!=0)_display.Show("donald"+donald);
        _display.Show("goofy0");_display.Show("goofy"+_goofyPose);if(_mickey==1)_display.Show("goofy"+(_goofyPose+2));
        for(var i=1;i<=15;i++)if(_hose[i])_display.Show("hose"+i.ToString("X",System.Globalization.CultureInfo.InvariantCulture));
        if(_leak!=0&&_leakPose>0)_display.Show("leak"+(_leak/6+1)+_leakPose);
        for(var c=1;c<=3;c++)
        {
            for(var row=1;row<=6;row++){if(_water[c*8+row])_display.Show("water"+c+row);if(_fire[c*8+row])_display.Show("fire"+c+row);}
            if(_active[c]&&(_mode!=MickeyAndDonaldMode.Playing||((_elapsedSamples*25/44100)&1)==(c==2?1:0)))_display.Show("fire"+c+7);
        }
        if(_mode==MickeyAndDonaldMode.Miss&&_missStep<6&&(_missStep&1)!=0)_display.Show("fire00");
        if(_mode!=MickeyAndDonaldMode.Miss||_missStep<6||(_missStep&1)==0)_display.Show("fire99");
        if(_minniePose>0){_display.Show("bonus0");_display.Show("bonus"+_minniePose);}
        if(_misses>0){for(var i=1;i<=_misses;i++)_display.Show("miss"+i);}
        _display.End();_dirty=false;
    }
}
