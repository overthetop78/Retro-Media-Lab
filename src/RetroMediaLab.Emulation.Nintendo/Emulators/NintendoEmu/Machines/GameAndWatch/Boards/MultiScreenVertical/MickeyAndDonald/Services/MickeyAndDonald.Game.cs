using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald;
internal sealed partial class MickeyAndDonaldBoard
{
    private void ResetGame()
    {
        _score=_totalScore=_gamePhase=_gameTick=_misses=_missStep=_eventPhase=_bonusStep=_minniePose=_chanceFrames=0;
        _chanceThreshold=300;_doubleScore=false;_level=1;ResetLevel();
    }
    private void StartGame(){ResetGame();_mode=MickeyAndDonaldMode.Playing;_dirty=true;}
    private void ResetLevel()
    {
        _mickey=1;_donald=2;_fireColumn=2;_leak=_patched=_leakPose=_leakPhase=0;
        _gamePhase=_gameTick=0;_flowing=false;_goofyPose=1;_minniePose=0;
        Array.Clear(_hose);Array.Clear(_water);Array.Clear(_fire);Array.Clear(_active);
        for(var c=1;c<=3;c++)_active[c]=true;
        _dirty=true;
    }
    private void MovePlayer(uint moved)
    {
        var previousMickey = _mickey;
        var previousDonald = _donald;
        var previousLeak = _leak;
        if((moved&4)!=0&&_mickey<3)_mickey++;
        else if((moved&8)!=0&&_mickey>1)_mickey--;
        if((moved&1)!=0&&_donald>1)_donald--;
        else if((moved&2)!=0&&_donald<3)_donald++;
        if((_mickey==2&&_leak==6)||(_mickey==3&&_leak==12)){_leak=0;_leakPose=0;Tone(1536,45);}
        else if((_mickey==2&&_hose[6])||(_mickey==3&&_hose[12])){_patched=_mickey;Tone(1536,45);}
        _dirty |= _mickey != previousMickey || _donald != previousDonald || _leak != previousLeak;
    }
    private void AdvanceGame()
    {
        if(_mode==MickeyAndDonaldMode.Playing&&_elapsedSamples*25/44100!=(_elapsedSamples-735)*25/44100)_dirty=true;
        if(_chanceFrames>0)
        {
            _chanceFrames--;
            if(_doubleScore&&_clockFrames==30)_dirty=true;
            if(_chanceFrames==0&&_misses>0){_misses=0;_dirty=true;}
            return;
        }
        if(_leak!=0&&_mode==MickeyAndDonaldMode.Playing)
        {
            _leakPhase+=1000;if(_leakPhase>=12000){_leakPhase-=12000;_leakPose=(_leakPose+1)%4;_dirty=true;}
        }
        if(_mode==MickeyAndDonaldMode.Miss){AdvanceMiss();return;}
        if(_mode is MickeyAndDonaldMode.LevelBonus or MickeyAndDonaldMode.MinnieBonus){AdvanceBonus();return;}
        if(_mode!=MickeyAndDonaldMode.Playing)return;
        _gamePhase+=1000;var interval=(_mickey==1?330:660)*60;
        if(_gamePhase<interval)return;_gamePhase-=interval;_gameTick++;_goofyPose=3-_goofyPose;
        StepWater();if(_mode!=MickeyAndDonaldMode.Playing)return;
        StepFire();if(_mode!=MickeyAndDonaldMode.Playing)return;
        if((_gameTick&1)!=0)StepHose();_dirty=true;
    }
    private void StepHose()
    {
        if(_leak==0&&((_patched!=2&&_hose[6]&&_mickey!=2)||(_patched!=3&&_hose[12]&&_mickey!=3)))
        {
            _leak=_hose[6]?6:12;_flowing=false;for(var i=15;i>_leak;i--)_hose[i]=false;
            _leakPose=1;_leakPhase=0;_doubleScore=false;Tone(512,120);
        }
        var entering=_hose[1]||_hose[2];if(_hose[14]||_hose[15])_flowing=true;
        for(var i=_leak==0?15:_leak;i>2;i--)_hose[i]=_hose[i-2];
        _hose[1]=_hose[2]=false;_patched=0;
        if((_mickey==2&&_hose[6])||(_mickey==3&&_hose[12]))_patched=_mickey;
        if(!entering)
        {
            var rupture=_level>1&&_leak==0&&RandomChoice(_gameB?4:6)==0;var breaks=0;
            for(var i=2;i<=12;i+=2)if(_hose[i])breaks++;
            if(breaks>1||_level<=2&&breaks>0)rupture=false;
            _hose[rupture?2:1]=true;
        }
    }
    private void StepWater()
    {
        for(var c=1;c<=3;c++)for(var row=6;row>=1;row--)
        {
            var i=c*8+row;var hit=false;
            if(_water[i])
            {
                if(_fire[i]){_fire[i]=false;hit=true;}
                else if(row==6&&_active[c]){_active[c]=false;hit=true;}
            }
            _water[i]=row>1&&_water[i-1];
            if(hit){for(var r=Math.Max(1,row-1);r<=6;r++)_water[c*8+r]=false;AddPoints(1);Tone(2048,45);}
        }
        if(!_active[1]&&!_active[2]&&!_active[3]){_mode=MickeyAndDonaldMode.LevelBonus;_eventPhase=_bonusStep=0;_leak=0;}
        else if((_gameTick&1)!=0&&_flowing)_water[_donald*8+1]=true;
    }
    private void StepFire()
    {
        if(_mickey==1&&(_gameTick&1)==0)return;
        var c=_fireColumn;
        if(_fire[c*8+1]){_mode=MickeyAndDonaldMode.Miss;_missStep=_eventPhase=0;_doubleScore=false;Tone(400,200);return;}
        for(var row=1;row<=6;row++)
        {
            var i=c*8+row;
            if(_fire[i]&&_water[i]){_fire[i+1]=false;_water[i]=false;}
            else _fire[i]=_fire[i+1];
        }
        _fire[c*8+6]=false;
        if(!(_gameB==false&&_level==1&&_gameTick<=6)&&_active[c])
        {
            var count=0;for(var row=1;row<=6;row++)if(_fire[c*8+row])count++;
            var divisor=Math.Max(0,11-_level);if(_level==1)divisor=divisor*3/2;
            if(count==0||RandomChoice(divisor)==0)_fire[c*8+6]=true;
        }
        _fireColumn=c==3?1:c+1;
    }
    private void AddPoints(int points)
    {
        _totalScore+=points*(_doubleScore?2:1);_score=_totalScore%1000;
        if(_gameB)_bestB=Math.Max(_bestB,_score);else _bestA=Math.Max(_bestA,_score);
        if(_totalScore>=_chanceThreshold){_chanceThreshold+=1000;_chanceFrames=72;if(_misses==0)_doubleScore=true;Tone(2048,150);}
        _dirty=true;
    }
    private void AdvanceMiss()
    {
        _eventPhase+=1000;var interval=(_missStep<5?300:500)*60;if(_eventPhase<interval)return;
        _eventPhase-=interval;_missStep++;Tone((_missStep&1)==0?400:600,120);_dirty=true;
        if(_missStep<12)return;
        if(++_misses>=3){_mode=MickeyAndDonaldMode.GameOver;_idleSeconds=300;}
        else{ResetLevel();_mode=MickeyAndDonaldMode.Playing;}
    }
    private void AdvanceBonus()
    {
        _eventPhase+=1000;var interval=_mode==MickeyAndDonaldMode.LevelBonus?(_bonusStep<7?10500:30000):12000;
        if(_eventPhase<interval)return;_eventPhase-=interval;_bonusStep++;_dirty=true;
        if(_mode==MickeyAndDonaldMode.LevelBonus)
        {
            if(_bonusStep<=7){if((_bonusStep&1)==0){AddPoints(1);Tone(2048,40);}return;}
            if(_mickey>0){_mickey--;Tone(1024,40);return;}
            _mode=MickeyAndDonaldMode.MinnieBonus;_bonusStep=0;_minniePose=1;
        }
        else
        {
            AddPoints(1);_minniePose=(_bonusStep-1)%3+1;Tone(2048,40);
            if(_bonusStep>=12){_level++;ResetLevel();_mode=MickeyAndDonaldMode.Playing;}
        }
    }
}
