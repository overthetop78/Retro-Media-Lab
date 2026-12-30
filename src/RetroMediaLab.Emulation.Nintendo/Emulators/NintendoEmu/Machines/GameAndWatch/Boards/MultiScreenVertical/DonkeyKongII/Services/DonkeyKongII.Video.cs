using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII;
internal sealed partial class DonkeyKongIIBoard
{
    private void RenderVideo()
    {
        if(!_dirty)return;_display.Begin();_display.Show("Inlay");
        var clock=_mode is DonkeyKongIIMode.Clock or DonkeyKongIIMode.SettingClock or DonkeyKongIIMode.SettingAlarm;
        var seconds=_mode==DonkeyKongIIMode.SettingAlarm||clock&&(_panel&1)!=0?_alarmSeconds:_clockSeconds;
        var value=clock?(seconds/3600%12==0?12:seconds/3600%12)*100+seconds/60%60:_mode==DonkeyKongIIMode.BestScore?(_gameB?_bestB:_bestA):_score;
        if(!_doubleScore||_clockFrames<30||clock)for(var digit=0;digit<4;digit++){if(clock||digit==0||value>0)_display.Show("digit"+digit,(value%10).ToString(System.Globalization.CultureInfo.InvariantCulture));value/=10;}
        if(clock){_display.Show("colon");_display.Show(seconds<43200?"AM":"PM");}else _display.Show(_gameB?"GameB":"GameA");
        if(_alarmEnabled)_display.Show("alarm1");if(_alarmFrames>0)_display.Show(_alarmFrames%60<30?"alarm2":"alarm3");
        if(_juniorVisible)_display.Show("junior"+_row+_column);
        if(_handPose!=0)_display.Show(_handPose==1?"junior30":"junior20");
        if(_marioVisible)_display.Show("mario");if(_kongVisible)_display.Show("kong"+_kongPose);
        if(_keyRow>0&&_keyVisible)_display.Show("key"+_keyRow+_keyColumn);
        for(var col=2;col<=5;col++)if((_locks&(1<<(col-2)))!=0&& !(_mode==DonkeyKongIIMode.Unlock&&col==_keyColumn&&!_keyVisible))_display.Show("lock"+col);
        if((_lifeDisplay&1)!=0)_display.Show("lives2");if((_lifeDisplay&2)!=0)_display.Show("lives3");
        for(var row=1;row<=8;row++)
        {
            if(row==7)continue;for(var col=0;col<=7;col++)
            {
                if(!EnemyAt(row,col))continue;
                if(row==5&&col==5&&_sparkRightSpawned&&(_elapsedSamples*25/88200)%2!=0||row==6&&col==0&&_sparkLeftSpawned&&(_elapsedSamples*25/88200)%2==0)continue;
                _display.Show((row<=3?"crow":row is 5 or 6?"spark":"snap")+row+col);
            }
        }
        _display.End();_dirty=false;
    }
}
