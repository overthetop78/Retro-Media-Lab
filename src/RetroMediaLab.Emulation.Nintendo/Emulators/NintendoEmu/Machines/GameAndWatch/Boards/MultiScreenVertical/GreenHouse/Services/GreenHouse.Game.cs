using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse;
internal sealed partial class GreenHouseBoard
{
    private void ResetGame()
    {
        _score=_totalScore=_gamePhase=_gameTick=_moveCommand=_movePhase=_moveTick=_armPhase=_sprayDelay=_topSprayColumn=_topSprayPhase=_topSprayTick=_misses=_missFamily=_missStep=_eventPhase=_awardPhase=_awardRemaining=_chanceFrames=0;
        _chanceThreshold=300;_doubleScore=false;_row=1;_column=3;ClearInsects();
    }
    private void ClearInsects()
    {
        Array.Clear(_worms);Array.Clear(_wormCounter);Array.Clear(_spiders);Array.Clear(_smoke);Array.Clear(_deathRow);Array.Clear(_deathPhase);Array.Clear(_deathStep);Array.Clear(_smokeGenerate);Array.Clear(_spiderSkip);Array.Fill(_flowers,1);
    }
    private void StartGame(){ResetGame();_mode=GreenHouseMode.Playing;_dirty=true;}
    private void QueueMove(uint moved)
    {
        if(moved==0)return;
        _moveCommand=(moved&16)!=0?16:(moved&8)!=0?8:(moved&4)!=0?4:(moved&2)!=0?2:1;
        _movePhase=_moveTick=0;
    }
    private void AdvanceMove()
    {
        if(_moveCommand==0)return;_movePhase+=1000;
        while(_movePhase>=4800)
        {
            _movePhase-=4800;_moveTick++;
            if((_pad&(uint)_moveCommand)==0&&_moveTick>1){_moveCommand=0;break;}
            if(_moveTick%3==1)MovePlayer(_moveCommand);
        }
    }
    private void MovePlayer(int command)
    {
        var row=_row;var column=_column;
        if(command==4&&_column==3&&_row<4)_row++;
        else if(command==8&&_column==3&&_row>1)_row--;
        else if(command==1&&_row is 1 or 4&&_column>(_row==1?2:1))_column--;
        else if(command==2&&_row is 1 or 4&&_column<(_row==1?4:5))_column++;
        else if(command==16)Spray();
        if(row!=_row||column!=_column){_armPhase=_sprayDelay=0;Tone(1024,35);_dirty=true;}
    }
    private void Spray()
    {
        if(!(_row==1&&_column is 2 or 4||_row==4&&_column is 1 or 2 or 4 or 5))return;
        if(_armPhase>0||_sprayDelay>0){_armPhase=0;_sprayDelay=14400;_dirty=true;}
        else StartSpray();
    }
    private void StartSpray()
    {
        _sprayDelay=0;_armPhase=TickPhase*5/4;_dirty=true;
        if(_row==1)
        {
            var side=_column==2?0:1;
            if(_deathRow[side*2+1]!=0){_armPhase=0;return;}
            var repeated=(_smoke[side]&1)!=0;_smoke[side]|=1;_smokeGenerate[side]=!repeated;_smoke[1-side]=0;
        }
        else if(_row==4)
        {
            _topSprayColumn=_column;_topSprayTick=_topSprayPhase=0;CheckTopSpray();
        }
        Tone(3072,60);
    }
    private void AdvanceGame()
    {
        if(_mode==GreenHouseMode.Miss){AdvanceMiss();return;}
        if(_mode==GreenHouseMode.Recovering)
        {
            _eventPhase+=1000;if(_eventPhase>=24000){ClearInsects();_armPhase=_sprayDelay=0;_moveCommand=0;_mode=GreenHouseMode.Playing;_dirty=true;}return;
        }
        if(_mode!=GreenHouseMode.Playing)return;
        AdvanceMove();
        if(_sprayDelay>0){_sprayDelay-=1000;if(_sprayDelay<=0)StartSpray();}
        else if(_armPhase>0){_armPhase=Math.Max(0,_armPhase-1000);if(_armPhase==0)_dirty=true;}
        if(_topSprayColumn!=0)
        {
            _topSprayPhase+=1000;var interval=TickPhase*4/5;
            if(_topSprayPhase>=interval){_topSprayPhase-=interval;_topSprayTick++;CheckTopSpray();if(_topSprayTick==3)_topSprayColumn=0;_dirty=true;}
        }
        AdvanceDeaths();AdvanceAwards();
        if(_chanceFrames>0)
        {
            var previousMissVisible = _chanceFrames/12%2==0;
            _chanceFrames--;
            if(_misses>0&&previousMissVisible!=(_chanceFrames/12%2==0))_dirty=true;
            if(_doubleScore&&_clockFrames==30)_dirty=true;
            if(_chanceFrames==0&&_misses>0){_misses=0;_dirty=true;}
        }
        _gamePhase+=1000;
        if(_gamePhase>=TickPhase)
        {
            _gamePhase-=TickPhase;_gameTick++;StepSmoke();var family=_gameTick%4;
            if(_gameTick==2&&RandomChoice(2)!=0)family=0;
            if((family&1)==0)StepWorm(family/2);else StepSpider(family/2);
            _dirty=true;
        }
    }
    private int InsectCount()=>System.Numerics.BitOperations.PopCount((uint)_worms[0])+System.Numerics.BitOperations.PopCount((uint)_worms[1])+(_spiders[0]>0?1:0)+(_spiders[1]>0?1:0);
    private void StepWorm(int side)
    {
        if(_deathRow[side*2]!=0)return;
        if((_worms[side]&16)!=0){BeginMiss(side*2);return;}
        _worms[side]=(_worms[side]<<1)&31;var other=1-side;
        var spawn=(_worms[side]&2)==0&&(_worms[other]&1)==0&&(_gameTick<6||_wormCounter[side]>2||RandomChoice(5)==0);
        if(InsectCount()==0)spawn=true;
        if(System.Numerics.BitOperations.PopCount((uint)(_worms[side]))+System.Numerics.BitOperations.PopCount((uint)(_worms[other]))>=4)spawn=false;
        if(spawn)_worms[side]|=1;
        if(_worms[side]!=0){_wormCounter[side]=0;Tone(768,30);}else _wormCounter[side]++;
    }
    private void StepSpider(int side)
    {
        if(_deathRow[side*2+1]!=0)return;
        var row=_spiders[side];
        if(row==1&&(_smoke[side]&1)==0){BeginMiss(side*2+1);return;}
        if(row>1){if(!_spiderSkip[side]&&(_smoke[side]&(1<<(row-1)))==0){_spiders[side]--;Tone(768,30);}}
        else if(row==0)
        {
            var spawn=RandomChoice(6)==0;if(InsectCount()==0)spawn=true;
            if(_gameTick<=12||_spiders[1-side]==5)spawn=false;
            if(spawn){_spiders[side]=5;_spiderSkip[side]=false;Tone(768,30);}
        }
        _spiderSkip[side]=false;
    }
    private void StepSmoke()
    {
        for(var side=0;side<2;side++)
        {
            if(_deathRow[side*2+1]!=0)continue;var row=_spiders[side];
            if(row>0&&(_smoke[side]&(1<<(row-1)))!=0)
            {
                if(row==1)Kill(side*2+1,1);
                else{_smoke[side]&=~(1<<(row-1));_spiders[side]=row==5?0:row+1;_spiderSkip[side]=true;QueuePoints(1);}
                continue;
            }
            if(_smokeGenerate[side])_smoke[side]=((_smoke[side]<<1)&28)|1;
            else _smoke[side]=(_smoke[side]<<1)&31;
            _smokeGenerate[side]=false;
        }
    }
    private void CheckTopSpray()
    {
        if(_topSprayColumn==0)return;var side=_topSprayColumn<=2?0:1;
        var last=_topSprayColumn is 1 or 5?5:3;
        for(var row=last;row>=last-1;row--)if((_worms[side]&(1<<(row-1)))!=0)Kill(side*2,row);
    }
    private void Kill(int family,int row)
    {
        if(_deathRow[family]!=0)return;_deathRow[family]=row;_deathStep[family]=_deathPhase[family]=0;_dirty=true;
    }
    private void AdvanceDeaths()
    {
        for(var family=0;family<4;family++)
        {
            if(_deathRow[family]==0)continue;_deathPhase[family]+=1000;
            if(_deathPhase[family]<12000)continue;_deathPhase[family]-=12000;_deathStep[family]++;var side=family/2;
            if(_deathStep[family]==1)QueuePoints((family&1)!=0?3:_deathRow[family]==5?3:_deathRow[family]==4?2:1);
            if((family&1)==0)
            {
                var bit=1<<(_deathRow[family]-1);if((_deathStep[family]&1)==0)_worms[side]|=bit;else _worms[side]&=~bit;
            }
            if(_deathStep[family]>=4)
            {
                if((family&1)==0)_worms[side]&=~(1<<(_deathRow[family]-1));
                else{_spiders[side]=0;Array.Clear(_smoke);}
                _deathRow[family]=0;
            }
            _dirty=true;
        }
    }
    private void QueuePoints(int points){_awardRemaining+=points;}
    private void AdvanceAwards()
    {
        if(_awardRemaining==0)return;_awardPhase+=1000;if(_awardPhase<6000)return;_awardPhase-=6000;_awardRemaining--;
        _totalScore+=_doubleScore?2:1;_score=_totalScore%1000;if(_gameB)_bestB=Math.Max(_bestB,_score);else _bestA=Math.Max(_bestA,_score);Tone(2048,35);_dirty=true;
        if(_awardRemaining==0&&_totalScore>=_chanceThreshold){_chanceThreshold+=1000;_chanceFrames=72;if(_misses==0)_doubleScore=true;}
    }
    private void BeginMiss(int family){_missFamily=family;_missStep=_eventPhase=0;_moveCommand=0;_mode=GreenHouseMode.Miss;Tone(400,200);_dirty=true;}
    private void AdvanceMiss()
    {
        _eventPhase+=1000;var interval=(_missStep==0?800:_missStep==1?250:1450)*60;
        if(_eventPhase<interval)return;_eventPhase-=interval;_missStep++;_dirty=true;
        if(_missStep==2){_flowers[(_missFamily&1)==0?_missFamily/2+2:_missFamily/2]=2;Tone(600,180);}
        if(_missStep<3)return;_doubleScore=false;_misses++;
        if(_misses>=3){_mode=GreenHouseMode.GameOver;_idleSeconds=300;}
        else{_mode=GreenHouseMode.Recovering;_eventPhase=0;}
    }
}
