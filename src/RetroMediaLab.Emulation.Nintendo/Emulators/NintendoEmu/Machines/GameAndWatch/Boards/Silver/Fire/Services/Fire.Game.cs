using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire;
internal sealed partial class FireBoard
{
    internal ReadOnlySpan<bool> Jumpers => _jumpers;
    internal ReadOnlySpan<bool> Caught => _caught;
    private void ResetGame()
    {
        Array.Clear(_jumpers);Array.Clear(_caught);_pose=0;_lives=3;_missLane=-1;
        _phaseFrames=_sequence=_flashFrames=0;_gap=22;_speedMs=200;_stepClock=30000;_random=0x6d2b79f5;
    }
    private void StartGame()
    {
        ResetGame();_score=0;_speedMs=_gameB?130:200;_jumpers[0]=true;_mode=FireMode.Playing;_dirty=true;
    }
    private void CheckHits()
    {
        if(_mode!=FireMode.Playing)return;
        if(_jumpers[FireGameTables.CatchPlaces[_pose]] && !_caught[_pose]) {_caught[_pose]=true;Tone(4096,40);}
    }
    private int NextGap()
    {
        if(!_gameB&&_score%100<5&&_score<600 || _gameB&&_score<3)return 22;
        var upper=Math.Max(1,10-(_gameB?2:1)-Math.Max(0,_score%1000/100-4)-_score%100/35);
        return 2+RandomChoice(upper);
    }
    private int MaximumJumpers()
    {
        var thresholds=_gameB?FireGameTables.GameBThresholds:FireGameTables.GameAThresholds;var count=2;
        foreach(var threshold in thresholds)if(_score%1000>=threshold)count++;
        return count+(_gameB?_score/1000:0);
    }
    private void GainPoint()
    {
        _score=(_score+1)%1000;
        if(_gameB)_bestB=Math.Max(_bestB,_score);else _bestA=Math.Max(_bestA,_score);
        if(!_gameB){if(_score%50==0)_speedMs=Math.Max(120,_speedMs-10);}
        else if(_score%100==0)_speedMs-= -5+(_score/100%2==0?15:_score==100?0:-5);
        else if(_score is 5 or 10 or 20)_speedMs+=5;
        _flashFrames=12;_dirty=true;
    }
    private void MoveRange(int first,int last)
    {
        for(var place=last;place>first;place--)
        {
            var present=_jumpers[place-1];
            if(place==first+1 && present && first!=0)
            {
                var lane=first==5?0:first==13?1:2;
                if(!_caught[lane]){present=false;_missLane=lane;}
                _caught[lane]=false;
            }
            _jumpers[place]=present;
        }
        _jumpers[first]=false;
    }
    private void AdvanceGame()
    {
        if(_flashFrames>0&&--_flashFrames==0)_dirty=true;
        if(_mode==FireMode.Miss)
        {
            if(--_phaseFrames>0)return;
            if(_lives==0){_mode=FireMode.GameOver;_idleSeconds=60;}
            else {_mode=FireMode.Playing;_missLane=-1;_stepClock=_speedMs*60;}
            _dirty=true;return;
        }
        if(_mode!=FireMode.Playing)return;
        CheckHits();_stepClock-=1000;if(_stepClock>0)return;_stepClock+=_speedMs*60;
        _sequence=_sequence%3+1;
        if(_sequence==1)
        {
            MoveRange(19,23);if(_jumpers[23]){GainPoint();_jumpers[23]=false;}
            MoveRange(0,5);
        }
        else if(_sequence==2)MoveRange(13,19);else MoveRange(5,13);
        CheckHits();
        if(_missLane>=0)
        {
            _lives--;_mode=FireMode.Miss;_phaseFrames=Math.Max(1,_speedMs*60/100);Tone(1024,250);
            if(!_jumpers.Any(v=>v)){_jumpers[0]=true;_gap=NextGap();}
        }
        else
        {
            if(_sequence==1)_gap--;
            var count=_jumpers.Count(v=>v);
            if((_gap<=0 || count==0&&_score>4) && !_jumpers[0])
            {
                if(count<MaximumJumpers()){_jumpers[0]=true;_gap=NextGap();}
                else _gap=Math.Max(2,NextGap()-_score%1000/100-1);
            }
            Tone(2048,20);
        }
        _dirty=true;
    }
}
