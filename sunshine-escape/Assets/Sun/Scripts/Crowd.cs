using UnityEngine;
using System.Collections.Generic;
using static SunEscape.Art;

namespace SunEscape {
 public partial class SunGame {
    class Actor {
        public CampusCast cast; public Transform label; public TextMesh tag;
        public int kind,id,talks; public string name;
        public Vector3 start,patrol,push;
        public float idle,angry,stun,swing,hops; public bool back,noticed;
        public Vector3 P{get=>cast.transform.position;set=>cast.transform.position=value;}
    }
    readonly List<Actor> actors=new List<Actor>();
    Actor guard;
    readonly string[] voices={"哈主任","咕咕播音员","牛来同学","橘学委","书包师傅","鹅队长"};
    readonly string[,] memes={
        {"哈——我没生气，这是教务处的通风系统。","你这张自愿书，怎么没有自愿的证明？","章在桌上。别再戳我了！"},
        {"咕咕嘎嘎。翻译一下，铃声归你管。","广播室可以把晚自习调成放学。","咕咕……全校听得见你打嗝。"},
        {"牛来了！向前跑，别让昨天追上明天。","从西边跑道的 01 号圈开始打卡。","想去北门？你跑快点，我当顺风车！"},
        {"刚收到通知，今天的自由活动必须参加。","盖章、广播、跑步，选条喜欢的路。","把橡皮擦带上，处分还能撤回。"},
        {"此路正在维修，已修好的是另一条路。","拿奶茶来找我，给你加一点精神。","书包里全是作业，我只是它的交通工具。"},
        {"同学，出校要证明，证明还得是校内开的。","我头晕的时候，一般顾不上看门。","别拿锅对着我，我只负责看门，不负责背锅。"}
    };
    void BuildActors(){
        hero=Group(transform,"封面合影",Vector3.zero);
        void Model(int k,float x,float depth,float angle,float scale){
            var a=CampusCast.Create(k,hero);
            a.transform.localPosition=V(x,0,depth);a.transform.localRotation=Quaternion.Euler(0,angle,0);a.transform.localScale=Vector3.one*scale;
            lineup.Add(a);
        }
        Model(0,1.02f,3.23f,204,1.19f);Model(1,.04f,3.78f,164,.96f);
        Model(2,2.22f,4.63f,207,1.32f);
        var cap=Props.Item(0,hero);cap.localPosition=V(.51f,.81f,2.81f);cap.localRotation=Quaternion.Euler(-65,0,-13);
        void Spawn(int k,float x,float z,float x2,float z2,string n=null){
            var a=new Actor {cast=CampusCast.Create(k,transform),kind=k,id=actors.Count,name=n??voices[k],start=V(x,.05f,z),patrol=V(x2,.05f,z2)};
            actors.Add(a);
            a.label=Group(a.cast.transform,"名牌",V(0,1.98f,0));
            float w=.26f+a.name.Length*.147f;
            Box(a.label,Vector3.zero,V(w,.253f,.02f),k==0||k==5?"AE3F33":"173950");
            a.tag=Sign(a.label,a.name,V(0,0,-.014f),.136f,"FFF9DF");
            if(k==5 && guard==null)guard=a;
        }
        Spawn(3,-19.45f,-14.46f,-16.1f,-14.3f);
        Spawn(0,-19.8f,-6.68f,-14.6f,-6.68f);
        Spawn(1,-19.5f,7.65f,-16.3f,7.65f);
        Spawn(2,2.3f,-4.9f,3.5f,3.33f);
        Spawn(4,-9.2f,-12.2f,-9.25f,7.25f);
        Spawn(5,-2.81f,29.8f,-2.83f,29.44f);
        Spawn(5,-4.8f,18.8f,-4.5f,-8,"鹅巡逻员");
        Spawn(3,-8.38f,2,-8.3f,9,"橘助教");
        Spawn(2,12,-9,12,7,"替跑王");
        Spawn(1,4,-18,17,-18,"话筒一号");
        Spawn(4,22,18,7,18,"作业运输员");
        Spawn(3,8,2,17,1,"体育委员");
        Spawn(1,-2.1f,-11,-2.14f,12,"跑调同学");
        Spawn(2,17,15,7,11,"牛二同学");
        Spawn(4,19,-17,23,-17,"篮板师傅");
        Spawn(0,-10,12,-10,-11,"巡课主任");
        Spawn(3,-16,16.45f,-24,16.45f,"干饭学姐");
        Spawn(4,-23,14.54f,-14.5f,14.54f,"外卖学长");
    }
    void CrowdVisible(bool on){
        foreach(var a in actors)a.cast.gameObject.SetActive(on);
        foreach(var o in things)o.T.gameObject.SetActive(on);
        foreach(var t in hoops)t.gameObject.SetActive(false);
    }
    void ResetCrowd(){
        foreach(var a in actors){
            a.P=a.start;a.back=a.noticed=false;a.stun=a.angry=a.hops=a.swing=0;a.idle=.8f+a.id*.13f;
            a.push=Vector3.zero;a.talks=0;
            a.cast.transform.rotation=Quaternion.Euler(0,a.id<3?90:180,0);
        }
    }
    void Talk(Actor a){
        if(a.stun>0){Say(a.name+"  /  等一下，我的灵魂还在上一帧。");return;}
        if(a==guard && Packed && rush<=0 && !returning){HandOff();return;}
        if(a.angry>0 && held!=null && held.id!=3){Say(a.name+"  /  先把手里那东西放下！");return;}
        if(a.talks==0)meet++;
        a.idle=3;a.swing=1.4f;
        Say(a.name+"  /  "+memes[a.kind,a.talks++%3],3);
        audioFx.Play(a.kind==0?"hiss":a.kind==2?"moo":a.kind==5?"whistle":"bird",.57f);
        if(held!=null && held.id==3){
            bool peace=a.kind==0&&a.angry>0;
            a.angry=0;lives=Mathf.Min(3,lives+1);heat=Mathf.Max(0,heat-2);
            Say(a.name+"  /  好茶！刚才的事我选择性失忆了。");Consume();if(peace)Badge(1);return;
        }
        if(a==guard&&form&&!pass){
            route=DeliveryRoute;Say("鹅队长  /  我订了份工作餐，去食堂按铃接单，送来我就放行。",4);
        }else if(a.start.z>14 && a.start.x< -12){
            if(form&&!pass)route=DeliveryRoute;
            Say(a.kind==3?"干饭学姐  /  满盒再敲一下，看看谁跑得最快。":"外卖学长  /  先领申请，再到食堂右侧的金铃接单。",4);
        }else if(a.kind==2 && form && !pass){
            route=2;zoom=7;Say("牛来同学  /  牛来了！先借你七秒牛劲，去 01 圈！",3);
        }else if(a.kind==1 && form && !pass){
            route=1;
            Say("咕咕嘎嘎！   /   跟着箭头去广播室，放学频道要调两次。",3.2f);
        }else if(a.kind==0 && a.talks%3==0){
            heat=Mathf.Min(5,heat+1);a.angry=5;slowTimer=1.8f;
            Say("哈主任  /  哈——本次哈气已录入你的个人档案！",2);
        }else if(a.kind==3 && form && !pass){
            route=0;Say("橘学委  /  教务处在隔壁，趁主任不注意快去盖章。");
        }
    }
    void Hit(Actor a,Vector3 direction,float strength){
        if(a==null || a.hops>.56f)return;
        hits++;a.hops=1f;a.stun=(a==guard?5f:2.25f)*strength;
        a.push=Flat(direction).normalized*((a==guard?1.6f:4.7f)*strength);
        a.angry=a.stun+9f;a.idle=0;heat=Mathf.Min(5,heat+1.2f);fireTimer=6;
        audioFx.Play("bonk");
        Say(a==guard?"门卫正在重启，快过闸！":a.name+"  /  已申请将你列为期末考题。",1.85f);
    }
    bool Clear(Vector3 p,Vector3 q)=>!Physics.Linecast(p+Vector3.up*.94f, q+Vector3.up*.94f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    Vector3 SafeMove(Vector3 p,Vector3 v){
        if(v.sqrMagnitude<.0000001f)return p;
        if(Physics.SphereCast(p+Vector3.up*.64f,.28f,v.normalized,out var h,v.magnitude+.022f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
            v=Flat(Vector3.ProjectOnPlane(v,h.normal))*.65f;
            if(v.sqrMagnitude<.000001f || Physics.SphereCast(p+Vector3.up*.64f,.28f,v.normalized,out _,v.magnitude+.02f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return p;
        }
        p+=v;p.x=Mathf.Clamp(p.x,-31.37f,31.34f);p.z=Mathf.Clamp(p.z,-23.3f,31f);p.y=.053f;return p;
    }
    void TickCrowd(){
        foreach(var a in actors){
            Vector3 p=a.P;float dist=Dist(p);
            a.stun-=dt;a.swing-=dt;a.idle-=dt;a.hops=Mathf.Max(0,a.hops-dt*1.42f);a.angry-=dt;
            bool police=a.kind==0||a.kind==5;
            bool pursue=(a.angry>0||police&&heat>1.82f&&dist<13)&&a!=guard;
            bool lunchRun=rush>0&&(a==guard||!police);
            bool comingBack=a==guard && returning;
            bool cheering=rumour>0&&!police;
            bool stare=dist<3.05f&&Clear(p,Here);
            Vector3 dest=a.back?a.start:a.patrol;
            float speed=a.kind==2?1.55f:.8f;
            if(a.stun>0){
                speed=0;a.P=SafeMove(p,a.push*dt);a.push*=Mathf.Exp(-4.7f*dt);
            }else if(lunchRun || comingBack){
                var spot=comingBack?a.start:QueueSpot(a);
                dest=comingBack?(p.x< -9.6f?V(-9.32f,.05f,19.42f):spot):ToFoodCourt(p,spot);
                speed=a==guard?5.65f:4.25f;
                if(Flat(p-spot).sqrMagnitude<.29f){
                    speed=0;
                    if(comingBack)returning=false;
                    else {a.swing=.83f;dest=FoodCourt.Counter(a.id%3);}
                }
            }else if(pursue){
                dest=Guide(p,Here);speed=a.kind==2?4.85f:police?3.65f:2.75f;
                if(dist<1.38f&&stare){
                    speed=0;a.swing=1;
                    if(damageWait<=0 && shieldTimer<=0 && mini==0){
                        lives--;damageWait=3.8f;slowTimer=.65f;flash=1f;audioFx.Play("alert");
                        Say(a.name+"  /  记过一次！找奶茶补精神，橡皮能撤销处分。",2);
                        if(lives<=0){if(!free){Finish(4);return;}lives=3;heat=0;a.angry=0;Say("自由课间  /  教务系统临时掉线，处分清零。");}
                    }
                }
            }else if(cheering){
                dest=Guide(p,V(-3+(a.id%5-2)*.97f,.05f,28-a.id%3));speed=3.65f;
                if(Flat(p-dest).magnitude<1f){speed=0;a.swing=.5f;}
            }else if(stare||a.idle>0||a==guard){
                speed=0;if(stare)dest=Here;
            }else if(Flat(dest-p).sqrMagnitude<.15f){a.back=!a.back;a.idle=1.9f;speed=0;}
            if(a.stun<=0){
                Vector3 f=Flat(dest-p);
                if(f.sqrMagnitude>.0001f)a.cast.transform.rotation=Quaternion.Slerp(a.cast.transform.rotation,Quaternion.LookRotation(f),dt*7.7f);
                if(speed>0){
                    var avoid=Vector3.zero;
                    if(a!=guard && (lunchRun||cheering||dist<9))foreach(var b in actors){
                        if(b==a)continue;var sep=Flat(p-b.P);if(sep.sqrMagnitude<.8f)avoid+=sep.normalized*.83f;
                    }
                    a.P=SafeMove(p,(f.normalized+avoid).normalized*speed*dt);
                    if(!pursue&&!cheering&&!lunchRun&&!comingBack && (a.P-p).sqrMagnitude<.0000001f){a.back=!a.back;a.idle=1;}
                }
            }
            if(dist<32)a.cast.Pose(Mathf.Min(1,speed),Mathf.Clamp01(a.swing),a.hops,Time.time);
            bool showTag=dist<7.8f&&dist>.67f;
            if(a.label.gameObject.activeSelf!=showTag)a.label.gameObject.SetActive(showTag);
            if(showTag){
                Face(a.label);
                string tag=a.stun>0?"晕乎乎":lunchRun?(a==guard?"先给我盛！":"开饭啦"):comingBack?"回岗中":a==guard&&served?"已签收":pursue?"追  责":a.name;
                if(a.tag.text!=tag)a.tag.text=tag;
            }
        }
    }
 }
}
