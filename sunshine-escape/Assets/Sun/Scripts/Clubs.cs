using UnityEngine;
using static SunEscape.Art;

namespace SunEscape {
 public partial class SunGame {
    int badges;
    Transform goldBand;
    static readonly string[] clubs={"投进一球","给生气的主任送奶茶","用高数同时考倒三人"};
    static readonly string[] honors={"篮下免考","校内和事佬","高数团灭王"};
    void MakeBand(){
        badges=Application.isBatchMode?0:PlayerPrefs.GetInt("sun.clubs",0)&7;
        goldBand=Group(glove,"三好学生金袖标",V(0,0,-.008f));
        Box(goldBand,Vector3.zero,V(.139f,.124f,.087f),"D28513");
        Box(goldBand,V(0,0,0),V(.142f,.127f,.069f),"FFD033");
        for(int i=-1;i<=1;i++)
            Box(goldBand,V(-.002f+.041f*i,.065f,0),V(.023f,.005f,.023f),"D84229",false,45);
        goldBand.gameObject.SetActive(badges==7);
    }
    void Badge(int i){
        if((badges&(1<<i))!=0)return;
        badges|=1<<i;
        if(!Application.isBatchMode){PlayerPrefs.SetInt("sun.clubs",badges);PlayerPrefs.Save();}
        audioFx.Play("win",.61f);
        if(badges==7)goldBand.gameObject.SetActive(true);
        Say("社团章  /  "+honors[i]+(badges==7?"    集齐三章！金袖标已戴好。":"    在暂停页查看其他挑战。"),4);
    }
    static Vector3 Hoop(int side)=>V(14+side*7.69f,2.93f,-19);
    bool Basket(Ray ray,out Vector3 aim){
        for(int s=-1;s<=1;s+=2){
            var v=Hoop(s)-ray.origin;
            if(v.x*s>1.9f && v.sqrMagnitude<144 && Vector3.Dot(v.normalized,ray.direction)>.974f &&
               !Physics.Raycast(ray,v.magnitude-.55f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                aim=Hoop(s);return true;
            }
        }
        aim=Vector3.zero;return false;
    }
    void CheckBasket(Item o,Vector3 p){
        // Only a downward crossing of the rim counts. Sweep the segment to account for slow frames.
        if(o.last.y<=2.93f || p.y>2.93f)return;
        var cross=Vector3.Lerp(o.last,p,(o.last.y-2.93f)/(o.last.y-p.y));
        for(int s=-1;s<=1;s+=2){
            if((cross-Hoop(s)).sqrMagnitude>.076f)continue;
            o.flying=0;
            audioFx.Play("whistle");zoom=9;
            Say("空心入网！体育部批了九秒带薪冲刺。");
            Badge(0);
            break;
        }
    }
 }
}
