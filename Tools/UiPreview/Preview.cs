using System;using System.IO;using System.Linq;using System.Reflection;using System.Text.Json;using UnityEngine;using Dumna;
static class Preview{
  const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  static DumnaGame g;
  static object Get(string n)=>typeof(DumnaGame).GetField(n,F).GetValue(g);
  static void Set(string n,object v){var f=typeof(DumnaGame).GetField(n,F);f.SetValue(g,v is int i&&f.FieldType.IsEnum?Enum.ToObject(f.FieldType,i):v);}
  static void Call(string n)=>typeof(DumnaGame).GetMethod(n,F).Invoke(g,null);
  static void Shot(string name,int mode,float age,Action before=null){
    Time.unscaledTime+=10; Set("mode",mode); before?.Invoke(); if(mode!=1){Call("Update");Call("Update");} Call("DrawScreens");
    Time.unscaledTime+=age; Record.Calls.Clear(); Call("DrawScreens");
    Directory.CreateDirectory("out");
    File.WriteAllText($"out/{name}.json",JsonSerializer.Serialize(Record.Calls));
  }
  static void Main(){
    Screen.width=1080;Screen.height=2340;Screen.safeArea=new Rect(0,0,1080,2250);
    g=new DumnaGame(); Call("Start");
    var book=(Journal)Get("book"); book.wallet=840; book.metres=3400; book.runs=12; book.boxes=2; book.progress[0]=260; book.progress[1]=31; book.mask=2; book.records[1]=612; book.longest=612; book.maps=3; book.gift=0; book.consecutive=3;
    Shot("home",0,2);
    Shot("home-locked",0,2,()=>Set("selected",2));
    Set("selected",0); Call("ResetTrail");
    Shot("run",1,.12f,()=>{var t=(Trail)Get("trail"); t.distance=251; t.paws=40; t.shield=5; t.magnet=3; t.shieldLevel=1; t.markers.Clear(); t.markers.Add(new Marker(Token.Log,0,t.distance+6)); t.x=0;
      Call("DrawScreens"); t.paws=47; });
    Shot("run-fire",1,.12f,()=>{var t=(Trail)Get("trail"); t.distance=300; t.paws=52; t.stumble=6; t.stumbles=1; t.chase=3; t.multiplier=4; t.markers.Clear();});
    Shot("run-bend",1,.12f,()=>{var t=(Trail)Get("trail"); t.distance=300; t.stumble=0; t.chase=16; t.markers.Clear(); while(!t.TurnPending){t.markers.Clear(); t.Tick(.02f);} });
    Shot("pause",2,2);
    Shot("result",3,1.3f,()=>{var t=(Trail)Get("trail"); t.dead=true; t.crash=Token.Log; Set("record",true); Set("dailyBonus",0); Set("written",50);});
    Shot("rescue",6,.5f);
    Shot("camp",8,2,()=>{Call("OpenCamp");});
    Shot("den",5,2,()=>{book.missionProgress[0]=320; book.missionProgress[1]=12; book.missionSet=2;});
    Shot("settings",4,2);
    Shot("spin",10,2);
    Shot("social",11,2);
    Shot("shop",8,2,()=>{Call("OpenCamp"); var c=typeof(DumnaGame).GetField("camp",F).GetValue(g); c.GetType().GetField("section").SetValue(c,2);});
    Shot("guide",7,2);
    // Temple Run style power: meter ready, boosting, and the Head Start prompt.
    book.headStarts=2;
    Shot("run-power",1,.12f,()=>{var t=(Trail)Get("trail"); t.won=false; t.dead=false; t.distance=420; t.paws=60; t.power=1; t.markers.Clear();});
    Shot("run-boost",1,.12f,()=>{var t=(Trail)Get("trail"); t.won=false; t.distance=460; t.boost=3; t.boostSpan=5; t.markers.Clear();});
    Shot("run-headstart",1,.12f,()=>{Call("ResetTrail"); var t=(Trail)Get("trail"); t.markers.Clear();});
    // Forks and gaps.
    ((Settings)Get("prefs")).challenge=0; Call("ResetTrail");
    Shot("run-fork",1,.12f,()=>{Call("ResetTrail"); var t=(Trail)Get("trail"); while(!(t.TurnPending&&t.bendFork)){t.markers.Clear(); t.Tick(.02f);} t.markers.Clear();});
    Shot("run-gap",1,.12f,()=>{Call("ResetTrail"); var t=(Trail)Get("trail"); while(t.distance<Trail.Gaps[0]-14){t.markers.RemoveAll(m=>m.type!=Token.Gap); if(t.TurnPending)t.Turn(t.bendDir); t.Tick(.02f);} t.markers.RemoveAll(m=>m.type!=Token.Gap);});
    Shot("den-skills",5,2,()=>{var d=typeof(DumnaGame).GetField("den",F).GetValue(g); d.GetType().GetField("page").SetValue(d,2);});
    // LEVELS mode: picker on Home, level label in the HUD, stars on the result.
    var prefs=(Settings)Get("prefs"); prefs.challenge=1; book.levelOpen=4; book.levelPick=3; book.levelStars[1]=3; book.levelStars[2]=2; book.levelStars[3]=1;
    Call("ResetTrail");
    Shot("home-levels",0,2);
    Shot("map",12,1,()=>{for(int i=1;i<=17;i++)book.levelStars[i]=1+i%3; book.levelOpen=18; book.levelPick=18; book.levelOpened=false; typeof(DumnaGame).GetField("views",F).GetValue(g); });
    Shot("map-chapter2",12,1,()=>{var v=((System.Array)typeof(DumnaGame).GetField("views",F).GetValue(g)).GetValue(12); v.GetType().GetField("picked",F).SetValue(v,0); v.GetType().GetField("scroll",F).SetValue(v,2150f);});
    Shot("map-card",12,1,()=>{var v=((System.Array)typeof(DumnaGame).GetField("views",F).GetValue(g)).GetValue(12); v.GetType().GetField("picked",F).SetValue(v,20);});
    Shot("run-boss",1,.12f,()=>{book.levelPick=20; Call("ResetTrail"); var t=(Trail)Get("trail"); t.distance+=20; t.markers.Clear();});
    Shot("den-tigers",5,2,()=>{var d=typeof(DumnaGame).GetField("den",F).GetValue(g); d.GetType().GetField("page").SetValue(d,3);});
    Shot("run-level",1,.12f,()=>{var t=(Trail)Get("trail"); t.distance=420; t.paws=40; t.markers.Clear();});
    Shot("result-level",3,1.6f,()=>{var t=(Trail)Get("trail"); t.won=true; t.distance=1000; t.collected=52; t.stumbles=0; t.paws=150; book.levelPick=4; book.levelOpen=4; book.levelOpened=true; Set("record",false); Set("dailyBonus",0);});
    Shot("result-level-2star",3,1.6f,()=>{var t=(Trail)Get("trail"); t.won=true; t.distance=1000; t.collected=20; t.stumbles=0; t.paws=110; book.levelOpened=false;});
    foreach(var t in Record.Textures.Values){ if(t.pixels==null)continue; var b=new byte[t.width*t.height*4]; for(int i=0;i<t.pixels.Length;i++){var p=t.pixels[i];b[4*i]=p.r;b[4*i+1]=p.g;b[4*i+2]=p.b;b[4*i+3]=p.a;} File.WriteAllBytes($"out/tex{t.id}_{t.width}x{t.height}.raw",b);}
    Console.WriteLine("ok");
  }
}
