using UnityEngine;
using static SunEscape.Art;

namespace SunEscape
{
 public static class DormHall
 {
    public const float Front=20.1f, Walkway=18.62f, Window=3.25f;
    public static float Center(int room)=>7+7.5f*room;
    const string Plaster="F8E5C0", Pine="9B573C", Frame="244863", Steel="4B7984", Gold="FFBC54";
    public static void Build(Transform map){
        var p=Group(map,"向阳公寓 · 六人间",Vector3.zero);
        Box(p,V(14.5f,.019f,21.6f),V(22.8f,.038f,9.3f),"DBAE86");
        Box(p,V(14.5f,1.68f,25.92f),V(22.72f,3.36f,.2f),Plaster,true);
        Box(p,V(14.5f,3.43f,21.7f),V(23.25f,.22f,8.95f),Frame,true);
        Box(p,V(14.5f,5.23f,23),V(22.7f,3.4f,6),"CA624B");
        Box(p,V(14.5f,6.97f,23),V(23.3f,.25f,6.75f),Frame);
        Box(p,V(14.5f,6.75f,19.86f),V(22.81f,.16f,.3f),Plaster);
        Box(p,V(14.5f,3.46f,17.19f),V(23.31f,.34f,.12f),"D66340");
        Box(p,V(14.5f,4.04f,17.26f),V(6.1f,1.1f,.18f),Frame);
        Sign(p,"向 阳 公 寓    •    1 栋",V(14.5f,4.04f,17.15f),.49f,"FFF1AD");
        for(int n=0;n<3;n++)Room(Group(p,"10"+(n+1),V(Center(n),0,23)),n);
        // The sill blocks walking. A deliberate interaction takes the player across.
        var w=Group(p,"101 西窗",V(Window,0,23),-90);
        for(int s=-1;s<=1;s+=2){
            Box(w,V(2.02f*s,1.68f,0),V(1.98f,3.36f,.2f),Plaster,true);
            Box(w,V(1.05f*s,1.81f,0),V(.11f,1.9f,.31f),Steel);
        }
        Box(w,V(0,.47f,0),V(2.1f,.94f,.2f),Plaster,true);
        Box(w,V(0,3,0),V(2.1f,.71f,.2f),Plaster,true);
        Box(w,V(0,.96f,0),V(2.35f,.12f,.54f),Pine);
        Box(w,V(0,2.66f,0),V(2.35f,.12f,.34f),Steel);
        Solid(w,V(0,1.79f,0),V(2.06f,1.75f,.05f));
        Box(w,V(.87f,1.34f,-.19f),V(.13f,.28f,.14f),Gold);
        Sign(w,"一楼禁止高空跳伞",V(0,2.98f,-.12f),.184f,Frame);
        for(int i=0;i<4;i++){
            float x=Window+7.5f*i;
            Box(p,V(x,1.67f,17.47f),V(.32f,3.34f,.32f),Plaster,true);
            Box(p,V(x,.46f,17.47f),V(.36f,.92f,.36f),Steel);
        }
    }
    static void Room(Transform p,int n){
        string linen=n==0?"488AAA":n==1?"E18A3E":"57AB96";
        Box(p,V(3.75f,1.68f,0),V(.2f,3.36f,5.83f),Plaster,true);
        Box(p,V(0,2.97f,-2.9f),V(2.45f,.77f,.22f),Plaster,true);
        Box(p,V(0,2.94f,-3.06f),V(1.53f,.55f,.15f),Frame);
        Sign(p,"10"+(n+1),V(0,2.94f,-3.15f),.38f,"FFEFAB");
        Box(p,V(0,3.23f,0),V(2.1f,.11f,.45f),"FFECAB");
        Box(p,V(0,3.23f,-4.24f),V(1.4f,.13f,.29f),"FFF0AD");
        Box(p,V(0,.043f,-2.38f),V(2.16f,.01f,.85f),linen);
        for(int s=-1;s<=1;s+=2){
            float x=s*2.46f;
            Box(p,V(x,1.68f,-2.9f),V(2.52f,3.36f,.22f),Plaster,true);
            Box(p,V(x,.53f,-3.04f),V(2.52f,1.06f,.1f),Steel);
            Box(p,V(s*1.2f,1.34f,-2.91f),V(.12f,2.68f,.37f),Frame);
            Box(p,V(x,1.86f,-3.03f),V(1.66f,1.32f,.08f),Frame);
            for(int j=-1;j<=1;j+=2){
                Box(p,V(x+j*.394f,1.86f,-3.09f),V(.72f,1.16f,.06f),"6494AC");
                float u=s*1.82f+j*.62f;
                Box(p,V(u,5.21f,-3.08f),V(1.24f,1.96f,.16f),Frame);
                Box(p,V(u,5.21f,-3.19f),V(1.12f,1.79f,.1f),n==1||s==j?"FFDA88":"719BAD");
                Box(p,V(u,5.64f,-3.26f),V(1.18f,.06f,.07f),Frame);
            }
            Box(p,V(s*1.82f,4.2f,-3.23f),V(2.76f,.13f,.49f),Plaster);
        }
        Bunk(Group(p,"上下铺",V(2.78f,0,.82f)),linen);
        Bunk(Group(p,"上下铺",V(-2.05f,0,2.12f),-90),linen);
        Bunk(Group(p,"上下铺",V(-2.08f,0,-1.99f),90),linen);
        // A central desk leaves the west window and both sides of the aisle clear.
        Box(p,V(.44f,.8f,2.31f),V(2.26f,.14f,.88f),"CE834C");
        Solid(p,V(.44f,.45f,2.31f),V(2.26f,.9f,.88f));
        for(int s=-1;s<=1;s+=2)
            Box(p,V(.44f+s*.98f,.4f,2.31f),V(.13f,.8f,.73f),Pine);
        for(int i=0;i<4;i++)
            Box(p,V(1.15f,.92f+i*.092f,2.32f),V(.44f,.09f,.33f),i%2==0?linen:Gold,false,i*9);
        Box(p,V(.37f,2,2.77f),V(2.43f,1.23f,.064f),Frame);
        Box(p,V(.37f,2,2.72f),V(2.3f,1.1f,.065f),"30665F");
        Sign(p,new[]{"应到  6    /    实到  7","窗把手借用处","静  音  寝  室"}[n],V(.37f,2,2.67f),.234f,"FFF3BB");
        Box(p,V(2.95f,1.16f,-1.64f),V(1.22f,2.28f,.75f),Steel,true);
        for(int i=0;i<2;i++){
            float a=2.67f+.57f*i;
            Box(p,V(a,1.16f,-2.03f),V(.51f,2.14f,.06f),linen);
            for(int j=0;j<3;j++)Box(p,V(a,1.96f-j*.085f,-2.07f),V(.31f,.04f,.02f),Frame);
            Box(p,V(a+.16f,1.27f,-2.08f),V(.04f,.18f,.07f),Gold);
        }
    }
    static void Bunk(Transform p,string tint){
        Solid(p,V(0,1.1f,0),V(1.21f,2.21f,2.31f));
        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
            Box(p,V(.55f*a,1.13f,b*1.095f),V(.1f,2.26f,.1f),Frame);
        for(int i=0;i<2;i++){
            float y=.47f+i*1.26f;
            Box(p,V(0,y,0),V(1.16f,.13f,2.22f),Pine);
            Box(p,V(0,y+.12f,0),V(1.07f,.14f,2.12f),"FFEACC");
            Box(p,V(0,y+.21f,-.26f),V(1.09f,.15f,1.48f),tint);
            Box(p,V(0,y+.29f,.27f),V(1.094f,.025f,.12f),"FFF1D0");
            Ball(p,V(0,y+.24f,.75f),V(.84f,.22f,.49f),"FFEDD9");
        }
        Box(p,V(-.56f,2.19f,.39f),V(.08f,.1f,1.41f),Frame);
        for(int a=0;a<2;a++)Box(p,V(-.61f,.98f,-1+a*.51f),V(.07f,1.96f,.06f),Steel);
        for(int i=1;i<6;i++)Box(p,V(-.62f,.32f*i,-.74f),V(.08f,.056f,.54f),Gold);
    }
 }
}
