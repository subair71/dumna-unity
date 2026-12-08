using Dumna;
using UnityEditor.Build;
public static class RaceChecks
{
    static void Check(bool ok,string name){if(!ok)throw new BuildFailedException("Runner check failed: "+name);}
    static Trail Hit(Token type)
    {
        var run=new Trail(7);
        run.markers.Clear();
        run.markers.Add(new Marker(type,0,1.1f));
        return run;
    }
    public static void Run()
    {
        var log=Hit(Token.Log);log.Jump();log.Tick(.2f);Check(!log.dead,"jump");
        var arch=Hit(Token.Arch);arch.Slide();arch.Tick(.1f);Check(!arch.dead,"duck");
        var rock=Hit(Token.Rock);rock.Tick(.1f);Check(rock.dead,"collision");
        var coin=Hit(Token.Paw);coin.bonus=2;coin.Tick(.1f);coin.Tick(.1f);Check(coin.paws==2,"single collection");
        var slide=new Trail(1);slide.Jump();slide.Tick(.4f);slide.Slide();
        Check(slide.Rise>.9f,"continuous dive");
        for(int i=0;i<18;i++)slide.Tick(.01f);
        Check(slide.crouch>0&&slide.air==0,"dive lands");
        foreach(int fps in new[]{30,60,90,120})
        {
            var r=new Trail(fps);r.Steer(1);r.Steer(1);
            for(int j=0;j<fps;j++)r.Tick(1f/fps);
            Check(r.x==1,"steering");
            int zones=0;
            for(int i=0;i<fps*110;i++)
            {
                r.shield=1;
                r.Tick(1f/fps);
                zones|=1<<r.zone;
                Check(!r.dead && r.markers.Count<32 && r.Speed<=22,"endless run");
            }
            Check(zones==15,"four districts");
        }
        UnityEngine.Debug.Log("DUMNA CHECKS PASSED: controls, collision, rewards and four districts at 30/60/90/120 fps");
    }
}
