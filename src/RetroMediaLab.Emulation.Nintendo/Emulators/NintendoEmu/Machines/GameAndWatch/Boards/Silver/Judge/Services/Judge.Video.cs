using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge;
internal sealed partial class JudgeBoard
{
    private void RenderVideo()
    {
        if(!_dirty)return;_display.Begin();_display.Show("Inlay");
        var clock=_mode is JudgeMode.Clock or JudgeMode.SettingClock;
        var left=clock?(_clockSeconds/3600==0?12:_clockSeconds/3600):_leftScore;
        var right=clock?_clockSeconds/60%60:_mode==JudgeMode.BestScore&&!_gameB?_bestA:_rightScore;
        _display.Show("Num1","num"+(left/10%10));_display.Show("Num2","num"+(left%10));
        _display.Show("Num3","num"+(right/10%10));_display.Show("Num4","num"+(right%10));
        for(var player=0;player<2;player++)
        {
            var side=player==0?"ManLeft":"ManRight";var action=player==0?_leftAction:_rightAction;
            if(action==2&&!clock){_display.Show(side+"Dodge");continue;}
            _display.Show(side);_display.Show(side+(action==1&&!clock?"HammerHit":"HammerBack"));
            _display.Show(side+(_roundPhase>0&&!clock?"NumArmUp":"NumArmDown"));
            _display.Show(side+"LeftLegDown");_display.Show(side+"RightLegDown");
        }
        if(!clock&&_roundPhase>0)
        {
            if(_leftAction!=2)_display.Show("Num1Big","num"+_leftNumber+"_big");
            if(_rightAction!=2)_display.Show("Num2Big","num"+_rightNumber+"_big");
        }
        else if(!clock)for(var bar=1;bar<=Math.Min(3,_bars);bar++)_display.Show("TimerBlock"+bar);
        _display.End();_dirty=false;
    }
}
