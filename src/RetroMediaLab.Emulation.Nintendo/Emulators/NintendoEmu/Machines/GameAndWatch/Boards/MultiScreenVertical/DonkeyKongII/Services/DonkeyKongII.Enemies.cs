namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII;
internal sealed partial class DonkeyKongIIBoard
{
    private bool EnemyAt(int row,int column)=>row is >=1 and <=8&&column is >=0 and <=7&&_enemies[row*10+column];
    private int EnemyCount(int first,int last)
    {
        var count=0;for(var row=first;row<=last;row++)for(var col=0;col<=7;col++)if(EnemyAt(row,col)||row==5&&col==5&&_sparkRightSpawned||row==6&&col==0&&_sparkLeftSpawned)count++;return count;
    }
    private bool StepEnemies()
    {
        var hit=false;
        if((_gameTick&1)!=0)
        {
            hit=(_row is 1 or 3&&_column is >1 and <6&&EnemyAt(_row,_column))||(_row==8&&EnemyAt(8,_column+1));
            if(!hit){MoveEnemyRows([1,3,5,8]);SpawnEnemies([1,5,8]);}
            if(At(5,1)&&EnemyAt(5,1))hit=true;
            if(_row==5&&_column is >=2 and <=4&&EnemyAt(5,_column))
            {
                if(EnemyAt(6,_column)){MoveEnemyRows([6]);SpawnEnemies([6]);}_dropPhase=600;
            }
        }
        else
        {
            hit=(_row==2&&_column is >1 and <6&&EnemyAt(2,_column+1))||(_row==4&&EnemyAt(4,_column+1))||(_row==6&&EnemyAt(6,_column));
            if(!hit){MoveEnemyRows([2,4,6]);SpawnEnemies([4,6]);}
            if(At(7,5)&&EnemyAt(6,5))hit=true;
            if(_row==7&&_column is >=1 and <=4&&EnemyAt(6,_column))
            {
                if(EnemyAt(8,_column+1)){MoveEnemyRows([8]);SpawnEnemies([8]);}_dropPhase=600;
            }
        }
        return hit;
    }
    private void MoveEnemyRows(ReadOnlySpan<int> rows)
    {
        foreach(var row in rows)
        {
            switch(row)
            {
                case 1:case 3:
                    for(var col=6;col>=2;col--)if(!(row==3&&col==2)){_enemies[row*10+col]=_enemies[row*10+col-1];_enemies[row*10+col-1]=false;}
                    if(row==3){_enemies[32]=_enemies[22];_enemies[22]=false;}
                    break;
                case 5:case 8:
                    for(var col=1;col<=(row==5?4:6);col++)
                    {
                        _enemies[row*10+col]=_enemies[row*10+col+1]||(row==5&&col==4&&_sparkRightSpawned);_enemies[row*10+col+1]=false;if(row==5&&col==4)_sparkRightSpawned=false;
                    }
                    break;
                case 2:
                    for(var col=2;col<=5;col++){_enemies[20+col]=_enemies[21+col];_enemies[21+col]=false;}
                    _enemies[26]=_enemies[16];_enemies[16]=false;break;
                case 4:
                    for(var col=1;col<=6;col++){_enemies[40+col]=_enemies[41+col];_enemies[41+col]=false;}break;
                case 6:
                    for(var col=6;col>=1;col--){_enemies[60+col]=_enemies[59+col]||(col==1&&_sparkLeftSpawned);_enemies[59+col]=false;if(col==1)_sparkLeftSpawned=false;}break;
            }
        }
    }
    private void SpawnEnemies(ReadOnlySpan<int> rows)
    {
        foreach(var row in rows)
        {
            switch(row)
            {
                case 1:
                    var crow=RandomChoice(_gameB?5:7)==0;if(EnemyCount(1,3)==0)crow=true;if(_enemies[12])crow=false;if(crow)_enemies[11]=true;break;
                case 5:
                    var right=RandomChoice(7)==0;if(RandomChoice(3)==0&&EnemyCount(5,6)==0)right=true;if(_enemies[54])right=false;if(right){_enemies[55]=true;_sparkRightSpawned=true;}break;
                case 8:
                    var snap=RandomChoice(7)==0;if(_enemies[86])snap=false;if(snap)_enemies[87]=true;break;
                case 4:
                    var upper=RandomChoice(6)==0;if(_enemies[46])upper=false;if(upper)_enemies[47]=true;break;
                case 6:
                    var left=RandomChoice(6)==0;if(_counter>20&&RandomChoice(3)==0&&EnemyCount(5,6)==0)left=true;if(_enemies[61])left=false;if(left){_enemies[60]=true;_sparkLeftSpawned=true;}break;
            }
        }
    }
}
