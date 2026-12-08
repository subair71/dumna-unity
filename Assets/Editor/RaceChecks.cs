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
        var gallop=new Gallop(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Gallop").text);
        foreach (int leg in new[]{0,1,2,3})
        {
            float begin=new[]{.653f,.565f,.08f,.168f}[leg];
            UnityEngine.Vector3 Paw(float time)
            {
                var p=UnityEngine.Vector3.zero;
                var r=UnityEngine.Quaternion.identity;
                foreach(int j in new[]{0,leg<2?1:2,8+leg*4,9+leg*4,10+leg*4,11+leg*4})
                {
                    gallop.Sample(time,j,out var shift,out var spin);
                    p+=r*shift;
                    r*=spin;
                }
                return p;
            }
            var first=Paw(begin+.012f);
            for(int j=1;j<=15;j++){
                var foot=Paw(begin+.012f+j*.01f);
                Check(UnityEngine.Mathf.Abs(foot.y-.067f)<.004f,"paw height "+leg);
                Check(UnityEngine.Mathf.Abs(foot.x-first.x+j*.01f*Gallop.Length)<.006f,"foot slip "+leg);
            }
        }
        UnityEngine.Debug.Log("DUMNA GALLOP PASS: four stance intervals, toe height and forward drift");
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
