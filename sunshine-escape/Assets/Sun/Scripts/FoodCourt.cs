using UnityEngine;
using static SunEscape.Art;

namespace SunEscape
{
    // Outdoor dining court north of the teaching block. The serving side faces south.
    public static class FoodCourt
    {
        const string InkBlue="193C52", Cream="FFF5DA", Tomato="E85132", Gold="FFBD3F",
            Green="248673", Steel="94B9B9", Maple="BE6638", Tile="F5DFBA";
        static readonly string[] Paints={Tomato,Green,"3E72B9"};
        public static readonly string[] Dishes={"高数炒饭","满分包子","冰豆浆"};
        public static Vector3 Counter(int id)=>id==3?V(-11.45f,.05f,21.7f):V(-25.2f+id*4.2f,.05f,22.85f);

        static void Bun(Transform p,Vector3 at,float size,bool mascot=false)
        {
            var b=Group(p,"包子",at);
            b.localScale=Vector3.one*size;
            Ball(b,V(0,.35f,0),V(1.12f,.74f,1.05f),Cream);
            for(int i=0;i<7;i++){
                var lobe=Group(b,"褶",Vector3.zero,i*360f/7);
                Ball(lobe,V(0,.606f,.137f),V(.22f,.21f,.4f),"FFDEA3");
            }
            if(!mascot)return;
            for(int s=-1;s<=1;s+=2){
                Ball(b,V(.18f*s,.4f,-.479f),V(.066f,.1f,.065f),InkBlue);
                Ball(b,V(.28f*s,.303f,-.445f),V(.125f,.062f,.057f),"FF8669");
                Beam(b,V(0,.28f,-.508f),V(s*.069f,.319f,-.502f),.021f,InkBlue);
            }
            Cyl(b,V(0,.75f,0),.258f,.19f,Tomato);
            Cyl(b,V(0,.83f,0),.274f,.1f,Cream);
            for(int i=-1;i<=1;i++)Ball(b,V(i*.172f,.96f-Mathf.Abs(i)*.03f,0),V(.32f,.31f,.43f),Cream);
        }

        public static Transform Dish(Transform p,int id,Vector3 pos,float size)
        {
            var t=Group(p,Dishes[id],pos);
            t.localScale=Vector3.one*size;
            if(id==0){
                Cyl(t,V(0,.035f,0),.24f,.07f,Tomato);
                Cyl(t,V(0,.117f,0),.32f,.143f,Cream);
                Cyl(t,V(0,.195f,0),.33f,.042f,InkBlue);
                Ball(t,V(0,.2f,0),V(.596f,.32f,.596f),Gold);
                for(int i=0;i<10;i++){
                    float r=.08f+.057f*(i%3),a=2.38f*i;
                    Box(t,V(r*Mathf.Sin(a),.354f-r*r,Mathf.Cos(a)*r),V(.062f,.052f,.046f),i%2==0?Tomato:Green,false,53*i);
                }
                Beam(t,V(.12f,.22f,0),V(.38f,.56f,.1f),.047f,Maple);
            }else if(id==1){
                Cyl(t,V(0,.061f,0),.35f,.122f,Maple);
                Cyl(t,V(0,.128f,0),.36f,.049f,Gold);
                Bun(t,V(0,.145f,0),.52f);
            }else{
                Cyl(t,V(0,.262f,0),.185f,.524f,Cream);
                Cyl(t,V(0,.273f,0),.19f,.252f,Paints[2]);
                Cyl(t,V(0,.542f,0),.205f,.065f,Gold);
                Beam(t,V(0,.55f,0),V(.073f,.829f,0),.048f,Tomato);
            }
            return t;
        }

        public static void Build(Transform map)
        {
            var p=Group(map,"向阳食堂",V(-21,0,23.75f));
            Box(p,V(0,.007f,-2.23f),V(19,.018f,9.14f),Tile);
            for(int i=-4;i<=4;i++)Box(p,V(i*2,.018f,-2.23f),V(.015f,.003f,9.1f),"D9B88D");
            for(int i=-3;i<=1;i++)Box(p,V(0,.02f,i*2),V(19,.003f,.016f),"D9B88D");
            Box(p,V(0,1.87f,1.79f),V(13.26f,3.74f,.18f),Green,true);
            Box(p,V(0,3.66f,.09f),V(13.85f,.25f,4.65f),InkBlue);
            Box(p,V(0,3.845f,.09f),V(13.94f,.15f,4.78f),Gold);
            Box(p,V(0,4.44f,-1.89f),V(7.68f,1.16f,.3f),Tomato);
            Sign(p,"向  阳  食  堂",V(0,4.45f,-2.047f),.8f,Cream);
            Box(p,V(0,4.411f,-1.216f),V(2.72f,1.022f,1.155f),InkBlue);
            Bun(p,V(0,4.872f,-1.386f),2.94f,true);
            for(int s=-1;s<=1;s+=2){
                Box(p,V(6.48f*s,1.81f,.16f),V(.32f,3.62f,3.36f),Green,true);
                Box(p,V(6.48f*s,1.76f,-1.56f),V(.36f,3.52f,.13f),Tomato);
                Sign(p,"好\n好\n吃\n饭",V(6.48f*s,1.88f,-1.631f),.275f,Cream);
            }
            for(int i=-10;i<=10;i++){
                var color=i%2==0?Cream:Tomato;
                Box(p,V(i*.65f,3.35f,-1.51f),V(.65f,.15f,1.75f),color).localRotation=Quaternion.Euler(-13,0,0);
                Box(p,V(i*.65f,3.04f,-2.34f),V(.65f,.29f,.098f),color);
            }
            for(int i=0;i<3;i++){
                var w=Group(p,Dishes[i],V((i-1)*4.2f,0,0));
                string tint=Paints[i];
                Box(w,V(0,.556f,-.57f),V(4.19f,1.08f,1.11f),tint,true);
                Box(w,V(0,1.107f,-.58f),V(4.195f,.108f,1.22f),Cream);
                Box(w,V(0,.561f,-1.144f),V(3.74f,.656f,.045f),InkBlue);
                Sign(w,"0"+(i+1)+"   "+Dishes[i],V(0,.57f,-1.176f),.368f,Cream);
                Box(w,V(0,2.574f,-.63f),V(3.93f,.654f,.11f),tint);
                Sign(w,Dishes[i],V(0,2.583f,-.691f),.441f,Cream);
                Box(w,V(0,1.26f,1.635f),V(4.15f,2.43f,.108f),InkBlue);
                for(int j=-1;j<=1;j++){
                    Box(w,V(j*1.24f,1.209f,-.55f),V(1.01f,.096f,.944f),Steel);
                    Dish(w,i,V(j*1.24f,1.257f,-.54f),j==0?1.16f:.85f);
                }
                for(int j=-1;j<=1;j++){
                    Box(w,V(j*.66f,.028f,-3.7f),V(.14f,.006f,1.46f),tint);
                    Cyl(w,V(j*1.33f,3.45f,.31f),.25f,.22f,Gold);
                }
            }

            var till=Group(map,"取餐铃",Counter(3)-V(0,.05f,0));
            Cyl(till,V(0,.13f,0),.73f,.26f,InkBlue);
            Cyl(till,V(0,.611f,0),.574f,.73f,Tomato);
            Cyl(till,V(0,.986f,0),.774f,.131f,Gold);
            Cyl(till,V(0,1.109f,0),.49f,.114f,InkBlue);
            Ball(till,V(0,1.16f,0),V(.846f,.644f,.846f),Gold);
            Cyl(till,V(0,1.492f,0),.052f,.137f,InkBlue);
            Cyl(till,V(0,1.566f,0),.159f,.06f,Tomato);
            Solid(till,V(0,.715f,0),V(1.17f,1.42f,1.17f));
            Box(till,V(0,1.51f,.906f),V(.136f,3.02f,.126f),InkBlue,true);
            Box(till,V(0,2.81f,.844f),V(3.94f,1.26f,.165f),InkBlue);
            Sign(till,"按铃接单",V(0,3.028f,.75f),.476f,Gold);
            Sign(till,"满盒后严禁二次按铃",V(0,2.528f,.75f),.232f,Cream);
            Box(till,V(0,2.036f,.84f),V(3.55f,.27f,.15f),Tomato);
            Sign(till,"上次加餐，门卫都跑来了",V(0,2.037f,.752f),.18f,Cream);

            for(int i=0;i<2;i++){
                var table=Group(map,"餐桌",V(-28.33f,0,15.4f+3.79f*i));
                Box(table,V(0,.81f,0),V(3.64f,.138f,1.05f),Maple);
                Solid(table,V(0,.449f,0),V(3.6f,.872f,1.083f));
                for(int s=-1;s<=1;s+=2){
                    Box(table,V(1.42f*s,.414f,0),V(.146f,.82f,.84f),InkBlue);
                    Box(table,V(0,.47f,1.014f*s),V(3.67f,.136f,.461f),Green,true);
                    for(int j=-1;j<=1;j+=2)Box(table,V(1.42f*j,.222f,1.014f*s),V(.166f,.444f,.3f),InkBlue);
                }
                Dish(table,i,V(.84f,.88f,0),.7f);
            }
            var sign=Group(map,"外卖指路牌",V(-7.61f,0,13.98f));
            Box(sign,V(0,1.1f,0),V(.136f,2.2f,.136f),InkBlue,true);
            Box(sign,V(0,2.26f,0),V(3.47f,.79f,.106f),Tomato);
            Sign(sign,"← 食堂接单",V(0,2.27f,-.058f),.421f,Cream);
        }
    }
}
