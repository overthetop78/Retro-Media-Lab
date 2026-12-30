using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse;
internal sealed partial class GreenHouseBoard
{
    private void RenderVideo()
    {
        if(!_dirty)return;_display.Begin();_display.Show("Inlay");
        var clock=_mode is GreenHouseMode.Clock or GreenHouseMode.SettingClock or GreenHouseMode.SettingAlarm;
        var seconds=_mode==GreenHouseMode.SettingAlarm||clock&&(_panel&1)!=0?_alarmSeconds:_clockSeconds;
        var value=clock?(seconds/3600%12==0?12:seconds/3600%12)*100+seconds/60%60:_mode==GreenHouseMode.BestScore?(_gameB?_bestB:_bestA):_score;
        if(!_doubleScore||_clockFrames<30||clock)for(var d=0;d<4;d++){if(clock||d==0||value>0)_display.Show("digit"+d,(value%10).ToString(System.Globalization.CultureInfo.InvariantCulture));value/=10;}
        if(clock){_display.Show("colon");_display.Show(seconds<43200?"AM":"PM");}else _display.Show(_gameB?"GameB":"GameA");
        if(_alarmEnabled)_display.Show("alarm1");if(_alarmFrames>0)_display.Show(_alarmFrames%60<30?"alarm2":"alarm3");
        var actor="player"+_row+_column;_display.Show(actor);
        if(_row==1&&_column is 2 or 4||_row==4&&_column is 1 or 2 or 4 or 5)_display.Show(actor+(_armPhase>0?"up":"down"));
        for(var side=0;side<2;side++)
        {
            for(var row=1;row<=5;row++)
            {
                if((_worms[side]&(1<<(row-1)))!=0)_display.Show("worm"+(side==0?1:3)+row);
                if((_smoke[side]&(1<<(row-1)))!=0)_display.Show("smoke"+(side==0?2:4)+row);
            }
            if(_spiders[side]>0&&(_deathRow[side*2+1]==0||(_deathStep[side*2+1]&1)==0))_display.Show("spider"+(side==0?2:4)+_spiders[side]);
        }
        if(_topSprayColumn!=0){_display.Show("spray"+_topSprayColumn+1);if(_topSprayTick>0)_display.Show("spray"+_topSprayColumn+2);}
        for(var f=0;f<4;f++)_display.Show("flower"+(f+1)+_flowers[f]);
        if(_chanceFrames==0||_chanceFrames/12%2==0)for(var i=1;i<=_misses;i++)_display.Show("miss"+i);
        _display.End();_dirty=false;
    }
}
