using UnityEngine;
using System.Collections.Generic;
using static SunEscape.Art;

namespace SunEscape {
 public partial class SunGame {
    class Item {
        public int id;public Rigidbody body; public Transform T=>body.transform;
        public Vector3 start,last; public float flying,respawn;
    }
    static readonly string[] items={"高数课本","篮球","大喇叭","奶茶","撤销橡皮","不粘锅"};
    static readonly string[] tricks={"敲晕周围同学","加速跑 6 秒","广播集合","回复精神","消除处分","格挡 5 秒"};
    readonly List<Item> things=new List<Item>();
    Item held;
    
    void BuildItems(){
        void Add(int id,float x,float z,float y=.48f){
            var t=Props.Item(id,transform);t.gameObject.layer=2;
            var start=V(x,y,z);t.position=start;
            var coll=t.gameObject.AddComponent<SphereCollider>();
            coll.radius=id==1?.176f:id==3?.135f:id==0||id==4?.105f:.15f;
            if(id==0||id==4||id==5){
                coll.enabled=false;
                Solid(t,Vector3.zero,id==0?V(.32f,.10f,.4f):id==4?V(.42f,.14f,.22f):V(.34f,.09f,.46f));
            }
            var b=t.gameObject.AddComponent<Rigidbody>();b.mass=.45f;b.isKinematic=true;
            b.interpolation=RigidbodyInterpolation.Interpolate;
            if(id==1){var pm=new PhysicMaterial("橡胶"){bounciness=.78f,bounceCombine=PhysicMaterialCombine.Maximum};coll.sharedMaterial=pm;}
            things.Add(new Item{id=id,body=b,start=start});
        }
        Add(0,-19,-17.18f);Add(3,-16.5f,-14.92f);Add(4,-14.55f,-16.5f);
        Add(3,-17,-6.26f);Add(5,-18.66f,-3.98f);Add(2,-18,5.4f);
        Add(4,-10,-11);Add(0,-9.2f,-2.9f);Add(2,-10,8);
        Add(1,2,-6);Add(1,13,-17.5f);Add(1,16,.5f);Add(4,17,14);Add(3,-5,13);
        Add(5,-3,25.2f);Add(1,-4,22);Add(0,-1,-3);Add(2,3.6f,15);
        glove=Group(transform,"校服袖口",Vector3.zero);
        Box(glove,V(0,0,-.05f),V(.129f,.116f,.26f),"325D99");
        Box(glove,V(0,.048f,-.041f),V(.034f,.022f,.24f),"F8FFE4");
        Box(glove,V(0,0,.083f),V(.13f,.118f,.042f),"F0E8D0");
        Ball(glove,V(0,.015f,.155f),V(.123f,.11f,.147f),"F0AD75");
        for(int i=0;i<4;i++)Ball(glove,V((i-1.5f)*.027f,.034f,.201f),V(.037f,.065f,.058f),"F5BC8B");
        Ball(glove,V(-.052f,.017f,.173f),V(.055f,.074f,.083f),"FFD4A0");
        MakeBand();
        laser=Box(transform,Vector3.zero,Vector3.one,"FBD349");
        laserDot=Ball(transform,Vector3.zero,Vector3.one*.03f,"FFF4B1");
    }
    void ResetItems(){
        foreach(var o in things){
            o.T.SetParent(transform);o.T.position=o.start;o.T.rotation=Quaternion.identity;
            o.body.isKinematic=false;o.body.velocity=o.body.angularVelocity=Vector3.zero;
            o.flying=o.respawn=0;o.body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            if(o.T.TryGetComponent<BoxCollider>(out var box))box.enabled=true;else o.T.GetComponent<SphereCollider>().enabled=true;
            foreach(var c in o.T.GetComponents<Collider>())if(c.enabled)Physics.IgnoreCollision(c,player);
        }
        glove.gameObject.SetActive(true);
    }
    void Pickup(Item o){
        if(held!=null || o.respawn>0)return;
        held=o;o.body.velocity=o.body.angularVelocity=Vector3.zero;
        o.body.collisionDetectionMode=CollisionDetectionMode.Discrete;
        o.body.isKinematic=true;o.flying=0;
        foreach(var c in o.T.GetComponents<Collider>())c.enabled=false;
        audioFx.Play("pickup");Say(items[o.id]+"  /  "+tricks[o.id],2.25f);
    }
    void Release(bool launch){
        var o=held;held=null;
        Ray r=RayNow;Vector3 origin=r.origin;
        float reach=Physics.Raycast(r,out var wall,1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?Mathf.Max(0,wall.distance-.27f):.66f;
        o.last=origin+r.direction*reach;
        o.body.position=o.last;
        if(!o.T.TryGetComponent<BoxCollider>(out var box))o.T.GetComponent<SphereCollider>().enabled=true;else box.enabled=true;
        o.body.isKinematic=false;o.body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        foreach(var c in o.T.GetComponents<Collider>())if(c.enabled)Physics.IgnoreCollision(c,player);
        o.body.velocity=r.direction*(launch?14f:1.65f)+Vector3.up*(launch?1.65f:.25f);
        if(launch && o.id==1 && Basket(r,out var aim)){
            const float flight=1.14f;
            o.body.velocity=(aim-o.last)/flight-Physics.gravity*((flight+Time.fixedDeltaTime)*.5f);
        }
        o.body.angularVelocity=launch?head.right*12f:Vector3.zero;
        if(launch){o.flying=1.9f;throws++;audioFx.Play("throw");}
    }
    void Consume(){
        var o=held;Release(false);
        o.body.collisionDetectionMode=CollisionDetectionMode.Discrete;o.body.isKinematic=true;o.respawn=20;o.T.gameObject.SetActive(false);audioFx.Play("paper");
    }
    public void Attack(){
        if(attackClock>0 || mini!=0)return;
        attackClock=.42f;
        if(held!=null){Release(true);return;}
        var ray=RayNow;
        Actor chosen=null; float best=.62f;
        foreach(var a in actors){
            var v=a.P+Vector3.up*1.04f-ray.origin;var d=v.magnitude;
            float score=Vector3.Dot(v.normalized,ray.direction)-d*.05f;
            if(d<2.55f&&score>best&&Clear(Here,a.P)){chosen=a;best=score;}
        }
        if(chosen!=null)Hit(chosen,ray.direction,1);
        else audioFx.Play("throw",.58f);
    }
    void Extra(){
        if(held==null){Say("对准物品并拾取，就能使用特殊效果。");return;}
        if(attackClock>.1f)return;
        switch(held.id){
            case 0: int before=hits;foreach(var a in actors)if(Dist(a.P)<3.1f&&Clear(Here,a.P))Hit(a,a.P-Here,.9f);Say("高数突击抽查！附近同学陷入沉思。");if(hits-before>=3)Badge(2);break;
            case 1:zoom=6;audioFx.Play("bounce");Say("体育加分  /  冲刺 6 秒！");break;
            case 2:rumour=10;audioFx.Play("mic");Say("全校广播  /  北门免费送奶茶！");break;
            case 3:lives=Mathf.Min(3,lives+1);zoom=4;Say("奶茶续命。精神 +1，移速提升！");break;
            case 4:heat=0;foreach(var a in actors)a.angry=0;Say("已撤销处分。包括撤销记录本身。");break;
            case 5:shieldTimer=5;Say("责任已被平底锅挡住，5 秒内免记过。");audioFx.Play("bonk");break;
        }
        Consume();
    }
    void TickItems(){
        var r=RayNow;
        bool laserOn=VR;
        if(laser.gameObject.activeSelf!=laserOn){
            laser.gameObject.SetActive(laserOn);laserDot.gameObject.SetActive(laserOn);
        }
        float jab=attackClock>0?Mathf.Sin(attackClock/.42f*Mathf.PI):0;
        if(VR){
            float d=Physics.Raycast(r,out var h,3.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?h.distance:3.5f;
            laser.position=r.GetPoint(d*.5f);laser.rotation=Quaternion.LookRotation(r.direction);laser.localScale=V(.003f,.003f,d);
            laserDot.position=r.GetPoint(d);
            glove.position=r.GetPoint(jab*.19f);glove.rotation=laser.rotation;
        }else{
            glove.position=head.TransformPoint(V(.285f-jab*.2f,-.28f+jab*.16f+.01f*Mathf.Sin(stride*2.2f),.41f+jab*.23f));
            glove.rotation=head.rotation*Quaternion.Euler(-12,-19,0);
        }
        if(held!=null){
            held.T.position=glove.TransformPoint(V(0,.067f,.316f));
            held.T.rotation=glove.rotation*Quaternion.Euler(held.id==0||held.id==4?-25f:0,held.id==2?180:0,0);
        }
        foreach(var o in things){
            if(o==held)continue;
            if(o.respawn>0){
                if((o.respawn-=dt)>0)continue;
                o.T.gameObject.SetActive(true);o.body.isKinematic=false;o.T.position=o.start;o.body.velocity=o.body.angularVelocity=Vector3.zero;
                o.body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                foreach(var c in o.T.GetComponents<Collider>())if(c.enabled)Physics.IgnoreCollision(c,player);
            }
            Vector3 p=o.T.position;
            if(p.y<-.6f || Mathf.Abs(p.x)>32||p.z>32||p.z< -24){o.T.position=o.start;o.body.velocity=Vector3.zero;o.flying=0;}
            if(o.flying<=0)continue;
            o.flying-=dt;
            if(o.id==1)CheckBasket(o,p);
            var delta=p-o.last;
            foreach(var a in actors){
                Vector3 center=a.P+Vector3.up*.94f;
                Vector3 q=o.last+delta*Mathf.Clamp01(Vector3.Dot(center-o.last,delta)/Mathf.Max(.00001f,delta.sqrMagnitude));
                if((Flat(q-center).sqrMagnitude<.4f) && Mathf.Abs(q.y-center.y)<.89f&&Clear(a.P,Flat(q))){
                    o.flying=0;Hit(a,delta,1.4f);o.body.velocity=Vector3.up*2-delta.normalized*2;break;
                }
            }
            o.last=p;
        }
    }
 }
}
