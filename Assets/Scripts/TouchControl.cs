using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
sealed class TouchControl
{
    int id=-1;
    Vector2 origin;
    float start;
    bool tracking,consumed;
    // A quick tap that is not a swipe; two within a third of a second spend the power meter.
    float lastTap=-9;
    bool doubleTap;
    public bool TakeDoubleTap(){bool d=doubleTap;doubleTap=false;return d;}
    public void Clear(){tracking=false;id=-1;}
    void Up(Vector2 p)
    {
        if(!tracking||consumed)return;
        float now=Time.unscaledTime;
        float slop=Min(Screen.width,Screen.height)*.04f;
        if(now-start>.28f||(p-origin).sqrMagnitude>slop*slop)return;
        if(now-lastTap<.34f){doubleTap=true;lastTap=-9;}
        else lastTap=now;
    }
    void Down(int finger,Vector2 p)
    {
        if(tracking||p.y>Screen.safeArea.yMax-Screen.height*.115f)return;
        tracking=true;consumed=false;id=finger;origin=p;start=Time.unscaledTime;
    }
    void Drag(Trail run,Vector2 p,bool fast)
    {
        var d=p-origin;
        float t=Time.unscaledTime-start;
        float minSide=Min(Screen.width,Screen.height);
        float threshold=Clamp((Screen.dpi>0?Screen.dpi*.132f:minSide*.055f),minSide*.035f,minSide*.076f);
        threshold*=fast?.73f:1;
        if(t>.46f){origin=p;start=Time.unscaledTime;return;}
        if(d.sqrMagnitude<threshold*threshold)return;
        if(Abs(d.x)>Abs(d.y)){
            if(consumed&&Abs(d.x)<threshold*1.65f)return;
            Side(run,d.x>0?1:-1);
            // Let a longer sweep cross both lanes or flow into a jump.
            origin=p;start=Time.unscaledTime;consumed=true;return;
        }
        else if(d.y>0)run.Jump();else run.Slide();
        Clear();
    }
    // A sideways swipe takes the bend when one is coming up, otherwise it changes lane.
    static void Side(Trail run,int dir){if(!run.Turn(dir))run.Steer(dir);}
    float lean;
    public void Read(Trail run,bool fast,bool tilt=false)
    {
        // Phone tilt nudges the tiger within its lane; a small dead zone keeps it still when held flat.
        float a=tilt?Input.acceleration.x:0;
        a=Abs(a)<.05f?0:(a-Sign(a)*.05f)*2.6f;
        lean=Lerp(lean,Clamp(a,-1,1),1-Exp(-10*Time.unscaledDeltaTime));
        run.tilt=lean;
        if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))Side(run,-1);
        if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))Side(run,1);
        if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.Space))run.Jump();
        if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S))run.Slide();
        if(Input.GetKeyDown(KeyCode.B))doubleTap=true;
        if(Input.touchSupported && Application.isMobilePlatform)
        {
            for(int i=0;i<Input.touchCount;i++)
            {
                var f=Input.GetTouch(i);
                if(f.phase==TouchPhase.Began)Down(f.fingerId,f.position);
                if(!tracking||id!=f.fingerId)continue;
                if(f.phase!=TouchPhase.Canceled)Drag(run,f.position,fast);
                if(f.phase==TouchPhase.Ended)Up(f.position);
                if(f.phase==TouchPhase.Ended||f.phase==TouchPhase.Canceled)Clear();
            }
            if(Input.touchCount==0)Clear();
            return;
        }
        if(Input.GetMouseButtonDown(0))Down(0,Input.mousePosition);
        if(tracking)Drag(run,Input.mousePosition,fast);
        if(Input.GetMouseButtonUp(0)){Up(Input.mousePosition);Clear();}
    }
}
}
