using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong;
internal sealed partial class DonkeyKongBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        _display.Begin(); _display.Show("Inlay");
        var clock = _mode is DonkeyKongMode.Clock or DonkeyKongMode.SettingClock or DonkeyKongMode.SettingAlarm;
        var seconds = _mode == DonkeyKongMode.SettingAlarm || clock && (_panel & 1) != 0 ? _alarmSeconds : _clockSeconds;
        var value = clock ? ((seconds/3600%12==0?12:seconds/3600%12)*100+seconds/60%60) : _mode == DonkeyKongMode.BestScore ? (_gameB?_bestB:_bestA) : _score;
        if (clock || !_doubleScore || _clockFrames < 30)
        {
            for(var digit=0;digit<4;digit++)
            {
                if(clock||digit==0||value>0) _display.Show("digit"+digit,(value%10).ToString(System.Globalization.CultureInfo.InvariantCulture));
                value/=10;
            }
        }
        if(clock){_display.Show("colon");_display.Show(seconds<43200?"AM":"PM");}else _display.Show(_gameB?"GameB":"GameA");
        if(_alarmEnabled)_display.Show("alarm1");
        if(_alarmFrames>0)_display.Show(_alarmFrames%60<30?"alarm2":"alarm3");
        if(_actorActive&&_actorVisible)
        {
            _display.Show("mario"+_column+_row);
            if(_column==1&&_row==7)_display.Show(_handFrames>0?"mario08":"mario07");
        }
        for(var life=1;life<=_lives;life++)_display.Show("life"+life);
        for(var row=1;row<=8;row++)for(var column=1;column<=6;column++)if(_barrels[row*8+column]>0)_display.Show("barrel"+column+row);
        for(var iron=1;iron<=5;iron++)if((_irons&(1<<(iron-1)))!=0)_display.Show("iron"+iron);
        if(_kongVisible){_display.Show("kong"+_kongColumn+"1");_display.Show("kong"+_kongColumn+(_kongArmsUp?"3":"2"));}
        else if(_mode==DonkeyKongMode.KongFalling&&_eventStep>=7)_display.Show("kong1");
        if(_heartPose>0)_display.Show("heart"+_heartPose);
        if(_girderPose>0)_display.Show("girder"+_girderPose);
        for(var wire=1;wire<=_wireCount;wire++)_display.Show("wire"+wire);
        _display.Show("lever"+_leverPose);_display.Show("crane"+_cranePose);
        if(_hookPose>0)_display.Show("hook"+_hookPose);
        _display.End();_dirty=false;
    }
}
