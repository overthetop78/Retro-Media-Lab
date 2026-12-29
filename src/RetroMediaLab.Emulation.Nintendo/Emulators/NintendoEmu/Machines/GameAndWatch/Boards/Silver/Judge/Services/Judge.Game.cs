using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge;
internal sealed partial class JudgeBoard
{
    internal int LeftNumber => _leftNumber;
    internal int RightNumber => _rightNumber;
    internal int LeftScore => _leftScore;
    internal int RightScore => _rightScore;
    internal bool AwaitingReaction => _mode==JudgeMode.Playing && _roundPhase==1;
    private void ResetGame()
    {
        _leftScore=_rightScore=_leftNumber=_rightNumber=_roundPhase=_leftAction=_rightAction=_leftFrame=_rightFrame=0;
        _aiFrame=_roundFrames=_bars=0;_idleRounds=10;_speedMs=845;_pad2=_previousPad2=0;
        _pose=0;_lives=3;_phaseFrames=0;_random=0x6d2b79f5;
    }
    private void StartGame()
    {
        ResetGame();_score=0;_idleRounds=_gameB?5:10;_mode=JudgeMode.Playing;NextRound();_dirty=true;
    }
    private void NextRound()
    {
        _leftAction=_rightAction=0;_leftFrame=_rightFrame=0;_roundFrames=0;_roundPhase=0;
        _speedMs=_gameB?845:JudgeGameTables.GameASpeeds[RandomChoice(JudgeGameTables.GameASpeeds.Length)];
        _bars=_gameB?3:7;_phaseFrames=(_speedMs*60+999)/1000;_dirty=true;
    }
    private void FinishRound(int left,int right)
    {
        _leftScore=Math.Min(99,_leftScore+left);_rightScore=Math.Min(99,_rightScore+right);_score=_rightScore;
        if(!_gameB)_bestA=Math.Max(_bestA,_rightScore);
        _roundPhase=2;_phaseFrames=132;Tone(left+right==0?1024:4096,100);_dirty=true;
        if(_leftScore==99||_rightScore==99){_mode=JudgeMode.GameOver;_idleSeconds=60;}
    }
    private void ResolveRound(bool expired)
    {
        var tie=_leftNumber==_rightNumber;
        var lc=_leftAction!=0 && (_leftAction==1? _leftNumber>=_rightNumber : _leftNumber<_rightNumber);
        var rc=_rightAction!=0 && (_rightAction==1? _rightNumber>=_leftNumber : _rightNumber<_leftNumber);
        if(_leftAction!=0&&_rightAction!=0&&!lc&&!rc){FinishRound(0,0);return;}
        if(tie&&_leftAction==1&&_rightAction==1&&_leftFrame==_rightFrame){FinishRound(1,1);return;}
        if(lc&&(!rc||_leftFrame<=_rightFrame)) {FinishRound(_leftAction==2?2:3+(_rightAction==1&&!rc&&_rightFrame<=_leftFrame?2:0),0);return;}
        if(rc){FinishRound(0,_rightAction==2?2:3+(_leftAction==1&&!lc&&_leftFrame<=_rightFrame?2:0));return;}
        if(_leftAction==2){FinishRound(0,2);return;}
        if(_rightAction==2){FinishRound(2,0);return;}
        if(expired){if(_leftAction==1)FinishRound(0,2);else if(_rightAction==1)FinishRound(2,0);else{_idleRounds--;FinishRound(0,0);}}
    }
    private void HandleButtons()
    {
        var pressed=_panel&~_previousPanel;
        if((pressed&8)!=0){var pad=_pad;var pad2=_pad2;var panel=_panel;Reset(false);_pad=_previousPad=pad;_pad2=_previousPad2=pad2;_panel=_previousPanel=panel;return;}
        if((pressed&1)!=0)ShowClock();
        else if(_mode is JudgeMode.Clock or JudgeMode.SettingClock or JudgeMode.GameOver or JudgeMode.BestScore)
        {
            if((_panel&6)!=0){_gameB=(_panel&4)==0;_mode=JudgeMode.BestScore;_dirty=true;}
            else if(_mode==JudgeMode.BestScore)StartGame();
        }
        if(_mode==JudgeMode.SettingClock)
        {
            if(_pad==0)_settingRepeat=0;
            else if((_pad&~_previousPad)!=0||--_settingRepeat<=0)
            {
                _clockSeconds=(_clockSeconds+((_pad&1)!=0?3600:60))%43200;_clockFrames=0;_settingRepeat=15;_dirty=true;
            }
        }
        _previousPanel=_panel;
    }
    private void AdvanceGame()
    {
        if(_mode!=JudgeMode.Playing){_previousPad=_pad;_previousPad2=_pad2;return;}
        var right=_pad&~_previousPad;var left=_gameB? _pad2&~_previousPad2 : 0u;
        _previousPad=_pad;_previousPad2=_pad2;
        if(_roundPhase==0)
        {
            if(right!=0||left!=0){if(right!=0&&left!=0)FinishRound(0,0);else FinishRound(right!=0?2:0,left!=0?2:0);return;}
            if(--_phaseFrames<=0)
            {
                _bars--;Tone(2048,35);_phaseFrames=(_speedMs*60+999)/1000;
                if(_bars==0){_roundPhase=1;_roundFrames=0;_leftNumber=RandomChoice(10);_rightNumber=RandomChoice(10);_aiFrame=(_speedMs*84+999)/1000;Tone(4096,80);}
                _dirty=true;
            }
        }
        else if(_roundPhase==1)
        {
            _roundFrames++;
            if(!_gameB&&_roundFrames>=_aiFrame&&_leftAction==0)left=(uint)(_leftNumber>=_rightNumber?1:2);
            if(_leftAction==0&&left!=0){_leftAction=(left&1)!=0?1:2;_leftFrame=_roundFrames;_dirty=true;}
            if(_rightAction==0&&right!=0){_rightAction=(right&1)!=0?1:2;_rightFrame=_roundFrames;_dirty=true;}
            ResolveRound(_roundFrames>=120);
        }
        else if(--_phaseFrames<=0)
        {
            if(_idleRounds<=0){ShowClock();return;}NextRound();
        }
    }
}
