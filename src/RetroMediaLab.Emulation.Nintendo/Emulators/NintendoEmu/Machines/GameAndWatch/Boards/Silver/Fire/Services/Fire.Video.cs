using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire;
internal sealed partial class FireBoard
{
    private void RenderVideo()
    {
        if(!_dirty)return;
        var clock=_mode is FireMode.Clock or FireMode.SettingClock;
        var value=clock?((_clockSeconds/3600==0?12:_clockSeconds/3600)*100+_clockSeconds/60%60):_mode==FireMode.BestScore?(_gameB?_bestB:_bestA):_score;
        uint jumpers = 0;
        if(!clock)for(var index=1;index<=22;index++)if(_jumpers[index])jumpers|=1u<<(index-1);
        var visible = new FireVideoState(clock, value, _pose, (int)(_elapsedSamples/44100%3),
            jumpers, clock ? 0 : 3-_lives, clock ? -1 : _missLane, !clock && _flashFrames>0);
        // Une demande de rafraîchissement ne signifie pas que les segments ont changé.
        if(_hasRenderedVideo && visible==_renderedVideo){_dirty=false;return;}
        _display.Begin();_display.Show("Back");_display.Show("Inlay");_display.Show("Ambu");
        for(var d=4;d>=1;d--){if(clock ? d>1||value>0 : d==4||value>0)_display.Show("Num"+d,"num"+value%10);value/=10;}
        if(clock)_display.Show("NumColon");_display.Show("FireMen"+(_pose+1));
        _display.Show("Fire"+(1+(int)(_elapsedSamples/44100%3)));
        if(!clock)
        {
            for(var i=1;i<=22;i++)if(_jumpers[i])_display.Show("Jumper"+i);
            for(var miss=1;miss<=3-_lives;miss++)_display.Show("Miss"+miss);
            if(_missLane>=0)_display.Show("Fallen"+(_missLane+1));
            if(_flashFrames>0)_display.Show("AmbuLight");
        }
        _display.End();_renderedVideo=visible;_hasRenderedVideo=true;_dirty=false;
    }
}
