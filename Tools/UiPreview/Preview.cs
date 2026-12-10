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
    foreach(var t in Record.Textures.Values){ if(t.pixels==null)continue; var b=new byte[t.width*t.height*4]; for(int i=0;i<t.pixels.Length;i++){var p=t.pixels[i];b[4*i]=p.r;b[4*i+1]=p.g;b[4*i+2]=p.b;b[4*i+3]=p.a;} File.WriteAllBytes($"out/tex{t.id}_{t.width}x{t.height}.raw",b);}
    Console.WriteLine("ok");
  }
}
