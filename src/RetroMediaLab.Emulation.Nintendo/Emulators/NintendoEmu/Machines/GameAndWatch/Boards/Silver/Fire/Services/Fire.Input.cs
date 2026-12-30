using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire;
internal sealed partial class FireBoard
{
    private void HandleButtons()
    {
        var pressed=_panel & ~_previousPanel;
        if((pressed&8)!=0) { var pad=_pad;var panel=_panel;Reset(false);_pad=_previousPad=pad;_panel=_previousPanel=panel;return; }
        if((pressed&1)!=0) ShowClock();
        else if(_mode is FireMode.Clock or FireMode.SettingClock or FireMode.GameOver or FireMode.BestScore)
        {
            if((_panel&6)!=0) {_gameB=(_panel&4)==0;_mode=FireMode.BestScore;_dirty=true;}
            else if(_mode==FireMode.BestScore) StartGame();
        }
        var moved=_pad & ~_previousPad;
        if(_mode==FireMode.SettingClock)
        {
            if(_pad==0) _settingRepeat=0;
            else if(moved!=0 || --_settingRepeat<=0)
            {
                if((_pad&1)!=0) _clockSeconds=(_clockSeconds+3600)%43200;
                else if((_pad&2)!=0) _clockSeconds=(_clockSeconds+60)%43200;
                _clockFrames=0;_settingRepeat=15;_dirty=true;
            }
        }
        else if(_mode is FireMode.Playing or FireMode.Miss)
        {
            var previousPose = _pose;
            if(_pad==1 && moved!=0) _pose=Math.Max(0,_pose-1);
            else if(_pad==2 && moved!=0) _pose=Math.Min(2,_pose+1);
            if(moved!=0) {CheckHits();if(_pose!=previousPose)_dirty=true;}
        }
        _previousPad=_pad;_previousPanel=_panel;
    }
}
