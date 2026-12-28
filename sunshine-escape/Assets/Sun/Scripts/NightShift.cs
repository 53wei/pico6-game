using UnityEngine;
using static SunEscape.Art;

namespace SunEscape
{
 public partial class SunGame
 {
    public bool Night { get; private set; }
    const float Curfew=240, PatrolZ=DormHall.Walkway;
    static readonly Vector3 Bed=V(24.11f,1.13f,23.86f), Friend=V(14.57f,1.28f,23.77f),
        Ledger=V(7.15f,1.06f,25.12f), Latch=V(3.46f,1.43f,23), Seventh=V(22.25f,1.35f,24.31f);
    enum TaskAt { None, Dummy, Borrow, Read, Answer, Vault }
    TaskAt looking;
    Transform nightRoot,dummy,ghost,wardenName,roomieName,keyProp,book,watch,lightPool;
    CampusCast warden,roomie;
    Light torch;
    bool tucked,borrowed,readList,answered,outside,seen;
    float alarmCooldown,distraction,inspect,nightClock;
    int destination;
    Color daySun,dayAmbient,dayFog,daySky;
    float dayIntensity,fogNear,fogFar;
    CameraClearFlags dayFlags;

    static Light NightLight(Transform parent,Vector3 pos,string tint,float strength,float range){
        var l=Group(parent,"灯",pos).gameObject.AddComponent<Light>();
        l.type=LightType.Point;l.color=Ink(tint);l.range=range;l.intensity=strength;
        l.shadows=LightShadows.None;return l;
    }
    Transform NamePlate(Transform where,string title,string color){
        var label=Group(where,"夜班名牌",V(0,2.05f,0));
        Box(label,Vector3.zero,V(1.46f,.3f,.025f),color);
        Sign(label,title,V(0,0,-.019f),.163f,"FFF4D3");
        return label;
    }
    void BuildNight(){
        nightRoot=Group(transform,"熄灯以后",Vector3.zero);
        warden=CampusCast.Create(0,nightRoot);
        watch=warden.transform;
        wardenName=NamePlate(watch,"猫宿管  ·  查寝","A93739");
        roomie=CampusCast.Create(3,nightRoot);
        roomie.transform.position=Flat(Friend)+Vector3.up*.05f;
        roomieName=NamePlate(roomie.transform,"橘学委  ·  102","225772");
        keyProp=Group(roomie.transform,"借来的窗把手",V(.41f,.92f,.26f));
        Box(keyProp,Vector3.zero,V(.085f,.39f,.086f),"F6B141");
        Box(keyProp,V(.087f,.185f,0),V(.23f,.074f,.074f),"FFED91");
        dummy=Group(nightRoot,"被窝里的替身",V(24.78f,.82f,23.82f),-90);
        Ball(dummy,V(0,.067f,0),V(1.58f,.51f,.92f),"55A58A");
        Ball(dummy,V(-.55f,.18f,0),V(.52f,.47f,.64f),"FFF8CF");
        for(int s=-1;s<=1;s+=2)
            Box(dummy,V(-.55f+s*.108f,.22f,.288f),V(.093f,.026f,.044f),"263149");
        Sign(dummy,"Z  z  z",V(-.57f,.54f,.57f),.17f,"FFE29B",180);
        book=Group(nightRoot,"第七栏",V(7.12f,.9f,25.19f),-8);
        Box(book,Vector3.zero,V(.74f,.055f,.52f),"AA3934");
        for(int s=-1;s<=1;s+=2){
            Box(book,V(s*.18f,.042f,0),V(.34f,.035f,.48f),"FFF4BC");
            for(int k=0;k<6;k++)Box(book,V(s*.18f,.066f,.17f-.066f*k),V(.23f,.01f,.014f),"785143");
        }
        Sign(book,"点 名 册",V(0,.29f,-.09f),.16f,"FFC960");
        ghost=Group(nightRoot,"第七位同学",Seventh);
        Ball(ghost,Vector3.zero,V(.83f,.9f,.83f),"CAFFF0");
        Cyl(ghost,V(0,-.23f,0),.415f,.52f,"CAFFF0");
        for(int s=-2;s<=2;s++)
            Ball(ghost,V(s*.146f,-.49f,0),V(.23f,.25f,.64f),"CAFFF0");
        for(int s=-1;s<=1;s+=2)Ball(ghost,V(s*.143f,.057f,-.383f),V(.076f,.134f,.065f),"182844");
        Box(ghost,V(0,-.29f,-.422f),V(.32f,.2f,.025f),"226477");
        Sign(ghost,"07",V(0,-.29f,-.441f),.15f,"FFFFFF");
        NightLight(ghost,V(0,.04f,.55f),"61FEE7",.42f,2.7f);
        for(int k=0;k<3;k++){
            float x=DormHall.Center(k);
            NightLight(nightRoot,V(x,2.68f,23.36f),"FFBE77",1.2f,5.5f);
            NightLight(nightRoot,V(x,2.85f,18.83f),"FFBA60",1.52f,4.7f);
        }
        NightLight(nightRoot,V(-3,3.9f,30.45f),"FFB753",5.2f,7);
        torch=NightLight(nightRoot,Vector3.zero,"FFF3CF",1.38f,8);
        torch.type=LightType.Spot;torch.spotAngle=59;torch.innerSpotAngle=34;
        var beam=NightLight(watch,V(0,1.2f,.45f),"FF6239",4,6);
        beam.type=LightType.Spot;beam.spotAngle=80;
        beam.transform.localRotation=Quaternion.Euler(19,0,0);
        lightPool=Group(watch,"巡查方向",V(0,.014f,.95f));
        for(int i=0;i<3;i++)for(int s=-1;s<=1;s+=2)
            Beam(lightPool,V(0,0,i*.36f+.25f),V(.3f*s,0,i*.36f),.049f,"FF8149");
        nightRoot.gameObject.SetActive(false);
    }
    void EndNight(){
        if(!Night)return;
        nightRoot.gameObject.SetActive(false);Night=false;
        RenderSettings.sun.color=daySun;RenderSettings.sun.intensity=dayIntensity;
        RenderSettings.ambientLight=dayAmbient;RenderSettings.fogColor=dayFog;
        RenderSettings.fogStartDistance=fogNear;RenderSettings.fogEndDistance=fogFar;
        cam.clearFlags=dayFlags;cam.backgroundColor=daySky;
    }
    void RestartRound(){if(Night)BeginNight();else Begin(free);}
    public void BeginNight(){
        Begin(false);
        Night=true;timeLeft=Curfew;CrowdVisible(false);
        daySun=RenderSettings.sun.color;dayIntensity=RenderSettings.sun.intensity;
        dayAmbient=RenderSettings.ambientLight;dayFog=RenderSettings.fogColor;
        fogNear=RenderSettings.fogStartDistance;fogFar=RenderSettings.fogEndDistance;
        dayFlags=cam.clearFlags;daySky=cam.backgroundColor;
        RenderSettings.sun.color=Ink("83AFFF");RenderSettings.sun.intensity=.38f;
        RenderSettings.ambientLight=Ink("687DAF");RenderSettings.fogColor=Ink("243464");
        RenderSettings.fogStartDistance=5;RenderSettings.fogEndDistance=42;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Ink("15264E");
        nightRoot.gameObject.SetActive(true);
        tucked=readList=answered=borrowed=outside=seen=false;
        dummy.gameObject.SetActive(false);ghost.gameObject.SetActive(false);
        keyProp.gameObject.SetActive(true);book.gameObject.SetActive(true);torch.enabled=true;
        nightClock=alarmCooldown=distraction=inspect=0;
        watch.SetPositionAndRotation(V(7,.05f,PatrolZ),Quaternion.Euler(0,90,0));destination=1;
        Warp(V(22,.075f,21.62f),45);Physics.SyncTransforms();
        NightView();FindFocus();NightGuide(0);
        Say("熄灯了！先把枕头塞进被子，再去隔壁借窗把手。",4);
        UpdateUI();
    }
    int DormRoom(Vector3 p){
        if(p.z<DormHall.Front||p.z>26.02f||p.x<DormHall.Window||p.x>25.75f)return -1;
        return Mathf.Clamp(Mathf.FloorToInt((p.x-DormHall.Window)/7.5f),0,2);
    }
    void NightFocus(){
        looking=TaskAt.None;
        if(outside)return;
        var ray=RayNow;float best=.68f;
        int room=DormRoom(Here);
        void Try(TaskAt id,Vector3 p,string label){
            Vector3 v=p-ray.origin;float d=v.magnitude;
            if(d<.015f||d>3.64f||DormRoom(p)!=room)return;
            float w=Vector3.Dot(v/d,ray.direction)-.04f*d;
            if(w<=best||Physics.Raycast(ray.origin,v/d,Mathf.Max(0,d-.2f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return;
            best=w;looking=id;prompt=label;
        }
        if(!tucked)Try(TaskAt.Dummy,Bed,"用枕头替你睡觉");
        if(!borrowed)Try(TaskAt.Borrow,Friend,"向橘学委借窗把手");
        if(borrowed&&!readList)Try(TaskAt.Read,Ledger,"偷看点名册  ·  多了一个人");
        if(readList&&!answered)Try(TaskAt.Answer,Seventh,"替第七位同学答到");
        Try(TaskAt.Vault,Latch,borrowed?"装好把手，翻窗离校":"检查窗锁");
    }
    void NightUse(){
        switch(looking){
            case TaskAt.Dummy:
                tucked=true;dummy.gameObject.SetActive(true);audioFx.Play("paper");
                Say("替身已就位。按"+(VR?"右握把":" F ")+"让闹钟响，把宿管引回 103。",4);break;
            case TaskAt.Borrow:
                if(!tucked){Say("橘学委  /  103 床上没人，先去塞个枕头！");break;}
                borrowed=true;keyProp.gameObject.SetActive(false);audioFx.Play("pickup");
                Say("橘学委  /  西窗能开。别翻 101 的点名册。",3.4f);break;
            case TaskAt.Read:
                readList=true;book.gameObject.SetActive(false);ghost.gameObject.SetActive(true);audioFx.Play("hiss");
                Say("六人寝，第七栏写着你的名字。103 有人在等你。",4);break;
            case TaskAt.Answer:
                answered=true;ghost.gameObject.SetActive(false);audioFx.Play("bell");
                Say("有人替你答了一声「到」。宿管只数到了六。",3.5f);break;
            case TaskAt.Vault:
                if(!borrowed){Say("把手被拆了，去 102 找橘学委。");break;}
                outside=true;heat=0;seen=false;distraction=0;
                Warp(V(1.5f,.08f,23),-27);audioFx.Play("gate");Say("着陆成功！穿过北门，别再回宿舍了。");break;
            default:Say("进屋靠近目标，对准它再互动。",1.6f);break;
        }
        FindFocus();
    }
    void RingAlarm(){
        if(outside)return;
        if(alarmCooldown>0){Say("闹钟还要 "+Mathf.CeilToInt(alarmCooldown)+" 秒才能再响。",1.5f);return;}
        if(!tucked){Say("先摆好替身。闹钟响了，宿管就会去查 103。");return;}
        alarmCooldown=15;distraction=9;inspect=0;destination=2;
        audioFx.Play("bell");Say("103 的闹钟响了，猫宿管正在赶过去。");
    }
    bool CanSeePlayer(){
        var v=Flat(Here-watch.position);
        float d=v.magnitude;
        return !outside&&damageWait<=0&&d<(torch.enabled?8.3f:5.5f)
            &&(d<1.05f||Vector3.Dot(watch.forward,v.normalized)>.56f)&&Clear(watch.position,Here);
    }
    void Patrol(float step){
        float x=DormHall.Center(destination);
        bool moving=Mathf.Abs(watch.position.x-x)>.015f;
        if(moving){
            watch.rotation=Quaternion.Euler(0,x>watch.position.x?90:-90,0);
            watch.position=Vector3.MoveTowards(watch.position,V(x,.05f,PatrolZ),step*(distraction>0?4.35f:2.28f));
            if(Mathf.Abs(watch.position.x-x)<=.015f)inspect=Random.Range(1.65f,3.1f);
        }else{
            watch.rotation=Quaternion.identity;inspect-=step;
            if(inspect<=0&&distraction<=0)destination=(destination+Random.Range(1,3))%3;
        }
        seen=CanSeePlayer();
        if(seen&&heat<=0)audioFx.Play("alert",.7f);
        heat=Mathf.MoveTowards(heat,seen?5:0,step*(seen?(torch.enabled?3.2f:1.78f):2.1f));
        warden.Pose(moving?1:0,seen?1:.07f,0,nightClock);
        if(heat<5)return;
        if(--lives<=0){Finish(10);return;}
        Warp(V(22,.08f,21.62f),tucked?180:45);
        heat=0;seen=false;damageWait=4;flash=.65f;
        audioFx.Play("whistle");Say("抓回 103！任务进度保留，先等宿管走开。",3.2f);
    }
    void NightView(){
        torch.transform.SetPositionAndRotation(head.position,head.rotation);
        var dir=Flat(Here-roomie.transform.position);
        if(dir.sqrMagnitude>.01f)roomie.transform.rotation=Quaternion.LookRotation(dir);
        Face(wardenName);Face(roomieName);
        roomie.Pose(0,borrowed?.05f:.42f,0,nightClock);
        if(ghost.gameObject.activeSelf){
            ghost.position=Seventh+Vector3.up*(.11f*Mathf.Sin(3*nightClock));Face(ghost);
        }
    }
    void NightGuide(float step){
        if(outside){goal="穿过北门，别回头";via=answered?"七个人  /  六张床":"翻窗成功";finalPoint=exit;}
        else if(!tucked){goal="103  /  摆好替身";via="右侧下铺  ·  对准被子";finalPoint=Bed;}
        else if(!borrowed){goal="102  /  借窗把手";via="走出房门，去隔壁找橘学委";finalPoint=Friend;}
        else if(readList&&!answered){goal="103  /  谁在答到";via="可回去找第七人，或直接翻窗";finalPoint=Seventh;}
        else{goal="101  /  从西窗翻出";via=answered?"名单已齐  ·  西窗在左手边":"西窗在左，桌上有一本点名册";finalPoint=Latch;}
        int here=DormRoom(Here),there=DormRoom(finalPoint);
        nextPoint=finalPoint;
        if(here>=0&&here!=there){
            float x=DormHall.Center(here);
            nextPoint=V(x,.1f,Mathf.Abs(Here.x-x)>.72f?Mathf.Max(Here.z,21.5f):PatrolZ);
        }
        else if(here==0&&there==0&&Mathf.Abs(Here.z-23)>.64f&&Mathf.Abs(Here.x-7)<1.18f)
            nextPoint=V(7,.1f,23);
        else if(here<0&&there>=0){
            float x=DormHall.Center(there);
            if(Here.z>=26.02f&&Here.x>=3.25f&&Here.x<25.75f)nextPoint=V(Here.x<14.5f?1.8f:27,.1f,27.9f);
            else if(Here.z>=20.1f)nextPoint=V(Here.x<3.25f?1.8f:27,.1f,PatrolZ);
            else if(Mathf.Abs(Here.x-x)>1.02f||Here.z<17.25f)nextPoint=V(x,.1f,PatrolZ);
            else nextPoint=V(x,.1f,21.6f);
        }
        var v=Flat(nextPoint-Here);
        bearing=Vector3.SignedAngle(Flat(head.forward),v,Vector3.up);
        bool focused=nextPoint==finalPoint&&(
            (finalPoint==Bed&&looking==TaskAt.Dummy)||(finalPoint==Friend&&looking==TaskAt.Borrow)||
            (finalPoint==Seventh&&looking==TaskAt.Answer)||(finalPoint==Latch&&looking==TaskAt.Vault));
        targetMarker.gameObject.SetActive(!focused);
        float h=nextPoint!=finalPoint?1.28f:outside?2.55f:finalPoint==Friend?1.12f:.59f;
        targetMarker.position=nextPoint+Vector3.up*(h+.088f*Mathf.Sin(nightClock*3));Face(targetMarker);
        barrier.enabled=!outside;
        gateOpen=Mathf.MoveTowards(gateOpen,outside?1:0,step*2.7f);
        gateBar.localRotation=Quaternion.Euler(0,0,gateOpen*84);
        if(Here.z>32.3f&&Mathf.Abs(Here.x+3)<4.45f){
            if(outside)Finish(answered?9:8);else Warp(V(-3,.08f,28),0);
        }
    }
    void TickNight(bool use,bool alt,bool extra){
        timeLeft=Mathf.Max(0,timeLeft-Time.deltaTime);
        if(timeLeft<=0){Finish(10);return;}
        float s=dt;nightClock+=s;toastTime-=s;flash-=s;damageWait-=s;alarmCooldown-=s;distraction-=s;
        Move();FindFocus();
        if(extra){torch.enabled=!torch.enabled;audioFx.Play("click");}
        if(use)NightUse();else if(alt)RingAlarm();
        Patrol(s);if(phase!=Phase.Running)return;
        if(damageWait>3.95f)FindFocus();
        NightView();TickItems();NightGuide(s);UpdateUI();
    }
 }
}
