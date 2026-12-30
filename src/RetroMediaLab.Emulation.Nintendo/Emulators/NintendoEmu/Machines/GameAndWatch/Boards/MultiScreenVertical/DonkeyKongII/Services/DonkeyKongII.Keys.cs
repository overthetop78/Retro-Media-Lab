using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII;
internal sealed partial class DonkeyKongIIBoard
{
    private void ResetKey(){_keyRow=1;_keyColumn=0;_keyVisible=true;_keyMoving=false;_keyMovePhase=_keyMoveStep=_keyFlashPhase=0;_handPose=0;}
    private void MoveKey()
    {
        if(_keyColumn!=0||!(_keyRow==1&&At(7,1)||_keyRow==3&&At(3,1)))return;
        _keyMoving=true;_keyMovePhase=_keyMoveStep=0;
        if(_keyRow==1&&_lives==3&&_locks!=15){_awardRemaining+=5;_awardInterval=7500;_awardPhase=0;}
    }
    private void AdvanceKey()
    {
        if(_keyMoving)
        {
            _keyMovePhase+=1000;if(_keyMovePhase<24000)return;_keyMovePhase-=24000;_keyMoveStep++;
            if(_keyRow<4){_keyRow++;if(_keyRow==4)_handPose=2;}
            else
            {
                var index=RandomChoice(System.Numerics.BitOperations.PopCount((uint)_locks));
                for(var col=2;col<=5;col++)if((_locks&(1<<(col-2)))!=0&&index--==0){_keyRow=5;_keyColumn=col;break;}
            }
            _keyVisible=true;if(_keyMoveStep==2)_keyMoving=false;_dirty=true;
        }
        else if(_keyRow!=0){_keyFlashPhase+=1000;if(_keyFlashPhase>=30000){_keyFlashPhase-=30000;_keyVisible=!_keyVisible;_dirty=true;}}
    }
    private void BeginUnlock()
    {
        if(_keyRow!=5||_keyColumn!=_column||(_locks&(1<<(_column-2)))==0)return;
        _mode=DonkeyKongIIMode.Unlock;_unlockStage=_eventPhase=0;_keyVisible=true;_unlockPoints=15;
        while(_counter>24){_counter-=12;_unlockPoints--;}if(_unlockPoints<5)_unlockPoints=5;
        _moveCommand=0;_pendingMoves.Clear();Tone(2048,80);_dirty=true;
    }
    private void AdvanceUnlock()
    {
        _eventPhase+=1000;var interval=_unlockStage<4?17400:5700;
        if(_eventPhase<interval)return;_eventPhase-=interval;
        if(_unlockStage<3){_keyVisible=(_unlockStage&1)!=0;_unlockStage++;Tone(2048,70);}
        else if(_unlockPoints>0){AddPoints(1);_unlockPoints--;_unlockStage=4;Tone(2048,40);}
        else
        {
            if(!_gameB)for(var row=1;row<=4;row++)for(var col=2;col<=6;col++)_enemies[row*10+col]=false;
            _enemies[41]=false;_locks&=~(1<<(_keyColumn-2));
            if(_locks==0){_mode=DonkeyKongIIMode.KongRescue;_rescueStep=1;_eventPhase=0;}
            else{ResetKey();_mode=DonkeyKongIIMode.Playing;}
        }
        _dirty=true;
    }
    private void AdvanceRescue()
    {
        _eventPhase+=1000;
        var interval=_rescueStep==1?12000:_rescueStep<=13?((_rescueStep&1)==0?12000:20400):_rescueStep==20?12000:_rescueStep==21?47400:_rescueStep==22?66000:_rescueStep<=42?5700:_rescueStep==43?43200:43200;
        if(_eventPhase<interval)return;_eventPhase-=interval;
        if((_rescueStep&1)!=0&&_rescueStep<=13)
        {
            if(_row<4)_row++;else if(_column<5)_column++;else _rescueStep=19;
            _kongVisible=false;Tone(1024,45);_rescueStep++;
        }
        else if((_rescueStep&1)==0&&_rescueStep<=12){_kongVisible=true;_rescueStep++;}
        else if(_rescueStep==20){_kongPose=2;_kongVisible=true;Tone(1536,120);_rescueStep++;}
        else if(_rescueStep==21){_kongPose=3;_juniorVisible=false;_rescueStep++;}
        else if(_rescueStep is >=22 and <=41){_marioVisible=false;AddPoints(1);Tone(2048,40);_rescueStep++;}
        else if(_rescueStep==42)_rescueStep++;
        else if(_rescueStep==43){_counter=1;_row=9;_column=1;_juniorVisible=_kongVisible=true;_kongPose=1;_rescueStep++;}
        else if(_rescueStep==44){_locks=15;_marioVisible=true;ResetKey();_mode=DonkeyKongIIMode.Playing;Tone(768,80);}
        _dirty=true;
    }
}
