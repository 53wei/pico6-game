using UnityEngine;
using static SunEscape.Art;

namespace SunEscape
{
 public partial class SunGame
 {
    Transform[] hoops;
    BoxCollider barrier;
    Vector3 nextPoint, finalPoint;
    float bearing, gateOpen;
    string goal,via,prompt;
    static readonly string[] labels={"领取《自愿离校申请》","办理离校盖章","接管全校广播"};
    bool over,pass;
    int gateOutcome;
    int focusId;
    Actor focusActor;
    Item focusThing;
    float Needle=>.5f-.5f*Mathf.Cos(miniTime*(mini==1?2.75f:3.1f));
    float Sweet=>mini==1?.57f:success==0?.35f:.68f;
    float Range=>mini==1?.18f:.15f;
    void BuildRoute(){
        player.gameObject.layer=2;
        targetMarker=Group(transform,"Next waypoint",Vector3.zero);
        var c=targetMarker;
        var gold="FFC438";var edge="9B4520";
        for(int j=-1;j<=1;j+=2){
            Beam(c,V(0,0,0),V(j*.29f,.26f,0),.13f,gold);
            Beam(c,V(0,-.09f,.04f),V(j*.29f,.17f,.04f),.13f,edge);
        }
        Box(c,V(0,.31f,0),V(.15f,.45f,.13f),gold);
        hoops=new Transform[race.Length];
        for(int i=0;i<race.Length;i++){
            var t=hoops[i]=Group(transform,"跑步打卡 "+(i+1),race[i]);
            for(int k=0;k<16;k++){
                float a=k*Mathf.PI/8;
                Box(t,V(Mathf.Cos(a)*1.31f,.04f,Mathf.Sin(a)*1.31f),V(.15f,.07f,.47f),k%2==0?gold:"FFF3B0",false,-k*22.5f);
            }
            var plate=Group(t,"Number",V(0,1.15f,0));
            Box(plate,Vector3.zero,V(.86f,.65f,.078f),"E55237");
            Sign(plate,"0"+(i+1),V(0,0,-.046f),.40f,"FFFFCF");
        }
        gateBar=Group(transform,"校门闸杆",V(-7,.99f,31.6f));
        Box(gateBar,V(4,0,0),V(8,.21f,.18f),"FFF3CD");
        for(int i=0;i<13;i++)Box(gateBar,V(.3f+i*.61f,0,0),V(.25f,.22f,.195f),"DA4532");
        Box(gateBar,V(4,.2f,0),V(2,.64f,.23f),"CD3D32");
        Sign(gateBar,"请出示自愿证明",V(4,.2f,-.13f),.225f,"FFFCE1");
        barrier=Solid(transform,V(-3,1.27f,31.62f),V(8.03f,2.55f,.21f));
    }
    void FindFocus(){
        prompt="";focusId=-1;focusThing=null;focusActor=null;
        if(Night){NightFocus();return;}
        Ray ray=RayNow;float best=.70f;
        float Weight(Vector3 p,float limit,float bonus){
            var v=p-ray.origin;float d=v.magnitude;
            if(d>limit||d<.015f)return 0;
            float w=Vector3.Dot(v/d,ray.direction);
            if(w<.55f)return 0;
            if(Physics.Raycast(ray.origin,v/d,d-.42f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return 0;
            return w+bonus-.055f*d;
        }
        if(held==null)foreach(var o in things){
            if(o.respawn>0)continue;
            float w=Weight(o.T.position,3.1f,.065f);
            if(w>best){best=w;focusThing=o;prompt="拾取 "+items[o.id];}
        }
        foreach(var a in actors){
            float w=Weight(a.P+Vector3.up*1.14f,3.3f,0);
            if(w>best){best=w;focusActor=a;focusThing=null;prompt="交谈  "+a.name;}
        }

        for(int i=0;i<3;i++){
            float w=Weight(desks[i]+V(.27f,1.26f,0),3.55f,.088f);
            if(w>best){best=w;focusId=i;focusActor=null;focusThing=null;prompt=labels[i];}
        }
        for(int i=0;i<=Bell;i++){
            float w=Weight(FoodCourt.Counter(i)+V(0,1.34f,-.27f),3.62f,.105f);
            if(w>best){best=w;focusId=i+3;focusActor=null;focusThing=null;prompt=CanteenPrompt(i);}
        }
        if(focusActor==guard&&Packed&&!returning&&rush<=0&&guard.stun<=0)prompt="把工作餐交给鹅队长";
        if(held!=null&&held.id==1&&Basket(ray,out _))prompt=(VR?"右握把":"右键")+"投篮";
        if(focusId==0&&form)prompt="查看离校须知";
        if(focusId==1&&seal)prompt="复核公章";
        if(focusId==2&&radio)prompt="重播下课铃";
        if(string.IsNullOrEmpty(prompt)&&held!=null)prompt="放下 "+items[held.id];
    }
    public void Use(){
        if(Night){NightUse();return;}
        if(focusId>=3){Canteen(focusId-3);return;}
        if(focusId>=0){Station(focusId);return;}
        if(focusActor!=null){Talk(focusActor);return;}
        if(focusThing!=null){Pickup(focusThing);return;}
        if(held!=null){Release(false);return;}
        if(Dist(exit)<5){Say(pass?"请经过闸口离校":"门卫  /  没证明？去盖个章，或者把我打懵。");return;}
        if(!form)Say("走近蓝色讲台，对准申请表再互动。",1.8f);
        else Say("靠近人物、讲台或可拾取的物品，再对准互动。",1.7f);
    }
    public void Station(int i){
        if(i==0){
            if(form){Say("离校须知  /  盖章、广播、跑步，或者去食堂接单。");return;}
            form=true;audioFx.Play("paper");Say("已签收  /  按 "+(VR?"X":"Tab")+" 切换路线，食堂正在招外卖员！",3.4f);return;
        }
        if(!form){Say("请先到自习教室领取申请。自愿也要填表。");return;}
        if(i==1 && seal){Say("已经盖过了。再来一遍就算返校。");return;}
        if(i==2 && radio){audioFx.Play("bell");rumour=25;Say("广播  /  再说一遍，今天真的下课了！");return;}
        route=i-1;mini=i;miniTime=0;success=0;audioFx.Play("click");toastTime=0;
    }
    public void PressMini(){
        if(mini==0)return;
        if(Mathf.Abs(Needle-Sweet)>Range){
            heat=Mathf.Min(5,heat+.65f);
            Say(mini==1?"盖歪了！请在本表背面说明盖歪原因。":"串台了！全校都听见了你的肚子叫。",1.65f);
            audioFx.Play("alert",.6f);return;
        }
        if(mini==1){
            seal=true;audioFx.Play("stamp");Say("批准！趁主任还没反悔，从北门出去！",3.5f);
        }else{
            if(success++==0){miniTime=0;audioFx.Play("mic");Say("咕咕……信号接通！再校准一次。",1.35f);return;}
            radio=true;rumour=35;audioFx.Play("bell");Say("全校广播  /  今天的晚自习，改为各回各家！",4);
        }
        mini=0;
    }
    int Room(float z)=>z< -10?0:z<0?1:2;
    Vector3 Guide(Vector3 p,Vector3 end){
        int dorm=DormRoom(p);
        if(dorm>=0)return V(DormHall.Center(dorm),.1f,DormHall.Walkway);
        if(p.x < -11.7f && p.z>=-22 && p.z<=12){
            int k=Room(p.z);
            if(end.x< -12 && end.z>=-22 && end.z<=12&& Room(end.z)==k)return end;
            if(p.x < -13.2f && Mathf.Abs(p.z-desks[k].z)>1.45f)return V(-14,.05f,desks[k].z);
            return V(-9.1f,.05f,desks[k].z);
        }
        if(p.x< -11.7f && (p.z< -22f || p.z>12f) && end.x< -12f)return V(-9.5f,.05f,p.z+Mathf.Sign(p.z+5));
        if(end.x< -12 && (p.x> -8f||Mathf.Abs(end.z-p.z)>1.42f))
            return V(-9.8f,.05f,end.z);
        if(end==exit && p.x < -6.7f && p.z<11.4f)return V(-4,.05f,p.z+2);
        return end;
    }
    void TickRoute(float delta){
        if(form && !running && route==2 && rings<race.Length && Dist(race[rings])<1.56f){
            route=2;rings++;audioFx.Play(rings==race.Length?"whistle":"bounce");
            running=rings==race.Length;
            Say(running?"阳光跑达标！继续跑出北门。":("打卡 0"+rings+" / 05   体育部说这是散步。"),2);
        }
        for(int i=0;i<hoops.Length;i++){
            bool on=form && !running && i==rings && route==2;
            if(hoops[i].gameObject.activeSelf!=on)hoops[i].gameObject.SetActive(on);
            if(on){
                var u=hoops[i].Find("Number");u.localPosition=V(0,1.18f+Mathf.Sin(Time.time*4)*.09f,0);
                Face(u);
            }
        }
        TickLunch(delta);
        over=guard!=null&&guard.stun>0 && form;
        pass=seal||radio||running||over||served||Unattended;
        if(!form){goal="到蓝色讲台领取申请";finalPoint=desks[0];via="自习教室";}
        else if(rush>0){
            goal=Unattended?"趁门卫离岗，冲北门":"门卫正在赶往食堂";
            via="全校加餐   /   剩 "+Mathf.CeilToInt(rush)+" 秒";
            finalPoint=exit;
        }
        else if(pass){goal="穿过北门，奔向阳光";finalPoint=exit;via=over&&!seal&&!radio&&!running?"门卫发懵中  快跑":"北门已放行";}
        else if(DeliveryActive)LunchGuide();
        else {
            goal=route==0?"去教务处盖章":route==1?"去广播室放下课铃":"跑过地标  "+rings+" / 5";
            finalPoint=route==2?race[rings]:desks[route+1];via=routeNames[route];
        }
        bool collecting=DeliveryActive&&!pass&&!Packed;
        nextPoint=collecting?ToFoodCourt(Here,finalPoint):Guide(Here,finalPoint);
        if((finalPoint==exit || DeliveryActive&&Packed) && Here.x< -12f && Here.z>12f)
            nextPoint=V(-9.4f,.05f,19.4f);
        bool detour=nextPoint!=finalPoint;
        if(detour && rush<=0) via=Here.z>12?"经食堂前广场":Here.x < -11.7f?"先从敞开的门出去":finalPoint.x < -12?"走廊  /  进入对应教室":"到操场主路";
        Vector3 v=Flat(nextPoint-Here);
        bearing=Vector3.SignedAngle(Flat(head.forward),v,Vector3.up);
        if(targetMarker.gameObject.activeSelf!=(mini==0))targetMarker.gameObject.SetActive(mini==0);
        targetMarker.position=nextPoint+Vector3.up*((detour?1.24f:finalPoint==exit?2.5f:2.05f)+.12f*Mathf.Sin(Time.time*3.25f));
        Face(targetMarker);
        bool allow=pass||(form && !barrier.enabled && Here.z>31.05f);
        if(pass)gateOutcome=served?6:Unattended?7:radio?1:running?2:seal?0:3;
        if(allow && barrier.enabled)audioFx.Play("gate",.65f);
        barrier.enabled=!allow;
        gateOpen=Mathf.MoveTowards(gateOpen,allow?1:0,delta*2.7f);
        gateBar.localRotation=Quaternion.Euler(0,0,gateOpen*84);
        if(Here.z>32.3f && Mathf.Abs(Here.x+3)<4.45f){
            if(form && (allow||pass)) Finish(gateOutcome);
            else Warp(V(-3,.06f,28),0);
        }
    }
    void Face(Transform t){
        var dir=Flat(t.position-head.position);
        if(dir.sqrMagnitude>.001f)t.rotation=Quaternion.LookRotation(dir);
    }
 }
}
