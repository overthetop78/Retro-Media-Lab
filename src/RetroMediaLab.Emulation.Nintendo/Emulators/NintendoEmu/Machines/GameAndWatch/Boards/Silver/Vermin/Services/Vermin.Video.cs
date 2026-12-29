using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin;
internal sealed partial class VerminBoard
{
    private void RenderVideo()
    {
        if(!_dirty)return;_display.Begin();_display.Show("Back");_display.Show("Inlay");
        var clock=_mode is VerminMode.Clock or VerminMode.SettingClock;
        var value=clock?((_clockSeconds/3600==0?12:_clockSeconds/3600)*100+_clockSeconds/60%60):_mode==VerminMode.BestScore?(_gameB?_bestB:_bestA):_score;
        for(var d=4;d>=1;d--){if(clock ? d>1||value>0 : d==4||value>0)_display.Show("Num"+d,"num"+value%10);value/=10;}
        if(clock)_display.Show("NumColon");
        var pose=_pose+1;_display.Show("Man"+pose);
        _display.Show((_hitSide==1?"LeftArmDown":"LeftArmUp")+pose);
        _display.Show((_hitSide==2?"RightArmDown":"RightArmUp")+pose);
        if(!clock)
        {
            for(var lane=0;lane<5;lane++)for(var bit=0;bit<4;bit++)if((_lanes[lane]&(1<<bit))!=0)
                _display.Show("Mole"+(lane+1)+(bit<3?"Hill"+(bit+1):""));
            for(var miss=1;miss<=3-_lives;miss++)_display.Show("Miss"+miss);
        }
        _display.End();_dirty=false;
    }
}
