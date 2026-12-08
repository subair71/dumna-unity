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
    public void Clear(){tracking=false;id=-1;}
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
            run.Steer(d.x>0?1:-1);
            // Let a longer sweep cross both lanes or flow into a jump.
            origin=p;start=Time.unscaledTime;consumed=true;return;
        }
        else if(d.y>0)run.Jump();else run.Slide();
        Clear();
    }
    public void Read(Trail run,bool fast)
    {
        if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))run.Steer(-1);
        if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))run.Steer(1);
        if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.Space))run.Jump();
        if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S))run.Slide();
        if(Input.touchSupported && Application.isMobilePlatform)
        {
            for(int i=0;i<Input.touchCount;i++)
            {
                var f=Input.GetTouch(i);
                if(f.phase==TouchPhase.Began)Down(f.fingerId,f.position);
                if(!tracking||id!=f.fingerId)continue;
                if(f.phase!=TouchPhase.Canceled)Drag(run,f.position,fast);
                if(f.phase==TouchPhase.Ended||f.phase==TouchPhase.Canceled)Clear();
            }
            if(Input.touchCount==0)Clear();
            return;
        }
        if(Input.GetMouseButtonDown(0))Down(0,Input.mousePosition);
        if(tracking)Drag(run,Input.mousePosition,fast);
        if(Input.GetMouseButtonUp(0))Clear();
    }
}
}
