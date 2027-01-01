using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII;
internal sealed partial class DonkeyKongIIBoard
{
    private void ResetGame()
    {
        _row=9;_column=1;_lives=3;_lifeDisplay=3;_counter=1;_locks=15;_kongPose=1;
        _juniorVisible=_marioVisible=_kongVisible=true;_keyVisible=_keyMoving=_doubleScore=_sparkLeftSpawned=_sparkRightSpawned=false;
        _score=_totalScore=_gameTick=_gamePhase=_moveCommand=_movePhase=_moveTick=_dropPhase=_keyRow=_keyColumn=_keyFlashPhase=_keyMovePhase=_keyMoveStep=_handPose=_unlockStage=_unlockPoints=_rescueStep=_eventStep=_eventPhase=_awardRemaining=_awardPhase=_awardInterval=_chanceFrames=0;
        _chanceThreshold=300;Array.Clear(_enemies);_pendingMoves.Clear();
    }
    private void StartGame(){ResetGame();ResetKey();_mode=DonkeyKongIIMode.Starting;_eventPhase=0;_dirty=true;}
    private void QueueInput(uint pressed)
    {
        for(var command=1;command<=16;command<<=1)if((pressed&(uint)command)!=0)
        {
            if((_pad&16)!=0)_pendingMoves.Add((command,7260));
            else{_moveCommand=command;_movePhase=_moveTick=0;}
        }
    }
    private void AdvanceInput()
    {
        for(var i=0;i<_pendingMoves.Count;)
        {
            var pending=_pendingMoves[i];pending.Phase-=1000;
            if(pending.Phase>0){_pendingMoves[i]=pending;i++;}
            else{_pendingMoves.RemoveAt(i);MoveJunior(pending.Command);if(_mode!=DonkeyKongIIMode.Playing)return;}
        }
        if(_moveCommand==0)return;_movePhase+=1000;
        while(_movePhase>=6600)
        {
            _movePhase-=6600;_moveTick++;
            if((_pad&(uint)_moveCommand)==0&&_moveTick>1){_moveCommand=0;break;}
            if(_moveTick%3==1){MoveJunior(_moveCommand);if(_mode!=DonkeyKongIIMode.Playing)break;}
        }
    }
    private void MoveJunior(int command)
    {
        var moved=false;var jumped=false;var hit=false;
        switch(command)
        {
            case 2:
                if((_pad&16)!=0){MoveJunior(16);return;}
                if(_row==8||_row==6&&_column<5||_row==4)
                {
                    if(EnemyAt(_row,_column+1))hit=true;else if(_column<5){_column++;moved=true;}
                }
                break;
            case 1:
                if((_pad&16)!=0){MoveJunior(16);return;}
                if(_row is 8 or 6 or 4&&_column>1){if(EnemyAt(_row,_column))hit=true;else{_column--;moved=true;}}
                break;
            case 8:
                if(_column==5&&_row is 6 or 7||_column==1&&_row is 4 or 5||_column>=2&&_row<=3)
                {
                    _row++;hit=(_row==2&&_column>1&&EnemyAt(_row,_column+1))||(_row==3&&_column>1&&EnemyAt(_row,_column))||(_row==4&&_column>1&&EnemyAt(_row,_column+1))||(_row is 5 or 6&&_column==1&&EnemyAt(_row,_column))||(_row==8&&_column==5&&EnemyAt(_row,_column+1));moved=!hit;
                }
                break;
            case 4:
                if(_row==9){Enter();return;}
                if(_row==1&&_column==_keyColumn){BeginUnlock();return;}
                if(_column>=2&&_row is 2 or 3||_column==5&&_row==7||_column==1&&_row==5)
                {
                    _row--;hit=(_row==1&&_column>1&&EnemyAt(_row,_column))||(_row==2&&_column>1&&EnemyAt(_row,_column+1));moved=!hit;
                }
                break;
            case 16:
                if(_row==8||_row==6&&_column!=5||_row==4)
                {
                    _row--;
                    if((_pad&2)!=0&&_column<5&&!At(5,4))_column++;
                    if((_pad&1)!=0&&_column>1)_column--;
                    _handPose=At(3,1)?1:0;
                    hit=(_row==3&&_column>1&&EnemyAt(_row,_column))||(_row==5&&EnemyAt(_row,_column))||(_row==7&&EnemyAt(6,_column));
                    MoveKey();jumped=!hit;
                    if(!hit&&!At(7,5)&&!At(5,1)&&!(_row==3&&_column>=2))_dropPhase=StepPhase()*2;
                }
                break;
        }
        if(hit)BeginMiss();else if(jumped)Tone(1536,45);else if(moved){_handPose=0;Tone(1024,30);}
        _dirty |= moved || jumped;
    }
    private void Enter(){_row=8;_column=1;_juniorVisible=true;Tone(1024,30);_dirty=true;}
    private void Land()
    {
        _dropPhase=0;if(_row==9)return;_row++;_handPose=0;
        if(_row is 4 or 8&&EnemyAt(_row,_column)||_row==6&&EnemyAt(_row,_column+1))AddPoints(1);
        _dirty=true;
    }
    private void AdvanceGame()
    {
        if(_chanceFrames>0)
        {
            _chanceFrames--;
            if(_doubleScore&&_clockFrames==30)_dirty=true;
            if(_chanceFrames==0){if(_lives==3)_doubleScore=true;else{_lives++;_lifeDisplay=_lives==3?3:1;}_dirty=true;}
            return;
        }
        if(_mode==DonkeyKongIIMode.Starting)
        {
            AdvanceKey();_eventPhase+=1000;if(_eventPhase>=30000){_mode=DonkeyKongIIMode.Playing;_gamePhase=0;_dirty=true;}return;
        }
        if(_mode is DonkeyKongIIMode.Miss or DonkeyKongIIMode.LifeLoss or DonkeyKongIIMode.Unlock or DonkeyKongIIMode.KongRescue or DonkeyKongIIMode.GameOver){AdvanceEvent();return;}
        if(_mode!=DonkeyKongIIMode.Playing)return;
        AdvanceInput();if(_mode!=DonkeyKongIIMode.Playing)return;
        AdvanceKey();AdvanceBonus();
        if(_dropPhase>0){_dropPhase-=1000;if(_dropPhase<=0)Land();}
        if((_sparkLeftSpawned||_sparkRightSpawned)&&_elapsedSamples*25/88200!=(_elapsedSamples-735)*25/88200)_dirty=true;
        _gamePhase+=1000;
        if(_gamePhase>=StepPhase())
        {
            _gamePhase-=StepPhase();_gameTick++;if(At(9,1)&&_counter==22)Enter();
            if(StepEnemies())BeginMiss();else Tone(_row>4?768:1024,25);_counter++;_dirty=true;
        }
    }
    private void BeginMiss()
    {
        _moveCommand=0;_pendingMoves.Clear();_mode=DonkeyKongIIMode.Miss;_eventStep=_eventPhase=0;_doubleScore=false;_keyVisible=true;_dirty=true;
    }
    private void AddPoints(int points)
    {
        _totalScore+=points*(_doubleScore?2:1);_score=_totalScore%1000;if(_gameB)_bestB=Math.Max(_bestB,_score);else _bestA=Math.Max(_bestA,_score);_dirty=true;
        if(_totalScore>=_chanceThreshold){_chanceThreshold+=1000;_chanceFrames=54;Tone(2048,150);}
    }
    private void AdvanceBonus()
    {
        if(_awardRemaining==0)return;_awardPhase+=1000;if(_awardPhase<_awardInterval)return;_awardPhase-=_awardInterval;_awardRemaining--;AddPoints(1);Tone(2048,40);
    }
    private void AdvanceEvent()
    {
        if(_mode==DonkeyKongIIMode.Unlock){AdvanceUnlock();return;}
        if(_mode==DonkeyKongIIMode.KongRescue){AdvanceRescue();return;}
        _eventPhase+=1000;
        if(_mode==DonkeyKongIIMode.GameOver)
        {
            var interval=_eventStep==0?12000:_eventStep==1?30000:180000000;
            if(_eventPhase>=interval){_eventPhase-=interval;_eventStep++;if(_eventStep==1)Tone(384,250);if(_eventStep==3)ShowClock();}return;
        }
        if(_mode==DonkeyKongIIMode.LifeLoss)
        {
            if(_eventPhase<27000)return;_eventPhase-=27000;_eventStep++;
            if(_eventStep==1){_row=9;_column=1;_juniorVisible=true;_lifeDisplay&=~1;}
            if(_eventStep==2)_lifeDisplay=1;
            if(_eventStep>=_lives){_mode=DonkeyKongIIMode.Playing;_dropPhase=0;}
            _dirty=true;return;
        }
        var missInterval=_eventStep==0?600:_eventStep==1?9600:16800;
        if(_eventPhase<missInterval)return;_eventPhase-=missInterval;_eventStep++;
        if(_eventStep==1)Tone(400,200);else if(_eventStep==2)_juniorVisible=false;else _juniorVisible=true;
        if(_eventStep==7)
        {
            _dropPhase=0;
            if(_lives>1){_lives--;_counter=1;ResetKey();_mode=DonkeyKongIIMode.LifeLoss;_eventStep=_eventPhase=0;}
            else{_lives=_lifeDisplay=0;_keyVisible=false;_mode=DonkeyKongIIMode.GameOver;_eventStep=_eventPhase=0;}
        }
        _dirty=true;
    }
}
