using System;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using System.Reflection;
using System.Linq;
using UnityEditor.Media;

namespace SunEscape.Editor {
[InitializeOnLoad]
public static class SunCourt{
    static string dest=>Path.GetFullPath("../SunChecks");
    const string key="sun.court.1";
    static int frame;
    static SunGame a;
    static RenderTexture rt;
    static int prev=-1;
    static SunCourt(){EditorApplication.update+=Tick;}
    public static void Verify(){Begin("Verify");}
    static System.Collections.IEnumerator checks;
    static T Get<T>(string k)=>(T)typeof(SunGame).GetField(k,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
    static void Check(bool b,string s){if(!b)throw new Exception("SUN FAILED "+s+" @ "+a.player.transform.position);Debug.Log("SUN OK "+s);}
    static Vector3 V(float x,float z)=>new Vector3(x,.07f,z);
    static void Walk(float x,float z){
        var target=V(x,z);var p=a.player.transform;
        for(int i=0;i<550;i++){
            var delta=SunGame.Flat(target-p.position);
            if(delta.magnitude<.105f)return;
            p.rotation=Quaternion.LookRotation(delta);
            a.Walk(delta.normalized,4f,.04f);
            Physics.SyncTransforms();Call("TickRoute",.04f);
            if(a.phase==SunGame.Phase.Results)return;
        }
        throw new Exception("SUN path blocked "+p.position+" to "+target);
    }
    static void Desk(float z){
        if(z!=-16){Walk(-9,-16);Walk(-9,z);}
        Walk(-19,z);
        a.player.transform.rotation=Quaternion.Euler(0,-90,0);Call("FindFocus");a.Use();
    }
    static void FinishWalk(int n){
        Walk(-3,25); Walk(-3,33.3f);
        Check(a.finish==n,"ending "+n+" "+a.titles[n]);
    }
    static System.Collections.IEnumerator Test(){
        for(int i=0;i<3;i++)yield return null;
        Check(a.phase==SunGame.Phase.Cover,"startup");Snap("Menu");
        a.Begin();yield return null;
        a.Pause();var t=a.timeLeft;yield return null;yield return null;
        Check(a.phase==SunGame.Phase.Pause && t==a.timeLeft,"pause");a.Pause();
        for(int run=0;run<=3;run++){
            a.Begin();yield return null;
            Desk(-16);Check(a.form,"collected at desk "+run);yield return null;
            if(run<2){
                int mode=run+1;int z=run==0?-5:6;Desk(z);
                Check(Get<int>("mini")==mode,"station "+mode);yield return null;
                a.PressMini();Check(a.heat>.4f && Get<int>("mini")==mode,"early press rejected");
                int step=0;
                while(Get<int>("mini")!=0){
                    if(Mathf.Abs(GetProp("Needle")-GetProp("Sweet"))<.06f){
                        if(step==0)Snap(run==0?"Approve":"Radio");
                        a.PressMini();step++;
                    }
                    yield return null;if(step>5||frame>600)throw new Exception("mini stuck");
                }
                Check((run==0?a.seal:a.radio)&&step==mode,"station clear "+mode);
                Walk(-9,z); Walk(-3,z);yield return null;
            }else if(run==2){
                a.route=2;Walk(-9,-16);Walk(-3,-14);Walk(3.45f,-7);
                yield return null;Snap("Track");
                foreach(var p in Get<Vector3[]>("race")){Walk(p.x,p.z);yield return null;}
                Check(a.running && a.rings==5,"five checkpoints");
                Walk(-3,10);yield return null;
            }else{
                Walk(-9,-16);Walk(-3,-16);Walk(-3,30.68f);
                a.player.transform.rotation=Quaternion.identity;
                a.Warp(V(-2.82f,28.17f),0);yield return null;
                Check(!Get<bool>("pass") && Get<BoxCollider>("barrier").enabled,"no pass before guard");
                a.Attack();yield return null;
                Check(Get<bool>("over")&&Get<int>("hits")>0,"guard stunned");
                Snap("Guard");
            }
            if(run==3)Walk(-3,33.45f);else FinishWalk(run);
            Check(a.finish==run,"full exit "+run);
            yield return null;
            if(run==0)Snap("Win");
        }
        a.Begin();yield return null;
        Desk(-16);
        a.Warp(V(-2.8f,30),0);yield return null;
        for(int i=0;i<18;i++){a.Walk(Vector3.forward,4,.04f);Call("TickRoute",.04f);}
        Check(a.player.transform.position.z<31.55f,"gate blocks with unsigned form");
        a.Begin();yield return null;
        a.Warp(V(-17.1f,-17.18f),-90);
        a.cam.transform.localRotation=Quaternion.Euler(36,0,0);
        Physics.SyncTransforms();Call("FindFocus");
        Check(Get<object>("focusThing")!=null,"prop focus");
        a.Use(); Check(Get<object>("held")!=null,"pickup");
        a.Attack();yield return null;Check(Get<object>("held")==null&&Get<int>("throws")==1,"throw");
        a.Begin();yield return null;
        a.Warp(V(-19.45f,-16.1f),0);yield return null;Call("FindFocus");
        a.Use();Check(Get<int>("meet")==1,"dialog");
        a.lives=1;a.Attack();yield return null;
        Check(a.heat>0,"provoked chase");
        for(int i=0;i<160&&a.phase==SunGame.Phase.Running;i++)yield return null;
        Check(a.finish==4,"caught");
        a.Begin();a.timeLeft=.005f;yield return null;yield return null;
        Check(a.finish==5,"timeout");
        Check((Get<int>("records")&63)==63,"all six earned");
        a.Begin(true);var time=a.timeLeft;yield return null;yield return null;
        Check(time==a.timeLeft,"sandbox no deadline");
        var bag=Get<System.Collections.IList>("things");
        var crowd=Get<System.Collections.IList>("actors");
        a.Warp(V(13,-19),90);yield return null;
        Call("Pickup",bag[10]);
        a.cam.transform.LookAt(new Vector3(21.69f,2.93f,-19));
        a.Attack();
        for(int tries=0;tries<48&&(Get<int>("badges")&1)==0;tries++)yield return null;
        Check(Get<int>("badges")==1,"basketball scored");
        a.Begin(true);yield return null;
        for(int j=0;j<3;j++)Call("Talk",crowd[1]);
        Call("Pickup",bag[1]);Call("Talk",crowd[1]);
        Check(Get<int>("badges")==3,"made peace");
        a.Begin(true);a.Warp(V(11,3),0);
        for(int i=0;i<3;i++)crowd[i].GetType().GetProperty("P").SetValue(crowd[i],V(10+i,4));
        Call("Pickup",bag[0]);Call("Extra");yield return null;
        Check(Get<int>("badges")==7,"math club and gold band");
        a.Pause();Snap("Clubs");a.Pause();
        a.Pause();Call("ToCover");yield return null;
        Check(a.phase==SunGame.Phase.Cover,"menu after replay");
        var lunches=LunchChecks();while(lunches.MoveNext())yield return lunches.Current;
        Debug.Log("SUN TESTS PASSED");
    }
    static void Aim(Vector3 target){
        Physics.SyncTransforms();
        var v=target-a.cam.transform.position;
        Look(Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,-Mathf.Atan2(v.y,SunGame.Flat(v).magnitude)*Mathf.Rad2Deg);
        Call("FindFocus");
    }
    static void CounterUse(int id){
        Vector3 at=FoodCourt.Counter(id);
        Walk(at.x,at.z-2.36f);
        Aim(at+new Vector3(0,1.34f,-.27f));
        Check(Get<int>("focusId")==3+id,"physical target "+id);
        a.Use();Call("TickRoute",.01f);
    }
    static Vector3 GuardPosition(){
        var guard=Get<object>("guard");
        return (Vector3)guard.GetType().GetProperty("P").GetValue(guard);
    }
    static void TakeLunch(){
        Desk(-16);a.route=3;Call("TickRoute",0f);
        Check(a.form&&Get<Vector3>("finalPoint")==FoodCourt.Counter(3),"delivery checkpoint");
        Walk(-9,-16);Walk(-9,18.3f);
        CounterUse(3);
        Check(Get<int>("courses")==0,"ticket issued");
        var dishes=Get<int[]>("order");
        Check(dishes.Distinct().Count()==3,"ticket permutation");
        CounterUse(dishes[1]);Check(Get<int>("courses")==0,"wrong dish");
        for(int j=0;j<3;j++){
            CounterUse(dishes[j]);
            Check(Get<int>("courses")==j+1,"meal progress "+j);
            if(j==0){
                CounterUse(dishes[j]);Check(Get<int>("courses")==1,"no duplicate food");
            }
        }
    }
    static void Deliver(){
        Walk(-9.45f,19.24f);Walk(-3,27.84f);
        Aim(GuardPosition()+Vector3.up*1.13f);
        Check(Get<object>("focusActor")==Get<object>("guard"),"guard ray");
        a.Use();Call("TickRoute",.04f);
        Check(Get<bool>("served") && Get<bool>("pass") && !Get<Transform>("tray").gameObject.activeSelf,"meal accepted");
        Walk(-3,33.4f);
        Check(a.finish==6,"delivery ending");
    }
    static System.Collections.IEnumerator LunchChecks(){
        a.Begin();yield return null;
        Check(Get<System.Collections.IList>("actors").Count==18,"canteen cast");
        Call("Canteen",3);Check(Get<int>("courses")==-1,"ticket requires form");
        TakeLunch();yield return null;
        Check(Get<Transform>("tray").gameObject.activeSelf,"full tray");
        Walk(-17.2f,13.46f);Look(-20,-13);yield return null;Snap("Canteen");
        // A clean in-engine cover still. Leave every gameplay object in its previous state.
        var ui=UnityEngine.Object.FindObjectOfType<Canvas>();
        var hand=Get<Transform>("glove").gameObject;
        var marker=Get<Transform>("targetMarker").gameObject;
        bool hadUi=ui.enabled,hadHand=hand.activeSelf,hadMarker=marker.activeSelf;
        try{
            ui.enabled=false;hand.SetActive(false);marker.SetActive(false);
            Snap("CanteenWide");
        }finally{
            ui.enabled=hadUi;hand.SetActive(hadHand);marker.SetActive(hadMarker);
        }
        Deliver();yield return null;Snap("Signed");
        a.Begin();yield return null;Check(Get<int>("courses")==-1 && Get<float>("rush")==0,"restart clears lunch");
        TakeLunch();CounterUse(3);
        Check(Get<float>("rush")>15 && !Get<bool>("pass"),"bell waits for guard");
        var start=GuardPosition();
        a.Pause();float seconds=Get<float>("rush");yield return null;yield return null;
        Check(seconds==Get<float>("rush")&&start==GuardPosition(),"pause stops crowd and rush timer");a.Pause();
        for(int i=0;i<120&&!Get<bool>("pass");i++)yield return null;
        Check(Get<bool>("pass") && Vector3.Distance(start,GuardPosition())>2.5f,"gate opens after departure");
        Walk(-7.4f,16.53f);Look(-66,-4);
        for(int i=0;i<96;i++)yield return null;
        Check(GuardPosition().x< -11,"guard reached queue");
        Snap("Rush");
        Walk(-3,24);Walk(-3,33.3f);
        Check(a.finish==7 && (Get<int>("records")&255)==255,"eighth ending recorded");
        yield return null;Snap("Secret");
        a.Begin(true);yield return null;TakeLunch();CounterUse(3);
        for(int i=0;i<120;i++)yield return null;
        Call("TickRoute",17f);
        Check(Get<bool>("returning")&&!Get<bool>("pass")&&Get<int>("courses")==3,"missed rush keeps order");
        for(int i=0;i<200 && Get<bool>("returning");i++)yield return null;
        Check(!Get<bool>("returning")&&Vector3.Distance(start,GuardPosition())<.6f,"guard returns");
        Deliver();
    }
    static float GetProp(string n)=>(float)typeof(SunGame).GetProperty(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
    // A captured in-engine montage. Cuts move between areas, interactions use the gameplay code.
    static MediaEncoder encoder;
    static Texture2D pixels;
    static int written;
    public static void Film(){Begin("Film");}
    static void Look(float yaw,float pitch=0){
        a.player.transform.rotation=Quaternion.Euler(0,yaw,0);
        typeof(SunGame).GetField("pitch",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(a,pitch);
        a.cam.transform.localRotation=Quaternion.Euler(pitch,0,0);
    }
    static void Shot(){
        if(frame<7)return;
        int n=written;
        float Ease(int start,int end)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,n));
        if(n==71)a.Begin();
        if(n>=72&&n<100){
            a.Walk(Vector3.left,2.15f,1/30f);Look(-90,7f*Ease(72,98));
        }
        if(n==105){Call("FindFocus");a.Use();Check(a.form,"film desk");}
        if(n==147){a.Warp(V(-19.48f,-16.45f),0);Look(0,9);}
        if(n==154){Call("FindFocus");a.Use();}
        if(n==222){a.Warp(V(-9,-15),1);a.route=1;}
        if(n>=223 && n<304){a.Walk(Vector3.forward,4.25f,1/30f);Look(9-18*Ease(223,300),0);}
        if(n==304){a.Warp(V(-18.48f,6),-90);Look(-90,7);}
        if(n==332){Call("FindFocus");a.Use();Check(Get<int>("mini")==2,"film radio");}
        if(n>332&&n<394&&Get<int>("mini")==2&& Mathf.Abs(GetProp("Needle")-GetProp("Sweet"))<.047f)a.PressMini();
        if(n==423){
            Check(a.radio,"film rang bell");a.Warp(V(-4,-9),34);
        }
        if(n>=424&&n<=510){Look(48-51*Ease(424,510));a.Walk(Vector3.forward,4.8f,1/30f);}
        if(n==511){
            a.Warp(V(13,-19),90);Look(90,-8);
            Call("Pickup",Get<System.Collections.IList>("things")[10]);
        }
        if(n==545)a.Attack();
        if(n>=545&&n<609)Look(90,-8f-12f*Mathf.Sin(Mathf.PI*Mathf.Clamp01((n-545)/35f)));
        if(n==625){Check((Get<int>("badges")&1)!=0,"film basket");a.Warp(V(-3,14),0);}
        if(n>=626&&n<752&&a.phase==SunGame.Phase.Running){
            a.Walk(Vector3.forward,4.66f,1/30f);Look(0,-4f*Ease(626,730));
        }
        if(n==758)Check(a.finish==1,"film exit");
        Record("SunshineEscape",838,true);
    }
    public static void LunchFilm(){Begin("LunchFilm");}
    // Fixed cuts frame the current ticket. All serving and handoff actions still use the gameplay ray.
    static void LunchShot(){
        if(frame<7)return;
        int n=written;
        if(n==0)a.Begin();
        if(n<24)a.Walk(Vector3.left,2.5f,1f/30f);
        if(n==25){Aim(new Vector3(-21,1.26f,-16));a.Use();Check(a.form,"film application");a.route=3;}
        if(n==60)a.Warp(V(-17.2f,13.46f),-20);
        if(n>=60 && n<129)Look(Mathf.Lerp(-26,5,Mathf.SmoothStep(0,1,(n-60)/68f)),-13f);
        if(n>=129&&n<354){
            int shot=(n-129)/45,local=(n-129)%45;
            int id=shot==0||shot==4?3:Get<int[]>("order")[shot-1];
            Vector3 at=FoodCourt.Counter(id);
            if(local==0)a.Warp(V(at.x,at.z-2.92f),0);
            if(local<14)a.Walk(Vector3.forward,1.03f,1f/30f);
            if(local<12)Look(0,Mathf.Lerp(-10,5,local/12f));
            if(local==14){
                Aim(at+new Vector3(0,1.34f,-.27f));a.Use();
                Check(shot==4?Get<float>("rush")>0:Get<int>("courses")==shot,"film serving "+shot);
            }
        }
        if(n==354)a.Warp(V(-7.4f,16.53f),-48);
        if(n>=354 && n<504)Look(Mathf.Lerp(-44,-74,Mathf.SmoothStep(0,1,(n-354)/145f)),-4);
        if(n==504)a.Warp(V(-3,18.15f),0);
        if(n>=504 && a.phase==SunGame.Phase.Running)a.Walk(Vector3.forward,4.32f,1f/30f);
        if(n==618)Check(a.finish==7,"film secret exit");
        Record("SunshineEscape-Canteen",683,false);
    }
    static void Record(string title,int frames,bool stills){
        int n=written;
        if(n==0){
            var path=Path.Combine(dest,title+".mp4");
            encoder=new MediaEncoder(path,new VideoTrackAttributes{width=(uint)rt.width,height=(uint)rt.height,
                frameRate=new MediaRational(30),includeAlpha=false,bitRateMode=VideoBitrateMode.High});
            pixels=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);
        }
        if(a.phase==SunGame.Phase.Running){Call("FindFocus");Call("TickRoute",0f);Call("UpdateUI");}
        Canvas.ForceUpdateCanvases();a.cam.Render();
        var old=RenderTexture.active;RenderTexture.active=rt;
        pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);pixels.Apply();RenderTexture.active=old;
        if(!encoder.AddFrame(pixels))throw new Exception("Cannot record frame "+n);
        if(!stills && new[]{80,151,203,320,361,467,561,635}.Contains(n))
            File.WriteAllBytes(Path.Combine(dest,"Lunch"+n+".png"),pixels.EncodeToPNG());
        if(stills && new[]{85,176,251,348,463,566,719,788}.Contains(n))
            File.WriteAllBytes(Path.Combine(dest,"Scene"+n+".png"),pixels.EncodeToPNG());
        if(++written>=frames){
            encoder.Dispose();encoder=null;
            UnityEngine.Object.Destroy(pixels);
            Debug.Log("SUN FILM "+written+" frames");Done();
        }
    }
    static void Begin(string name){Directory.CreateDirectory(dest);EditorSceneManager.OpenScene(CampusBuild.Level);SessionState.SetString(key,name);EditorApplication.EnterPlaymode();}
    static void Snap(string name){
        if(!rt){rt=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32);rt.antiAliasing=2;a.cam.targetTexture=rt;}
        Call("UpdateUI");Canvas.ForceUpdateCanvases();
        a.cam.Render();var old=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(dest,name+".png"),tex.EncodeToPNG());RenderTexture.active=old;
        UnityEngine.Object.Destroy(tex);Debug.Log("SUN SNAP "+name);
    }
    static void Call(string n,params object[] vals)=>typeof(SunGame).GetMethod(n,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(a,vals);
    static void Done(int code=0){SessionState.EraseString(key);Debug.Log("SUN END "+code); EditorApplication.Exit(code);}
    static void Tick(){
        string mode=SessionState.GetString(key,"");
        if(!Application.isPlaying || mode=="" || Time.frameCount<3||Time.frameCount==prev)return;
        prev=Time.frameCount;
        try{
        frame++;
        if(frame==1){
            a=UnityEngine.Object.FindObjectOfType<SunGame>();Time.captureFramerate=30;
            ShaderUtil.allowAsyncCompilation=false;
            rt=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32);rt.antiAliasing=2;a.cam.targetTexture=rt;
        }
        if(mode=="Film"){Shot();return;}
        if(mode=="LunchFilm"){LunchShot();return;}
        if(mode=="Verify"){
            if(checks==null)checks=Test();if(!checks.MoveNext())Done();return;
        }
        }catch(Exception e){Debug.LogException(e);encoder?.Dispose();Done(2);}
    }
}
}

