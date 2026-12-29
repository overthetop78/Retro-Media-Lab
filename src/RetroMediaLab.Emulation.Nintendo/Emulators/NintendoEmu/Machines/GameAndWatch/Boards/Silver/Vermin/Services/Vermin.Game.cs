using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin;
internal sealed partial class VerminBoard
{
    internal ReadOnlySpan<byte> Lanes => _lanes;
    private void ResetGame()
    {
        Array.Clear(_lanes); _pose=1; _lives=3; _phaseFrames=_hitFrames=_hitSide=_concurrency=0;
        _missLane=-1; _speedMs=1000; _stepClock=60000; _spawnTrigger=9; _random=0x6d2b79f5;
    }
    private void StartGame()
    {
        ResetGame(); _score=0; _speedMs=_gameB?650:1000; _spawnTrigger=_gameB?6:9;
        _mode=VerminMode.Playing; _stepClock=_speedMs*60; _dirty=true;
    }
    private void CheckHits()
    {
        if(_mode!=VerminMode.Playing) return;
        for(var hand=0;hand<2;hand++)
        {
            var lane=_pose+hand*2;
            if((_lanes[lane]&8)==0 || (_lanes[lane]&16)!=0) continue;
            _lanes[lane]=0; _hitSide=hand+1; _hitFrames=18; _score=(_score+1)%1000;
            if(_gameB) _bestB=Math.Max(_bestB,_score); else _bestA=Math.Max(_bestA,_score);
            if(!_gameB && _score==10) _speedMs-=350;
            else if(_score%50==0 && _speedMs>300) _speedMs-=_speedMs>500?100:_speedMs>440?40:_speedMs>400?20:_speedMs>360?10:5;
            Tone(4096,60); _dirty=true;
        }
    }
    private void AdvanceGame()
    {
        if(_hitFrames>0 && --_hitFrames==0) {_hitSide=0;_dirty=true;}
        if(_mode==VerminMode.Miss)
        {
            if(--_phaseFrames>0) return;
            if(_lanes[_missLane]!=0) {_lanes[_missLane]>>=1;_phaseFrames=60;Tone(1024,60);}
            else if(_lives==0) {_mode=VerminMode.GameOver;_idleSeconds=60;}
            else {_mode=VerminMode.Playing;_stepClock=_speedMs*60;}
            _dirty=true;return;
        }
        if(_mode!=VerminMode.Playing) return;
        CheckHits(); _stepClock-=1000; if(_stepClock>0) return;_stepClock+=_speedMs*60;
        for(var lane=0;lane<5;lane++) _lanes[lane]=(byte)(((_lanes[lane]<<1)|(_lanes[lane]&1))&31);
        for(var lane=0;lane<5;lane++) if((_lanes[lane]&16)!=0)
        {
            _lives--;_missLane=lane;_lanes[lane]&=7;_mode=VerminMode.Miss;_phaseFrames=60;Tone(1024,250);_dirty=true;return;
        }
        CheckHits();
        if(_score==_spawnTrigger)
        {
            _concurrency=(_concurrency+1)%3;
            _spawnTrigger+=7-(_gameB?(_concurrency<2?1:2):_concurrency);
        }
        var allowed=_concurrency+(_gameB&&_score>2&&_concurrency<2?1:0);
        var present=0; var surfaced=false; var halfway=false;
        foreach(var lane in _lanes) {if((lane&1)!=0)present++;surfaced|=(lane&8)!=0;halfway|=(lane&4)!=0;}
        if(surfaced)present--;
        if((allowed>=present || present==0) && !(allowed==1&&present>0&&(!halfway||surfaced)))
        {
            Span<int> empty=stackalloc int[5];var count=0;
            for(var lane=0;lane<5;lane++) if((_lanes[lane]&1)==0 && (_gameB||lane!=2)) empty[count++]=lane;
            if(count>0)_lanes[empty[RandomChoice(count)]]|=1;
        }
        Tone(2048,25);_dirty=true;
    }
}
