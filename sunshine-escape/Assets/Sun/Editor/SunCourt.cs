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
    public static void Negative(){Begin("Negative");}
    static void ShootNegative(){
        if(frame==1){
            UnityEngine.Object.Destroy(rt);
            rt=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32){antiAliasing=2};
            a.cam.targetTexture=rt;a.cam.aspect=16f/9f;
            LostNegative.Stage(a,Get<Transform>("ghost"));
            foreach(var v in UnityEngine.Object.FindObjectsOfType<Canvas>())v.enabled=false;
        }
        if(frame>=6){
            a.cam.Render();
            var old=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();RenderTexture.active=old;
            File.WriteAllBytes(Path.Combine(dest,"Negative.jpg"),image.EncodeToJPG(95));
            UnityEngine.Object.Destroy(image);
            Done();
        }
    }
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
            Physics.SyncTransforms();Call(a.Photo?"AdvanceShot":a.Night?"NightGuide":"TickRoute",.04f);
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
        var night=NightChecks();while(night.MoveNext())yield return night.Current;
        var photo=PhotoChecks();while(photo.MoveNext())yield return photo.Current;
        TestBook();
        var album=AlbumChecks();while(album.MoveNext())yield return album.Current;
        Debug.Log("SUN TESTS PASSED");
    }
    static int FindPiece(NegativePuzzle p,int sought){
        for(int i=0;i<8;i++)if(p[i]==sought)return i;
        throw new Exception("Missing piece");
    }
    static int NextPiece(NegativePuzzle p){
        if(p.Held>=0)return FindPiece(p,p.Held);
        for(int i=0;i<8;i++)if(p[i]!=i)return i;
        return -1;
    }
    static void PointAt(int next){
        int from=Get<int>("focusTile");
        Call("AlbumStep",next%4-from%4,next/4-from/4);
    }
    static void Solve(NegativePuzzle p){
        for(int j=0;j<16&&!p.Done;j++){
            PointAt(NextPiece(p));Call("AlbumConfirm");
        }
    }
    static void TestBook(){
        var proof=new NegativePuzzle();
        for(int i=0;i<512;i++){
            proof.Deal(i);
            if(proof.Correct!=0||proof.Held!=-1||proof.Moves!=0)throw new Exception("Unexpected deal");
            for(int k=0;k<14;k++)proof.Pick(NextPiece(proof));
            if(proof.Moves!=7||!proof.Done)throw new Exception("Broken shuffle "+i);
        }
        Check(true,"512 deals each solve in seven swaps");
        proof.Pick(2);Check(proof.Held<0 && proof.Moves==7,"solved board is immutable");
        var fake=new Yearbook(true);
        Check(!fake.Read(11)&&!fake.Read(10)&&!fake.Read(14)&&!fake.Keep(null,11),"empty slots and older profiles");
        Check(!Yearbook.Decode("invalid")&&!Yearbook.Decode(new string('X',180001)),"invalid and oversized prints rejected");
        Check(fake.NoteBest(14,12)&&fake.NoteBest(14,9)&&!fake.NoteBest(14,10)&&!fake.NoteBest(14,5)&&fake.Best(14)==9,"keep only valid improvements");
        Check(fake.Best(11)==0&&fake.Best(17)==0,"independent personal records");
    }
    static System.Collections.IEnumerator AlbumChecks(){
        a.Pause();Call("ToCover");Call("OpenAlbum");yield return null;
        var board=Get<NegativePuzzle>("puzzle");var archive=Get<Yearbook>("yearbook");
        Check(a.phase==SunGame.Phase.Album&&Get<int>("page")==14,"open at rooftop");
        Check(Get<Texture2D>("albumImage").width==1600&&Get<Texture2D>("albumImage").height==900,"rooftop image aspect");Snap("Yearbook");
        Call("AlbumStep",1,0);Check(Get<int>("page")==10,"wrap last row");
        Call("AlbumStep",0,1);Check(Get<int>("page")==0,"wrap first column");Snap("Story");
        Call("AlbumAlternate");Check(Get<int>("page")==14,"shortcut to rooftop");
        Call("AlbumConfirm");Check(Get<bool>("sorting"),"start puzzle");Snap("NegativePuzzle");
        Call("AlbumStep",-1,0);Check(Get<int>("focusTile")==3,"wrap board left");
        Call("AlbumStep",0,-1);Check(Get<int>("focusTile")==7,"wrap board up");
        Call("AlbumConfirm");Check(board.Held==7&&board.Moves==0,"pick up a piece");
        Call("AlbumConfirm");Check(board.Held==-1&&board.Moves==0,"same tile cancels");
        Call("AlbumConfirm");Call("AlbumAlternate");Call("AlbumStep",1,0);
        Check(Get<bool>("reference")&&board.Held==7&&Get<int>("focusTile")==7,"reference freezes board");Snap("Reference");
        Call("AlbumBack");Check(!Get<bool>("reference")&&board.Held==7,"back dismisses only reference");
        Call("AlbumBack");Check(board.Held==-1&&Get<bool>("sorting"),"cancel selection before leaving");
        Call("AlbumBack");Check(!Get<bool>("sorting")&&(Get<int>("records")&(1<<14))==0,"quitting does not grant reward");
        Call("AlbumConfirm");
        Solve(board);
        Check(board.Done&&board.Moves==7&&archive.Best(14)==7,"restored negative and personal best");
        Check(Get<int>("records")==32767,"all fifteen endings, existing bits intact");Snap("Restored");
        Call("AlbumAlternate");Check(board.Moves==0&&!board.Done&&board.Held==-1,"reshuffle clears transient state");
        Call("AlbumBack");
        for(int page=11;page<=13;page++){
            Call("ReadPage",page);yield return null;
            var picture=Get<Texture2D>("albumImage");
            Check(picture&&picture.width==960&&picture.height==540,"retrieved personal print "+page);
            if(page==12)Snap("MyPhoto");
            Call("AlbumConfirm");Solve(board);
            Check(board.Done&&archive.Best(page)==7&&archive.Best(14)==7,"solved personal puzzle "+page);
            Call("AlbumConfirm");Check(!Get<bool>("sorting")&&Get<int>("page")==page,"return to same page "+page);
        }
        Call("AlbumBack");Check(a.phase==SunGame.Phase.Cover&&!Get<Texture2D>("albumImage"),"release album when leaving");
        Call("OpenAlbum");Call("ReadPage",6);Call("AlbumConfirm");yield return null;
        Check(a.phase==SunGame.Phase.Running&&!a.Photo&&!a.Night&&a.route==3,"replay canteen");
        Desk(-16);Check(a.form&&a.route==3,"delivery guidance after form");
        a.Pause();Call("ToCover");Call("OpenAlbum");Call("ReadPage",9);Call("AlbumConfirm");yield return null;
        Check(a.Night&&a.phase==SunGame.Phase.Running,"replay night");
        a.Pause();Call("ToCover");Call("OpenAlbum");Call("AlbumAlternate");yield return null;
        Check(a.Photo&&!a.Night&&Get<int>("gesture")==3,"unlocked flight pose");
        Call("ChangePose");Check(Get<int>("gesture")==0,"fourth pose wraps");
        for(int i=0;i<3;i++)Call("ChangePose");
        WalkToColor(0,false);WalkToColor(1,false);
        Check(Get<int[]>("poses")[0]==3,"record flight gesture");
        for(int j=0;j<96;j++)Call("AdvanceShot",.04f);
        Walk(14,4.1f);Call("SaveStand");yield return null;
        Check(a.finish==11&&Get<bool>("keptPrint"),"repeat capture stored");Snap("Wings");
        Call("OpenAlbum");Check(Get<int>("page")==11&&Get<bool>("personalPrint"),"open from result");
        Call("AlbumBack");Check(a.phase==SunGame.Phase.Results&&a.finish==11&&Get<RenderTexture>("classPhoto").IsCreated(),"return to live postcard");
        Call("ToCover");yield return null;
        Check(!Get<RenderTexture>("classPhoto").IsCreated(),"after album release camera");
    }
    public static void AlbumFilm(){Begin("AlbumFilm");}
    static void AlbumShot(){
        int n=written;
        var p=Get<NegativePuzzle>("puzzle");
        if(n==43)Call("OpenAlbum");
        if(n==98)Call("AlbumConfirm");
        if(n==142||n==181)Call("AlbumAlternate");
        if(n>=190&&n<470){
            if((n-190)%20==0)PointAt(NextPiece(p));
            if((n-190)%20==9)Call("AlbumConfirm");
        }
        if(n==474)Check(p.Done&&p.Moves==7&&Get<int>("records")==16384,"solo unlock");
        Record("SunshineEscape-Yearbook",578,true);
    }
    static void WalkToColor(int side,bool letter){
        if(letter){
            Vector3 mail=PhotoStage.Mail[side];Walk(mail.x,mail.z);
            Check(!Get<Transform[]>("airplanes")[side].gameObject.activeSelf,"plane collected "+side);
        }
        var p=PhotoStage.Spots[side];Walk(p.x,p.z);Call("SaveStand");
        Check(Get<EchoTake[]>("tracks")[side].Saved,"saved pad "+side);
    }
    static void SavePrint(){
        var image=Get<RenderTexture>("classPhoto");
        Check(image.IsCreated()&&image.width==1280&&image.height==720,"tripod output");
        var old=RenderTexture.active;
        RenderTexture.active=image;
        var t=new Texture2D(image.width,image.height,TextureFormat.RGB24,false);
        t.ReadPixels(new Rect(0,0,t.width,t.height),0,0);t.Apply();
        RenderTexture.active=old;
        var colors=t.GetPixels32();
        Check(colors.Count(c=>c.r>130&&c.r>c.b*1.35f)>3000&&colors.Count(c=>c.g>70&&c.g>c.r*1.22f)>3000,"class picture is rendered in color");
        File.WriteAllBytes(Path.Combine(dest,"ClassPhoto.png"),t.EncodeToPNG());
        UnityEngine.Object.Destroy(t);
    }
    static System.Collections.IEnumerator PhotoChecks(){
        var take=new EchoTake();take.Reset(Vector3.zero,350);
        take.Append(.04f,V(.04f,0),10);
        Check(Mathf.Abs(Mathf.DeltaAngle(take.At(.02f).yaw,0))<.03f,"heading crosses north");
        for(int i=0;i<3;i++){
            int rate=new[]{25,72,120}[i];
            take.Reset(V(0,0),0);
            for(int j=1;j<=rate*19;j++)take.Append(1f/rate,V(j/(float)rate,0),0);
            Check(Mathf.Abs(take.Duration-7)<.001f && Mathf.Abs(take.At(0).point.x-12)<.003f &&
                Mathf.Abs(take.At(2.32f).point.x-14.32f)<.003f && take.At(10).point.x==19,"seven-second window at "+rate);
        }
        var saved=new EchoTake();saved.Save(take);take.Reset(V(9,9),0);
        Check(saved.Saved && saved.At(9).point.x==19 && !take.Saved,"recordings do not alias");
        int previousMask=a.cam.cullingMask;
        a.cam.cullingMask=0;
        try{a.BeginPhoto();}
        finally{a.cam.cullingMask=previousMask;}
        var lens=Get<Camera>("tripod");
        Check(!lens.enabled&&(lens.cullingMask&1)!=0&&(lens.cullingMask&(1<<5))==0,"independent lens during XR masking");
        yield return null;
        Check(a.Photo&&!a.Night&&Get<int>("takeCount")==0,"studio entry");Snap("Studio");
        Call("SaveStand");Check(Get<int>("takeCount")==0,"reject recording outside a pad");
        Call("ChangePose");WalkToColor(1,false);
        Check(Get<int[]>("poses")[1]==1 && Get<int>("gesture")==2,"pose recorded and advanced");
        Check(Get<int>("takeCount")==1,"right first");
        float before=Get<float>("passTime");a.Pause();yield return null;yield return null;
        Check(Get<float>("passTime")==before,"pause during walk replay");a.Pause();
        WalkToColor(1,false);Check(Get<int>("takeCount")==1,"cannot overwrite occupied pad");
        Call("RedoShot",false);Check(Get<int>("takeCount")==1,"restart keeps saved pose");
        WalkToColor(0,false);Call("RedoShot",true);
        Check(Get<int>("takeCount")==1&&Get<EchoTake[]>("tracks")[1].Saved&&!Get<EchoTake[]>("tracks")[0].Saved,"undo respects order");
        Call("RedoShot",true);Call("RedoShot",true);
        Check(Get<int>("takeCount")==0 && Get<int>("gesture")==1,"empty undo restores gesture");
        Walk(PhotoStage.Mail[0].x,PhotoStage.Mail[0].z);
        for(int j=0;j<200;j++)Call("AdvanceShot",.04f);
        Walk(10.6f,4.45f);
        for(int j=0;j<200;j++)Call("AdvanceShot",.04f);
        Call("SaveStand");
        Check(Get<int>("mailCount")==0,"expired pickup excluded");
        for(int j=0;j<181;j++)Call("AdvanceShot",.04f);
        Check(Get<int>("mailCount")==0&&Get<int>("posed")==1,"only the last seven seconds were replayed");
        for(int ending=11;ending<=13;ending++){
            a.BeginPhoto();yield return null;
            bool extra=ending==12;
            WalkToColor(0,extra);WalkToColor(1,extra);
            Check(Get<int>("takeCount")==2&&Get<int>("posed")==0,"two recordings ready");
            Check(!Get<CampusCast[]>("doubles")[0].gameObject.activeSelf,"no first-person face overlap");
            for(int j=0;j<32;j++)Call("AdvanceShot",.04f);
            Look(0,-2);yield return null;
            Check(Get<int>("posed")==0&&a.timeLeft==7,"shutter waits for both");
            if(extra){
                for(int j=0;j<21;j++)Call("AdvanceShot",.04f);
                Look(0,-1);Snap("Replay");
            }
            if(extra)Walk(14,-6.16f);
            for(int j=0;j<90;j++)Call("AdvanceShot",.04f);
            Check(Get<int>("posed")==2&&a.timeLeft>0&&a.timeLeft<7,"timed shutter armed");
            if(extra){
                Check(Get<int>("mailCount")==3 && Get<Transform>("visitor").gameObject.activeSelf,"three letters invite 07");
                Look(0,-2);yield return null;Snap("Reunion");
            }
            if(ending!=13)Walk(14,4.1f);
            if(ending==11)Call("SaveStand");
            else for(int j=0;j<200&&a.phase==SunGame.Phase.Running;j++)Call("AdvanceShot",.04f);
            Check(a.finish==ending && Get<CampusCast>("graduate").gameObject.activeSelf==(ending!=13),"photo ending "+ending);
            yield return null;Snap("Photo"+ending);
            if(extra)SavePrint();
            Check(Get<bool>("keptPrint"),"local print stored "+ending);
            Call("RestartRound");
            Check(a.Photo&&Get<int>("takeCount")==0&&Get<Transform[]>("notices")[0].gameObject.activeSelf,"replay after photo");
        }
        Check((Get<int>("records")&16383)==16383,"first fourteen endings");
        a.Pause();Call("ToCover");yield return null;
        Check(!a.Photo&&!Get<Transform>("studio").gameObject.activeSelf&&!Get<RenderTexture>("classPhoto").IsCreated(),"studio released");
        a.BeginNight();yield return null;Check(a.Night&&!a.Photo,"return to dorm");
        a.Begin();yield return null;Desk(-16);Check(a.form&&!a.Night&&!a.Photo,"day interaction restored");
    }
    static void NightAction(float x,float y,float z,string action){
        Aim(new Vector3(x,y,z));
        Check(Get<object>("looking").ToString()==action,"night target "+action);
        a.Use();Call("NightGuide",.04f);
    }
    static void ChangeRoom(float from,float to){
        Walk(from,18.62f);Walk(to,18.62f);Walk(to,21.65f);
    }
    static System.Collections.IEnumerator NightChecks(){
        a.Begin();var ambient=RenderSettings.ambientLight;
        a.BeginNight();yield return null;
        Check(a.Night && a.lives==3 && Get<BoxCollider>("barrier").enabled && a.cam.clearFlags==CameraClearFlags.SolidColor,"night start");
        a.Pause();var t=a.timeLeft;var watch=Get<Transform>("watch");var p=watch.position;
        yield return null;yield return null;
        Check(t==a.timeLeft && watch.position==p,"night pause");a.Pause();
        a.Warp(V(5.24f,23),-90);NightAction(3.46f,1.43f,23,"Vault");
        Check(!Get<bool>("outside"),"no vault without handle");
        a.Warp(V(14.5f,21.6f),0);NightAction(14.57f,1.28f,23.77f,"Borrow");
        Check(!Get<bool>("borrowed"),"no handle before decoy");
        a.Warp(V(10.25f,22.98f),90);Aim(new Vector3(14.57f,1.28f,23.77f));
        Check(Get<object>("looking").ToString()=="None","no borrowing through wall");
        a.Warp(V(7,21.7f),180);
        watch.SetPositionAndRotation(V(7,18.62f),Quaternion.identity);Physics.SyncTransforms();
        Check(VisibleToWarden(),"inspection sees open doorway");
        a.Warp(V(9.06f,21.03f),180);Physics.SyncTransforms();
        Check(!VisibleToWarden(),"inspection blocked by wall");
        a.BeginNight();Call("TickNight",false,false,true);
        Check(!Get<Light>("torch").enabled,"flashlight toggle");
        a.Warp(V(13.3f,18.62f),-90);Physics.SyncTransforms();
        Check(!VisibleToWarden(),"lights out shortens range");
        Call("TickNight",false,false,true);
        Check(VisibleToWarden(),"light reveals runner");
        a.Warp(V(13.5f,18.62f),-90);
        for(int i=0;i<34;i++)Call("Patrol",.05f);
        Check(a.lives==2 && a.player.transform.position.z>21 && a.heat==0,"caught and returned");
        a.lives=1;typeof(SunGame).GetField("damageWait",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(a,0f);
        a.Warp(V(14.5f,21.62f),180);
        for(int i=0;i<100 && a.phase==SunGame.Phase.Running;i++)Call("Patrol",.05f);
        Check(a.finish==10,"caught final life");
        Call("RestartRound");Check(a.Night && a.lives==3 && !Get<bool>("tucked"),"night retry");
        a.timeLeft=.001f;yield return null;yield return null;Check(a.finish==10,"curfew");
        for(int story=0;story<2;story++){
            a.BeginNight();yield return null;
            if(story==0)Snap("NightStart");
            NightAction(24.11f,1.13f,23.86f,"Dummy");Call("RingAlarm");
            Check(Get<bool>("tucked")&&Get<int>("destination")==2&&Get<float>("distraction")>0,"alarm diversion");
            Call("Patrol",.05f);float until=Get<float>("alarmCooldown");
            Call("RingAlarm");Check(until==Get<float>("alarmCooldown"),"alarm cooldown");
            ChangeRoom(22,14.5f);yield return null;
            if(story==0){Look(0,10);Call("FindFocus");Snap("Borrow");}
            NightAction(14.57f,1.28f,23.77f,"Borrow");Check(Get<bool>("borrowed"),"handle");
            ChangeRoom(14.5f,7);Walk(7,23);
            if(story!=0){
                NightAction(7.15f,1.06f,25.12f,"Read");Check(Get<Transform>("ghost").gameObject.activeSelf,"seventh appears");
                ChangeRoom(7,22);Look(3,6);yield return null;Snap("Seventh");
                NightAction(22.25f,1.35f,24.31f,"Answer");Check(Get<bool>("answered"),"seventh answered");
                ChangeRoom(22,7);Walk(7,23);
            }
            Walk(5.43f,23);Look(-90,4);yield return null;
            if(story==0)Snap("Window");
            NightAction(3.46f,1.43f,23,"Vault");
            Check(Get<bool>("outside")&&!Get<BoxCollider>("barrier").enabled && a.player.transform.position.x<3.25f,"vault landed west");
            FinishWalk(8+story);yield return null;
            if(story==1)Snap("SeventhEnd");
        }
        Check((Get<int>("records")&2047)==2047,"all eleven endings");
        a.BeginNight();a.Warp(V(7.9f,10.2f),25);Look(25,-12);yield return null;Snap("NightWide");
        a.Warp(V(10.75f,14.5f),0);Look(0,-7);yield return null;
        var canvas=UnityEngine.Object.FindObjectOfType<Canvas>();
        var friend=Get<CampusCast>("roomie");var ghost=Get<Transform>("ghost");
        canvas.enabled=false;Get<Transform>("glove").gameObject.SetActive(false);
        Get<Transform>("targetMarker").gameObject.SetActive(false);Get<Light>("torch").enabled=false;
        watch.SetPositionAndRotation(V(9.48f,17.37f),Quaternion.Euler(0,157,0));
        friend.transform.position=V(12.23f,17.66f);
        ghost.gameObject.SetActive(true);Call("NightView");
        ghost.position=new Vector3(10.9f,1.89f,17.39f);Call("Face",ghost);Snap("DormCover");
        canvas.enabled=true;friend.transform.position=V(14.57f,23.77f);a.BeginNight();
        a.Warp(V(13.85f,18.64f),-90);Look(-90,3);yield return null;Snap("Patrol");
        a.Pause();Call("ToCover");yield return null;
        Check(!a.Night && !Get<Transform>("nightRoot").gameObject.activeSelf && a.cam.clearFlags==CameraClearFlags.Skybox && RenderSettings.ambientLight==ambient,"day lighting restored");
        a.Begin(true);yield return null;
        Check(Get<BoxCollider>("barrier").enabled && a.phase==SunGame.Phase.Running && !a.Night,"day gate and sandbox restored");
        a.Warp(V(7.9f,10.2f),25);Look(25,-12);yield return null;Snap("DormDay");
    }
    static bool VisibleToWarden()=>(bool)typeof(SunGame).GetMethod("CanSeePlayer",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(a,null);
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
    public static void PhotoFilm(){Begin("PhotoFilm");}
    static void PhotoShot(){
        if(frame<7)return;
        int n=written;
        // Play at 30 Hz. Only walking and camera aim are scripted, the game records the takes itself.
        if(n==0)a.BeginPhoto();
        void MoveTo(Vector3 p){
            var v=SunGame.Flat(p-a.player.transform.position);
            if(v.magnitude>.12f)a.Walk(v.normalized,3.65f,1f/30);
        }
        if(n<45)Look(0,-3);
        if(n>=45&&n<345){
            int side=n<195?0:1;
            int i=(n-45)%150;
            float turn=side==0?-1:1;
            if(i<70){
                Look(turn*Mathf.SmoothStep(0,38,Mathf.Min(1,i/16f)),7);
                MoveTo(PhotoStage.Mail[side]);
            }else{
                Look(turn*Mathf.SmoothStep(38,-29,Mathf.Min(1,(i-70)/22f)),12);
                if(i<119)MoveTo(PhotoStage.Spots[side]);
            }
            if(i==149){Call("SaveStand");Check(Get<int>("takeCount")==side+1,"film recording "+side);}
        }
        if(n>=345&&n<448){
            Look(0,-3);
            if(n<366)MoveTo(PhotoStage.Mail[2]);
        }
        if(n>=448&&n<556){
            Look(0,-3);
            MoveTo(PhotoStage.Spots[2]);
        }
        if(n==572)Call("SaveStand");
        if(n==590)Check(a.finish==12,"film seventh classmate");
        Record("SunshineEscape-Photo",684,false);
    }
    public static void NightFilm(){Begin("NightFilm");}
    static void NightShot(){
        if(frame<7)return;
        int n=written;
        float Ease(int lo,int hi)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,n));
        if(n==0){a.BeginNight();a.Warp(V(7.9f,10.2f),25);}
        if(n<74)Look(15+20*Ease(0,73),-12);
        if(n==74)a.Warp(V(22,21.62f),43);
        if(n>=74&&n<152)Look(43,8+9*Ease(89,146));
        if(n==104)NightAction(24.11f,1.13f,23.86f,"Dummy");
        if(n==152){a.Warp(V(22,18.51f),-90);Call("RingAlarm");}
        if(n>=152&&n<185)Look(-90,6);
        if(n==185)a.Warp(V(14.5f,21.56f),0);
        if(n>=185&&n<259)Look(0,8);
        if(n==216)NightAction(14.57f,1.28f,23.77f,"Borrow");
        if(n==259)a.Warp(V(7.17f,23.14f),0);
        if(n>=259&&n<328)Look(0,3+18*Ease(259,291));
        if(n==296)NightAction(7.15f,1.06f,25.12f,"Read");
        if(n==328)a.Warp(V(22,21.36f),4);
        if(n>=328&&n<435)Look(4,6);
        if(n==396)NightAction(22.25f,1.35f,24.31f,"Answer");
        if(n==435){a.Warp(V(5.56f,23),-90);Look(-90,5);}
        if(n==473)NightAction(3.46f,1.43f,23,"Vault");
        if(n>=475 && a.phase==SunGame.Phase.Running){
            a.Walk(new Vector3(-.45f,0,1).normalized,4.16f,1f/30f);
            Look(-25+17*Ease(494,540),-3);
        }
        if(n==570)Check(a.finish==9,"night film verified");
        Record("SunshineEscape-Night",635,false);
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
        if(!a.Photo && a.phase==SunGame.Phase.Running){Call("FindFocus");Call(a.Night?"NightGuide":"TickRoute",0f);Call("UpdateUI");}
        Canvas.ForceUpdateCanvases();a.cam.Render();
        var old=RenderTexture.active;RenderTexture.active=rt;
        pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);pixels.Apply();RenderTexture.active=old;
        if(!encoder.AddFrame(pixels))throw new Exception("Cannot record frame "+n);
        if(a.Night && new[]{40,124,166,206,282,370,455,535,604}.Contains(n))
            File.WriteAllBytes(Path.Combine(dest,"Night"+n+".png"),pixels.EncodeToPNG());
        if(a.Photo && new[]{24,85,176,232,327,426,477,558,612}.Contains(n))
            File.WriteAllBytes(Path.Combine(dest,"Grad"+n+".png"),pixels.EncodeToPNG());
        if(!a.Photo && !a.Night && !stills && new[]{80,151,203,320,361,467,561,635}.Contains(n))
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
        if(mode=="Negative"){ShootNegative();return;}
        if(mode=="Film"){Shot();return;}
        if(mode=="AlbumFilm"){AlbumShot();return;}
        if(mode=="PhotoFilm"){PhotoShot();return;}
        if(mode=="NightFilm"){NightShot();return;}
        if(mode=="LunchFilm"){LunchShot();return;}
        if(mode=="Verify"){
            if(checks==null)checks=Test();if(!checks.MoveNext())Done();return;
        }
        }catch(Exception e){Debug.LogException(e);encoder?.Dispose();Done(2);}
    }
}
}

