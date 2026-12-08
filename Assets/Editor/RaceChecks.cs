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
        var sprint=new Gallop(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Sprint").text);
        foreach(float blend in new[]{0f,.25f,.5f,.75f,1f})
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
                    sprint.Sample(time,j,out var stride,out var swing);
                    shift=UnityEngine.Vector3.Lerp(shift,stride,blend);
                    spin=UnityEngine.Quaternion.Slerp(spin,swing,blend);
                    p+=r*shift;
                    r*=spin;
                }
                return p;
            }
            var first=Paw(begin+.012f);
            for(int j=1;j<=15;j++){
                var foot=Paw(begin+.012f+j*.01f);
                Check(UnityEngine.Mathf.Abs(foot.y-.067f)<.011f,"paw height "+leg);
                Check(UnityEngine.Mathf.Abs(foot.x-first.x+j*.01f*(Gallop.Length+1.69f*blend))<.006f,"foot slip "+leg);
            }
        }
        UnityEngine.Debug.Log("DUMNA GALLOP PASS: five speeds, four stance intervals, toe height and forward drift");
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
        var journal=new Journal();
        Check(!journal.Upgrade(0)&&!journal.Equip(1)&&!journal.Rescue(rock),"no unpaid rewards");
        journal.wallet=25;
        Check(journal.Rescue(rock)&&rock.protection==3&&!rock.dead&&journal.wallet==0,"continue cost");
        journal.wallet=240;rock.dead=true;
        Check(!journal.Rescue(rock)&&journal.wallet==240,"single continue");
        Check(journal.Upgrade(1)&&journal.Upgrade(1)&&journal.Upgrade(1)&&!journal.Upgrade(1)&&journal.wallet==0,"upgrade limit");
        var magnet=Hit(Token.Magnet);
        magnet.Configure(2,journal.levels);
        for(int i=0;i<10;i++)magnet.markers.Add(new Marker(Token.Paw,1,1.3f+i*.04f));
        magnet.Tick(.1f);
        Check(magnet.paws==15&&magnet.magnet==13&&magnet.peak==10,"magnet and streak");
        magnet.powerCount=7;magnet.collected=55;
        Check(journal.Complete(magnet,500,10)==75&&journal.wallet==90&&journal.records[2]==500,"three daily tasks");
        Check(journal.Complete(magnet,500,10)==0&&journal.wallet==90&&journal.runs==1,"single deposit");
        Check(journal.Complete(new Trail(9),500,10)==0,"no duplicate mission");
        journal.Date(11);
        Check(journal.mask==0&&journal.progress[0]==0,"daily reset");
        journal.wallet=120;
        Check(journal.Equip(1)&&journal.Equip(0)&&journal.Equip(1)&&journal.wallet==0,"coat ownership");
        foreach(int speed in new[]{0,1,2}){
            var course=new Trail(59);
            course.Configure(speed,journal.levels);course.StartAt(3);
            for(int i=0;i<6000;i++){
                course.protection=2;
                course.Tick(1f/30);
                Check(!course.dead&&course.markers.Count<32,"pace and pool");
                if(i%30!=0)continue;
                float at=-1;
                int blocked=0;
                foreach(var item in course.markers){
                    if(!item.IsHazard)continue;
                    if(item.at!=at){at=item.at;blocked=0;}
                    blocked|=1<<(item.lane+1);
                    Check(blocked!=7,"open route");
                }
            }
        }
        UnityEngine.Debug.Log("DUMNA DEN PASS: three paces, clear routes, missions, streak, magnet, rescue, upgrades and coats");
        UnityEngine.Debug.Log("DUMNA CHECKS PASSED: controls, collision, rewards and four districts at 30/60/90/120 fps");
    }
}
