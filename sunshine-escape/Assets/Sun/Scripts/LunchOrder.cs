using UnityEngine;
using static SunEscape.Art;

namespace SunEscape
{
    public partial class SunGame
    {
        // The meal is a quest object. Keep the free hand available for ordinary props.
        const int DeliveryRoute=3, Bell=3;
        const float RushDuration=16f;
        readonly int[] order={0,1,2};
        readonly Transform[] portions=new Transform[3];
        int courses=-1;
        bool served, returning;
        float rush, wrongWait;
        Transform tray;
        bool Packed=>courses==3 && !served;
        bool Unattended=>rush>0 && Flat(guard.P-guard.start).sqrMagnitude>6.25f;
        bool DeliveryActive=>route==DeliveryRoute && form && !served && !seal && !radio && !running;

        void BuildLunch()
        {
            tray=Group(glove,"加班工作餐",V(.033f,.055f,.217f));
            tray.localRotation=Quaternion.Euler(4,0,0);
            tray.localScale=Vector3.one*.70f;
            Box(tray,Vector3.zero,V(.37f,.032f,.226f),"F06239");
            Box(tray,V(0,.018f,0),V(.346f,.012f,.205f),"FFF5DA");
            for(int i=0;i<3;i++){
                portions[i]=FoodCourt.Dish(tray,i,V((i-1)*.109f,.024f,0),.144f);
                Art.Batch(portions[i]);
            }
            tray.gameObject.SetActive(false);
        }

        void ResetLunch()
        {
            courses=-1;served=returning=false;
            rush=wrongWait=0;
            tray.gameObject.SetActive(false);
            foreach(var dish in portions)dish.gameObject.SetActive(false);
        }

        string CanteenPrompt(int i)
        {
            if(i==Bell)return served?"本单已送达":Packed?(rush>0?"全校加餐中":"再敲一次取餐铃"):
                courses<0?"按铃接外卖单":"查看鹅队长的订单";
            return "取一份"+FoodCourt.Dishes[i];
        }

        void Canteen(int i)
        {
            if(!form){Say("食堂  /  没带离校申请？我们拿那个当小票。");return;}
            if(served||radio||running||seal){Say("食堂  /  北门都开了，怎么还在加班？");return;}
            route=DeliveryRoute;
            if(i==Bell){
                if(Packed){
                    if(rush>0){Say("厨师  /  别敲了！锅都快被端走了。");return;}
                    if(returning){Say("厨师  /  等鹅队长回到北门再敲。");return;}
                    rush=RushDuration;audioFx.Play("bell");zoom=4;
                    Say("全校加餐！鹅队长冲向食堂，快从北门溜走！",3.4f);
                    return;
                }
                if(courses<0){
                    for(int k=0;k<2;k++){
                        int j=Random.Range(k,3);
                        int temp=order[k];order[k]=order[j];order[j]=temp;
                    }
                    courses=0;
                }
                audioFx.Play("paper");
                Say("鹅队长点了  /  "+FoodCourt.Dishes[order[0]]+"、"+FoodCourt.Dishes[order[1]]+"、"+FoodCourt.Dishes[order[2]]+"，按顺序装！",4);
                return;
            }
            if(courses<0){Say("先去右边按铃接单，食堂不接受口头加班。");return;}
            if(Packed){Say("餐盒满了。送到北门，或者看看铃上写了什么。");return;}
            if(order[courses]!=i){
                if(wrongWait<=0){
                    wrongWait=1;audioFx.Play("bonk");slowTimer=.62f;
                    Say("打饭勺一抖，菜又回锅了！下一份是"+FoodCourt.Dishes[order[courses]]+"。");
                }
                return;
            }
            portions[i].gameObject.SetActive(true);courses++;
            audioFx.Play(Packed?"stamp":"pickup");
            Say(Packed?"餐齐了！去北门找鹅队长。取餐铃可别再碰了。":
                "已装"+FoodCourt.Dishes[i]+"，接着拿"+FoodCourt.Dishes[order[courses]]+"。",2.4f);
        }

        void HandOff()
        {
            served=true;route=DeliveryRoute;
            guard.swing=1.5f;guard.angry=0;
            tray.gameObject.SetActive(false);
            audioFx.Play("win",.62f);
            Say("鹅队长  /  外卖员不用交申请。等一下，你怎么还穿着校服？",4);
        }

        void LunchGuide()
        {
            if(Packed){
                finalPoint=returning?guard.start:guard.P;
                goal=returning?"去北门等鹅队长":"给鹅队长送工作餐";
                via="北门  /  当面交餐";
            }else{
                int i=courses<0?Bell:order[courses];
                goal=courses<0?"去食堂按铃接单":"取"+FoodCourt.Dishes[i]+"  "+courses+" / 3";
                via=courses<0?"西北角  /  包子招牌":"食堂  /  0"+(i+1)+" 号窗口";
                finalPoint=FoodCourt.Counter(i);
            }
        }

        // The gate unlocks only after the guard has physically vacated the post.
        void TickLunch(float delta)
        {
            wrongWait=Mathf.Max(0,wrongWait-delta);
            if(rush>0){
                rush=Mathf.Max(0,rush-delta);
                if(rush<=0){
                    returning=true;
                    Say("加餐结束。餐盒还在，等鹅队长回来就能交餐。",3);
                }
            }
            bool visible=courses>=0&&!served&&held==null;
            if(visible!=tray.gameObject.activeSelf)tray.gameObject.SetActive(visible);
        }

        Vector3 QueueSpot(Actor a)
        {
            if(a==guard)return V(-12.8f,.05f,19.45f);
            return V(-24.4f+a.id%6*1.93f,.05f,20.15f-a.id/6*1.43f);
        }

        // Students leave classrooms via the existing corridor. Approach from the open plaza.
        Vector3 ToFoodCourt(Vector3 p,Vector3 end)
        {
            if(p.z<13.2f)return Guide(p,V(-9.45f,.05f,15.6f));
            if(p.z>21.5f&&p.x> -10.7f)return V(-9.4f,.05f,19.4f);
            if(p.z>21.5f && p.x< -11.95f && Mathf.Abs(end.x-p.x)>1.45f)
                return V(p.x,.05f,19.6f);
            return end;
        }
    }
}
