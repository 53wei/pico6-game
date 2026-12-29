using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using static SunEscape.Art;

namespace SunEscape
{
 [DefaultExecutionOrder(200)]
 public partial class SunGame:MonoBehaviour
 {
    public enum Phase { Cover,Running,Pause,Results,Album }
    public Phase phase{get;private set;}
    public int finish{get;private set;}
    public bool form,seal,radio,running;
    public float timeLeft,heat; public int lives,rings,route;
    float pitch,vertical,stride,stepClock,attackClock,flash,damageWait,toastTime,miniTime,fireTimer,slowTimer,shieldTimer,rumour,zoom;
    int mini,success,throws,hits,meet,records;
    bool xrPhoto,xrUse,xrAttack,xrNext,xrPause,xrExtra,snapReady=true,wasVR,free,muted;
    string message;
    public Camera cam;
    public CharacterController player;
    Transform head,hero,targetMarker,gateBar,glove,laser,laserDot;
    readonly List<CampusCast> lineup=new List<CampusCast>();
    Sfx audioFx;
    readonly Vector3[] desks={V(-21,.035f,-16),V(-21,.035f,-5),V(-21,.035f,6)};
    readonly Vector3[] race={V(3.4f,.05f,-3),V(13.6f,.05f,-13.1f),V(24.2f,.05f,-2),V(20.6f,.05f,11.6f),V(4.4f,.05f,8.8f)};
    readonly string[] routeNames={"教务处  /  盖章离校","广播室  /  提前放学","操场  /  阳光跑","食堂  /  外卖离校"};
    public readonly string[] titles={"合法早退","全员被自愿放学","逃跑也算阳光跑","校门口的传说","留校先进个人","自愿参加晚自习","外卖员免签","全校加餐",
        "翻窗优等生","六人寝的第七声到","查寝全勤奖",
        "同一天毕业了三次","第七张笑脸","摄影师缺席","这次换我按快门"};
    readonly string[] epilogues={
        "你用整整一张纸，证明了自己有资格出去晒太阳。\n明天请带上这份证明的复印件。",
        "一声下课铃，三千人准时消失。\n学校决定表彰你大幅降低了晚自习用电量。",
        "系统把你逃跑的轨迹，认定为本学期最佳运动纪录。\n你被选为下届阳光跑领队。",
        "大鹅在检讨里写道，学生身手矫健，建议直接毕业。\n你被录进了下一版校园安全宣传片。",
        "你的检讨写得太好，被印成了优秀范文。\n下周一，请你在全校面前再读一遍。",
        "傍晚六点，太阳准时下班。\n你准时坐进教室，继续学习如何拥抱自然。",
        "鹅队长签收了晚饭，顺手签了你的离校单。\n教务处把今天算成了校外实习。",
        "食堂说免费续饭，全校第一个到的是门卫。\n次日校规新增一条，门卫请自带饭盒。",
        "你翻出一楼的窗户，创造了学校的跳高纪录。\n第二天，体育部来宿舍挑人，带走了你的枕头。",
        "点名册上只有六个人，第七声「到」却跟你出了校门。\n第二天，你的空床上多了一张盖好章的离校单。",
        "宿管说，今晚每次查寝都能看见你。\n你获得了全勤奖。奖品是一只更响的闹钟。",
        "照片上有三个你。教务处认定你修满了三份学分。\n毕业证只有一张，学费倒是按三份收的。",
        "三架纸飞机拼出一张从没发出去的邀请函。\n这次冲洗出来的照片上，07 也在笑。",
        "帮所有人拍完毕业照，你才想起快门已经按下。\n明年照片背面多了一行小字，摄影也是到场。",
        "照片背后写着「摄影师不计入人数」。\n六种笔迹在下面各补了一个字。我们等你入镜。"};
    Vector3 Here=>player.transform.position;
    Vector3 exit=V(-3,.1f,31.4f);
    float dt=>Mathf.Min(.05f,Time.deltaTime);
    public static Vector3 Flat(Vector3 p)=>new Vector3(p.x,0,p.z);
    float Dist(Vector3 p)=>Flat(p-Here).magnitude;
    bool VR=>SunXR.Active;
    Ray RayNow=>VR?SunXR.Aim:new Ray(head.position,head.forward);
    void Start(){
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=Application.platform==RuntimePlatform.WebGLPlayer?-1:90;
        Application.runInBackground=true;
        var sky=Group(transform,"Sunlight",Vector3.zero);
        sky.rotation=Quaternion.LookRotation(new Vector3(.82f,-.89f,.46f));
        var l=sky.gameObject.AddComponent<Light>();l.type=LightType.Directional;l.color=Ink("FFF0CF");l.intensity=.78f;
        l.shadows=LightShadows.Hard;l.shadowStrength=.82f;
        RenderSettings.sun=l;
        RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=Ink("BDC2D0");
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=16;
        RenderSettings.fogEndDistance=86;RenderSettings.fogColor=Ink("FFEBC9");
        RenderSettings.skybox=new Material(Resources.Load<Shader>("Sky"));
        var body=Group(transform,"Player",Vector3.zero);
        player=body.gameObject.AddComponent<CharacterController>();
        player.center=V(0,.93f,0);player.height=1.84f;player.radius=.3f;player.skinWidth=.028f;player.stepOffset=.27f;
        head=Group(body,"Head",V(0,1.63f,0));cam=head.gameObject.AddComponent<Camera>();
        cam.tag="MainCamera";cam.nearClipPlane=.035f;cam.farClipPlane=130;cam.allowHDR=false;cam.backgroundColor=Ink("8FD9F5");cam.clearFlags=CameraClearFlags.Skybox;
        head.gameObject.AddComponent<AudioListener>();SunXR.Install(cam);
        audioFx=new Sfx(head.gameObject);
        records=Application.isBatchMode?0:PlayerPrefs.GetInt("sun.ends",0);muted=PlayerPrefs.GetInt("sun.mute",0)>0;audioFx.Mute(muted);
        var map=Group(transform,"向阳大学",Vector3.zero);
        CampusYard.Build(map);School.Build(map);FoodCourt.Build(map);DormHall.Build(map);
        for(int i=0;i<3;i++){
            var desk=Props.Station(i,map);desk.position=desks[i];
            Solid(desk,V(0,.51f,0),V(.9f,1.02f,1.42f));
        }
        Art.Batch(map);
        BuildRoute();
        BuildActors();
        BuildItems();BuildLunch();BuildNight();
        yearbook=new Yearbook(Application.isBatchMode);
        BuildInterface();
        Cover();
        Debug.Log("SUN READY   "+actors.Count+" NPC  "+things.Count+" props");
    }
    public void Warp(Vector3 point,float yaw){
        player.enabled=false;player.transform.SetPositionAndRotation(point,Quaternion.Euler(0,yaw,0));player.enabled=true;
        vertical=0;pitch=0;
        if(!VR){head.localPosition=V(0,1.63f,0);head.localRotation=Quaternion.identity;}
    }
    void Cover(){
        CloseStudio();EndNight();phase=Phase.Cover;mini=0;
        Warp(V(7.5f,.08f,3.3f),-61);
        if(!VR)head.localPosition=V(0,1.05f,0);
        cam.fieldOfView=Mathf.Max(45f,2*Mathf.Atan(.685f/Mathf.Max(.65f,cam.aspect))*Mathf.Rad2Deg);
        hero.gameObject.SetActive(true);hero.SetPositionAndRotation(Here,player.transform.rotation);
        CrowdVisible(false); targetMarker.gameObject.SetActive(false);
        glove.gameObject.SetActive(false);laser.gameObject.SetActive(false);laserDot.gameObject.SetActive(false);
        Lock(false);ui.ShowScreen();
    }
    void Lock(bool locked){
        Cursor.lockState=locked&&!VR?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!locked&&!VR;
    }
    public void Begin(bool explore=false){
        CloseStudio();EndNight();free=explore;form=seal=radio=running=false;
        lives=3;timeLeft=300;heat=damageWait=flash=fireTimer=slowTimer=shieldTimer=rumour=attackClock=zoom=0;
        route=0;mini=success=throws=meet=rings=hits=0;finish=-1;stride=stepClock=0;
        held=null;gateOpen=0;ResetItems();ResetCrowd();ResetLunch();
        hero.gameObject.SetActive(false);CrowdVisible(true);Physics.SyncTransforms();
        Warp(V(-16.9f,.08f,-16),-90);cam.fieldOfView=68;
        phase=Phase.Running;Lock(true);ui.ShowScreen();audioFx.Play("start");
        Say(explore?"自由课间  /  不限时试玩，不计入结局档案。":"广播  /  全员自愿参加阳光跑，缺席按旷课处理。",4);
        TickRoute(0);FindFocus();UpdateUI();
    }
    void RestartRound(){
        if(Photo)BeginPhoto();
        else if(Night)BeginNight();
        else Begin(free);
    }
    void OnApplicationFocus(bool focus){if(!focus && phase==Phase.Running && !VR && !Application.isBatchMode)Pause();}
    public void Pause(){
        if(phase==Phase.Running){
            phase=Phase.Pause;Lock(false);Physics.simulationMode=SimulationMode.Script;
        }else if(phase==Phase.Pause){
            phase=Phase.Running;Lock(true);Physics.simulationMode=SimulationMode.FixedUpdate;
        }
        ui.ShowScreen();
    }
    void OnDestroy(){ClearImage();if(classPhoto){classPhoto.Release();Destroy(classPhoto);}Physics.simulationMode=SimulationMode.FixedUpdate;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    void ToCover(){
        Physics.simulationMode=SimulationMode.FixedUpdate;
        if(held!=null)Release(false);
        Cover();
    }
    void SetSound(){
        muted=!muted;audioFx.Mute(muted);audioFx.Play("click");
        PlayerPrefs.SetInt("sun.mute",muted?1:0);PlayerPrefs.Save();
    }
    static bool Escaped(int outcome)=>outcome<4 || outcome==6 || outcome==7 || outcome==8 || outcome==9 || outcome==11 || outcome==12;
    void Finish(int outcome){
        if(phase!=Phase.Running)return;
        phase=Phase.Results;finish=outcome;mini=0;Lock(false);
        if(!free){
            records|=1<<finish;
            if(!Application.isBatchMode)PlayerPrefs.SetInt("sun.ends",records);
            int seconds=Mathf.CeilToInt(300-timeLeft);
            if(!Photo && !Night && !Application.isBatchMode && Escaped(finish) && seconds<PlayerPrefs.GetInt("sun.best",999))PlayerPrefs.SetInt("sun.best",seconds);
            PlayerPrefs.Save();
        }
        audioFx.Play(Escaped(outcome)?"win":"loss");ui.ShowScreen();
    }
    void Say(string s,float seconds=2.5f){message=s;toastTime=seconds;}
    bool Key(KeyCode key)=>Input.GetKeyDown(key);
    static bool Edge(bool down,ref bool last){bool e=down&&!last;last=down;return e;}
    void Update(){
        if(ui==null)return;
        ui.XR(VR);
        if(VR!=wasVR){
            wasVR=VR;
            if(!VR&&phase==Phase.Running)Pause();
            Lock(phase==Phase.Running);if(phase==Phase.Cover)Cover();
        }
        bool use=Edge(SunXR.Trigger||SunXR.A,ref xrUse)||Key(KeyCode.E)||Key(KeyCode.Return);
        bool alt=Edge(SunXR.Grip,ref xrAttack)||Input.GetMouseButtonDown(1)||Key(KeyCode.F);
        bool next=Edge(SunXR.X,ref xrNext)||Key(KeyCode.Tab);
        bool pause=Edge(SunXR.B,ref xrPause)||Key(KeyCode.Escape)||Key(KeyCode.P);
        bool extra=Edge(SunXR.Y,ref xrExtra)||Key(KeyCode.Q);
        bool photoKey=Edge(SunXR.LeftTrigger,ref xrPhoto)||Key(KeyCode.G);
        if(Key(KeyCode.M))SetSound();
        bool albumKey=Key(KeyCode.H)||(VR&&alt);
        if(phase==Phase.Album){
            AlbumInput(use||Key(KeyCode.Space),next,pause||albumKey);
            return;
        }
        if(phase!=Phase.Running){
            if(phase==Phase.Cover){
                if(!VR)cam.fieldOfView=Mathf.Max(45f,2*Mathf.Atan(.685f/Mathf.Max(.65f,cam.aspect))*Mathf.Rad2Deg);
                int i=0;foreach(var a in lineup){
                    float tick=Time.time+i;
                    a.Pose(0,.12f+Mathf.Max(0,Mathf.Sin(tick*1.7f))*.74f,0,tick);i++;
                }
            }
            if((phase==Phase.Cover||phase==Phase.Results)&&(albumKey||ui.AlbumTapped()))OpenAlbum();
            else ui.Menu(use||Key(KeyCode.Space),next,pause,Key(KeyCode.N)||(VR&&extra),photoKey);
            return;
        }
        if(pause){
            if(mini!=0){mini=0;Say("已离开办理窗口");}
            else Pause();return;
        }
        if(!VR && !Application.isBatchMode && Input.GetMouseButtonDown(0)&&Cursor.lockState!=CursorLockMode.Locked){Lock(true);return;}
        use|=Input.GetMouseButtonDown(0);
        if(Night){TickNight(use,alt,extra);return;}
        if(Photo){TickPhoto(use,alt,extra,next);return;}
        if(!free)timeLeft=Mathf.Max(0,timeLeft-Time.deltaTime);
        if(timeLeft<=0 && !free){Finish(5);return;}
        attackClock-=dt;flash-=dt;damageWait-=dt;toastTime-=dt;slowTimer-=dt;shieldTimer-=dt;rumour-=dt;fireTimer-=dt;zoom-=dt;
        heat=Mathf.Max(0,heat-dt*(fireTimer>0?.01f:.12f));
        if(next && form && mini==0){route=(route+1)%routeNames.Length;Say("路线  /  "+routeNames[route],1.5f);audioFx.Play("click");}
        if(mini==0){
            Move();
            FindFocus();
            if(use)Use();
            else if(alt)Attack();
            else if(extra)Extra();
        }else{
            miniTime+=dt;
            if(use)PressMini();
        }
        if(phase!=Phase.Running)return;
        TickCrowd();if(phase!=Phase.Running)return;
        TickItems();TickRoute(dt); UpdateUI();
    }
    void Move(){
        float speed=3.95f; Vector2 a;
        if(VR){
            a=SunXR.Move;
            if(Mathf.Abs(SunXR.Turn)<.3f)snapReady=true;
            if(Mathf.Abs(SunXR.Turn)>.75f && snapReady){player.transform.Rotate(0,Mathf.Sign(SunXR.Turn)*30,0);snapReady=false;}
            if(SunXR.LeftGrip)speed=6.2f;
        }else{
            a=Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),1);
            if(Cursor.lockState==CursorLockMode.Locked || Application.isBatchMode){
                player.transform.Rotate(0,Input.GetAxis("Mouse X")*2.15f,0);
                pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2.15f,-78,78);
                head.localRotation=Quaternion.Euler(pitch,0,0);
            }
            if(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift))speed=6.4f;
        }
        var h=Flat(head.forward).normalized;
        Walk(h*a.y+Vector3.Cross(Vector3.up,h)*a.x,speed,dt);
    }
    public void Walk(Vector3 dir,float speed,float delta){
        if(player.isGrounded&&vertical<0)vertical=-2;
        if(!VR && Key(KeyCode.Space)&&player.isGrounded)vertical=5.3f;
        vertical-=19f*delta;
        float v=speed*(slowTimer>0?.65f:1f)*(zoom>0?1.35f:1);
        player.Move((v*dir+vertical*Vector3.up)*delta);
        float movement=dir.magnitude*v;
        if(movement>.2f && player.isGrounded){
            stride+=movement*delta;stepClock-=movement*delta;
            if(stepClock<=0){stepClock=1.95f;audioFx.Play("step",.23f);}
        }
        if(Here.y < -2)Warp(Night?V(22,.075f,21.62f):V(-9,.1f,-16),0);
    }
 }
}
