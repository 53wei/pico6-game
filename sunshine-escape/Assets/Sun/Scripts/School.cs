using UnityEngine;
using static SunEscape.Art;

namespace SunEscape
{
    public static class School
    {
        const string Wall="FFEBCD", Paper="FFF9E6", Mint="85CCBD", Jade="44988E", Moss="275C5F",
            Trim="527EB0", Blue="376097", Ink="223853", Glass="76BDE3", Sky="BCEAF2", Shade="5184AF",
            Cedar="B76C41", Oak="ED9B4F", Maple="FFC272", DarkWood="784435", Metal="405464",
            Floor="F3D4A9", Tile="F9DBB5", Joint="D5BB99", Honey="FFD460", Sun="F79D40",
            Red="DB4746", Berry="933E4F", Rose="FFA88C", Green="4B9760", Lime="9FCC57",
            DeepGreen="246655", Chalk="FFF5D0", Board="24675D", Board2="225C57", Steel="ACC2CB",
            Cloth="89CBD9", Ice="DEF8F2", Black="262D40", Lilac="B6ABE1", Plum="745994";
        static readonly float[] Centers={-16,-5,6};
        static readonly float[] Bounds={-22,-10,0,12};
        static readonly string[] Names={"自习教室","教务处","广播室"};
        static readonly string[] Colors={Red,Blue,Plum};
        static readonly string[] Books={Red,Honey,Jade,Sky,Blue,Rose,Lilac};

        public static void Build(Transform parent)
        {
            var root=Group(parent,"Sunshine Hall",Vector3.zero);
            // One continuous level floor, with a separate corridor finish.
            Box(root,V(-21.5f,.005f,-5),V(19,.03f,34),Floor);
            Box(root,V(-9.5f,.005f,-5),V(5,.03f,34),Ice);
            for(int i=0;i<17;i++)
            {
                float z=-21+2*i;
                if(i%2==0) Box(root,V(-21.5f,.021f,z),V(18.96f,.002f,1.99f),Tile);
                Box(root,V(-19,.023f,z+1),V(23.96f,.003f,.019f),Joint);
            }
            for(float x=-29;x<=-13;x+=2) Box(root,V(x,.024f,-5),V(.018f,.003f,34),Joint);
            foreach(float x in new[]{-11.65f,-7.5f}) Box(root,V(x,.025f,-5),V(.14f,.004f,33.98f),Jade);
            for(int i=0;i<4;i++)
            {
                var z=Bounds[i];
                Box(root,V(-21.5f,2.25f,z),V(19,4.5f,.22f),Wall,true);
                Box(root,V(-21.5f,.65f,z),V(19,1.26f,.25f),Mint);
                Box(root,V(-21.5f,1.28f,z),V(19,.08f,.29f),Jade);
                Box(root,V(-21.5f,.1f,z),V(19,.17f,.28f),Moss);
                Box(root,V(-21.5f,4.24f,z),V(19,.32f,.55f),Paper);
            }
            for(int i=0;i<3;i++)
            {
                var room=Group(root,Names[i],V(0,0,Centers[i]));
                float d=(Bounds[i+1]-Bounds[i])*.5f;
                Windows(room,d);
                Passage(room,d,i);
                Interior(room,d,i);
            }
            Facade(root);
        }

        static void Windows(Transform p,float d)
        {
            // Transparent portions are left open to the sky. One collider represents the window panes.
            Solid(p,V(-30.91f,2.25f,0),V(.23f,4.5f,2*d));
            Box(p,V(-30.91f,.5f,0),V(.2f,1,2*d),Mint);
            Box(p,V(-30.88f,.97f,0),V(.48f,.12f,2*d),Jade);
            Box(p,V(-30.91f,4.02f,0),V(.2f,.95f,d*2),Wall);
            Box(p,V(-30.87f,3.57f,0),V(.27f,.14f,d*2),Blue);
            float opening=d-.42f;
            for(int i=0;i<=8;i++)
            {
                float z=Mathf.Lerp(-opening,opening,i/8f);
                bool thick=i%4==0;
                Box(p,V(-30.89f,2.28f,z),V(.19f,2.55f,thick?.17f:.074f),Trim);
                Box(p,V(-30.775f,2.28f,z),V(.043f,2.55f,thick?.084f:.028f),Ice);
            }
            Box(p,V(-30.85f,2.98f,0),V(.15f,.083f,opening*2),Trim);
            Box(p,V(-30.43f,3.8f,0),V(.1f,.1f,d*2),Ink);
            foreach(int s in new[]{-1,1})
            {
                Box(p,V(-30.9f,2.27f,s*(d-.2f)),V(.25f,2.6f,.42f),Wall);
                for(int j=0;j<4;j++)
                {
                    float z=s*(d-.37f-j*.24f);
                    var curtain=Box(p,V(-30.49f+(.08f*(j%2)),2.36f,z),V(.14f,2.87f-.04f*j,.29f),
                        j%2==0?Cloth:Sky,false,15*s);
                    curtain.localRotation*=Quaternion.Euler(s*(3+j*1.6f),0,0);
                    Box(p,V(-30.45f,3.76f,z),V(.12f,.19f,.09f),Paper);
                }
                Box(p,V(-30.43f,1.72f,s*(d-.65f)),V(.43f,.14f,1.05f),Jade);
            }
            Pot(p,-30.74f,1.03f,-1.28f,.49f);
            Pot(p,-30.74f,1.03f,1.42f,.4f);
        }

        static void Passage(Transform room,float d,int i)
        {
            float width=2.16f;
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*(d+width)/2,len=d-width;
                Solid(room,V(-12,2.25f,z),V(.26f,4.5f,len));
                Box(room,V(-12,.61f,z),V(.23f,1.23f,len),Mint);
                Box(room,V(-12,1.24f,z),V(.42f,.12f,len),Jade);
                Box(room,V(-12,.095f,z),V(.27f,.16f,len),Moss);
                Box(room,V(-12,3.75f,z),V(.23f,1.5f,len),Wall);
                Box(room,V(-12,2.16f,s*(d-.34f)),V(.24f,1.84f,.68f),Wall);
                Box(room,V(-12,2.16f,s*(width+.28f)),V(.24f,1.84f,.56f),Wall);
                Box(room,V(-12,1.55f,s*width),V(.35f,3.1f,.18f),Blue);
                for(int j=0;j<3;j++)
                    Box(room,V(-12,2.16f,s*Mathf.Lerp(width+.55f,d-.69f,j*.5f)),V(.18f,1.82f,.09f),Trim);
                Box(room,V(-12,2.65f,z),V(.14f,.06f,len-.97f),Trim);
                Box(room,V(-12,3.02f,z),V(.29f,.1f,len),Trim);
            }
            Box(room,V(-12,3.78f,0),V(.23f,1.44f,width*2),Wall,true);
            Box(room,V(-12,3.07f,0),V(.38f,.17f,width*2+.2f),Blue);
            var door=Group(room,"Portal",V(-11.83f,0,0),-90);
            Box(door,V(0,3.67f,0),V(3.86f,.79f,.14f),Colors[i]);
            Box(door,V(-1.52f,3.67f,-.09f),V(.62f,.62f,.06f),Paper);
            Sign(door,"0"+(i+1),V(-1.52f,3.68f,-.134f),.32f,Colors[i]);
            Sign(door,Names[i],V(.29f,3.68f,-.085f),.43f,Paper);
            Sign(room,Names[i],V(-12.15f,3.63f,0),.38f,Blue,90);
            // A wall-mounted corridor noticeboard.
            var wall=Group(room,"Notice",V(-11.865f,0,d-.36f),-90);
            Box(wall,V(0,1.95f,0),V(.65f,1.08f,.075f),Colors[i]);
            Sign(wall,"请勿\n喧哗",V(0,1.96f,-.05f),.22f,Paper);
        }

        static void Interior(Transform p,float d,int i)
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<3;j++)
                {
                    float x=-27.5f+j*6.1f,z=s*(d*.55f);
                    for(int n=-1;n<=1;n+=2)Box(p,V(x+n*.86f,4.14f,z),V(.034f,.66f,.034f),Metal);
                    Box(p,V(x,3.81f,z),V(2.45f,.13f,.46f),Steel);
                    for(int n=-1;n<=1;n+=2)Box(p,V(x,3.73f,z+n*.12f),V(2.34f,.072f,.1f),Paper);
                }
                float fx=-21.5f+s*4;
                Cyl(p,V(fx,4.03f,0),.044f,.89f,Metal);
                Cyl(p,V(fx,3.55f,0),.235f,.24f,Trim);
                for(int j=0;j<3;j++)
                {
                    var blade=Group(p,"Fan",V(fx,3.59f,0),j*120+i*24);
                    Box(blade,V(.71f,0,0),V(1.2f,.065f,.24f),Ice);
                }
                Pot(p,-13.38f,.025f,s*(d-.98f),1.28f);
            }
            // A standing board at the north wall and a window-side pennant.
            var board=Group(p,"Chalk",V(-21.5f,0,d-.185f));
            Chalkboard(board,i);
            Clock(p,-27.76f,2.79f,d-.23f);
            var banner=Group(p,"Motto",V(-30.72f,4.05f,0),-90);
            Box(banner,V(0,0,0),V(7.1f,.69f,.1f),Red);
            Sign(banner,new[]{"学海无涯   回头有门","等待也是学习","下课铃还在路上"}[i],V(0,0,-.07f),.39f,Paper);
            var south=Group(p,"Bulletins",V(-21.5f,0,-d+.16f),180);
            Bulletin(south,i);
            for(int j=0;j<2;j++)
            {
                var poster=Group(p,"Print",V(-15.62f-j*1.64f,0,-d+.18f),180);
                Print(poster,i+j);
            }
            if(i==0)
            {
                for(int a=0;a<4;a++)
                for(int r=0;r<4;r++)
                    Desk(p,-28.4f+a*1.74f,-3.72f+r*2.3f,0,4*a+r);
                for(int a=0;a<5;a++) Desk(p,-20+a*1.34f,-4.37f,0,8+a);
                Desk(p,-22.2f,4.62f,180,0);
                Cabinet(p,-28.1f,-5.24f,0,3);
            }
            if(i==1)
            {
                for(int k=0;k<3;k++)
                {
                    Workstation(p,-27.8f,k*2.84f-2.8f,90,k);
                    Workstation(p,-24.4f,k*2.84f-2.8f,-90,k+2);
                }
                Cabinet(p,-26.3f,-4.38f,0,4);
                Cabinet(p,-16.6f,4.38f,180,3);
                Bench(p,-18,-4.26f,0);
            }
            if(i==2)
            {
                Studio(p);
                Cabinet(p,-17.2f,-5.3f,0,4);
                Bench(p,-18,4.96f,180);
            }
        }

        static void Chalkboard(Transform p,int i)
        {
            Box(p,V(0,2,0),V(9.32f,2.32f,.13f),Cedar);
            Box(p,V(0,2,-.071f),V(9.12f,2.13f,.035f),Board);
            Box(p,V(2.93f,2,-.096f),V(3.21f,2.11f,.02f),Board2);
            Box(p,V(0,.87f,-.1f),V(9.55f,.085f,.32f),Oak);
            Box(p,V(1.33f,2,-.113f),V(.045f,2.12f,.047f),Oak);
            var title=Sign(p,new[]{"准点下课仅供参考","先交证明  再领证明","校园之声"}[i],V(-1.54f,2.33f,-.116f),.52f,Chalk);
            title.transform.localRotation=Quaternion.Euler(0,0,1.6f);
            Beam(p,V(-3.92f,1.93f,-.117f),V(.76f,2.02f,-.117f),.035f,Honey);
            Sign(p,new[]{"课间十分钟    审批中","请先取号    继续等待","正在直播    请勿喧哗"}[i],V(-1.58f,1.48f,-.124f),.31f,Sky);
            Sign(p,"今日通知",V(2.81f,2.73f,-.129f),.29f,Honey);
            // Chalk sketch of the sun, hills, and an arrow.
            Vector3 Point(float x,float y) => V(x,y,-.13f);
            for(int j=0;j<14;j++)
            {
                Vector3 Spot(float a,float r) => Point(2.27f+Mathf.Cos(a*.4488f)*r,1.97f+Mathf.Sin(a*.4488f)*r);
                Beam(p,Spot(j,.24f),Spot(j+1,.24f),.027f,Honey);
                if(j%2==0)Beam(p,Spot(j,.3f),Spot(j,.41f),.024f,Honey);
            }
            Beam(p,Point(2.46f,1.22f),Point(3.32f,2.11f),.04f,Chalk);
            Beam(p,Point(3.32f,2.11f),Point(4.14f,1.22f),.04f,Chalk);
            Beam(p,Point(1.78f,1.25f),Point(4.25f,1.24f),.04f,Chalk);
            for(int j=0;j<4;j++)Box(p,V(-3.5f+j*.2f,.937f,-.161f),V(.145f,.04f,.04f),Books[j]);
            Box(p,V(2,.98f,-.157f),V(.39f,.135f,.13f),Honey);
            Box(p,V(0,3.77f,0),V(7.9f,.72f,.09f),Red);
            Sign(p,new[]{"奔向阳光   前途无量","保持微笑   认真摸鱼","奋斗快乐   早退有理"}[i],V(0,3.77f,-.064f),.42f,Paper);
        }

        static void Clock(Transform p,float x,float y,float z)
        {
            var q=Group(p,"Clock",V(x,y,z));
            Cyl(q,Vector3.zero,.65f,.16f,Blue,24).localRotation=Quaternion.Euler(90,0,0);
            Cyl(q,V(0,0,-.088f),.58f,.023f,Paper,24).localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Box(q,V(.49f*Mathf.Sin(a),.49f*Mathf.Cos(a),-.107f),V(.036f,.108f,.02f),Ink).localRotation=Quaternion.Euler(0,0,-i*30);
            }
            Beam(q,V(0,0,-.13f),V(-.07f,.445f,-.13f),.041f,Ink);
            Beam(q,V(0,0,-.14f),V(.15f,-.277f,-.14f),.06f,Ink);
            Ball(q,V(0,0,-.155f),V(.1f,.1f,.057f),Red);
        }

        static void Bulletin(Transform p,int i)
        {
            Box(p,V(0,2.23f,0),V(5.5f,2.36f,.09f),Cedar);
            Box(p,V(0,2.23f,-.065f),V(5.35f,2.21f,.055f),Maple);
            Box(p,V(0,3.03f,-.12f),V(5.31f,.52f,.074f),Colors[i]);
            Sign(p,new[]{"作业自愿   留下补签","集体荣誉","快乐放学"}[i],V(0,3.03f,-.175f),.32f,Paper);
            for(int j=0;j<6;j++)
            {
                var note=Group(p,"Memo",V(-2.16f+.864f*j,2.06f,-.121f));
                note.localRotation=Quaternion.Euler(0,0,j%2==0?4:-6);
                Box(note,Vector3.zero,V(.71f,1.04f,.025f),j%2==0?Paper:Ice);
                Box(note,V(0,.26f,-.022f),V(.47f,.11f,.013f),Books[(i+j)%7]);
                Ball(note,V(0,.45f,-.04f),V(.095f,.095f,.065f),Red);
                for(int n=0;n<4;n++)Box(note,V(-.02f,-.137f*n,-.027f),V(n==3?.31f:.52f,.03f,.012f),Steel);
            }
        }

        static void Print(Transform p,int i)
        {
            Box(p,V(0,2.22f,0),V(1.46f,2.12f,.07f),Paper);
            Box(p,V(0,2.24f,-.05f),V(1.32f,1.96f,.05f),i%2==0?Blue:Jade);
            Cyl(p,V(.2f,2.62f,-.09f),.34f,.025f,Honey,16).localRotation=Quaternion.Euler(90,0,0);
            Beam(p,V(-.55f,1.82f,-.11f),V(.42f,2.51f,-.11f),.11f,Paper);
            Beam(p,V(.06f,2.48f,-.11f),V(.42f,2.51f,-.11f),.09f,Paper);
            Beam(p,V(.31f,2.16f,-.11f),V(.42f,2.51f,-.11f),.09f,Paper);
            Box(p,V(0,1.52f,-.08f),V(.84f,.09f,.03f),Ice);
        }

        static void Pot(Transform p,float x,float y,float z,float h)
        {
            var q=Group(p,"Plant",V(x,y,z));q.localScale=Vector3.one*h;
            Cyl(q,V(0,.165f,0),.196f,.33f,Cedar,9);
            Cyl(q,V(0,.308f,0),.225f,.078f,Oak,9);
            Cyl(q,V(0,.35f,0),.192f,.018f,DarkWood,9);
            for(int j=0;j<8;j++)
            {
                var g=Group(q,"Leaf",Vector3.zero,137*j);
                Ball(g,V(.14f,.57f+(j%3)*.09f,0),V(.149f,.63f,.21f),j%3==0?Lime:j%3==1?Green:DeepGreen)
                    .localRotation=Quaternion.Euler(0,0,-38+j*4);
            }
            if(h>.9f) Solid(q,V(0,.27f,0),V(.42f,.54f,.42f));
        }

        static void Chair(Transform p)
        {
            Solid(p,V(0,.43f,-.755f),V(.54f,.86f,.55f));
            Box(p,V(0,.487f,-.75f),V(.55f,.075f,.51f),Oak);
            Box(p,V(0,.898f,-1),V(.57f,.23f,.075f),Maple);
            for(int s=-1;s<=1;s+=2)
            {
                Box(p,V(.214f*s,.49f,-.973f),V(.045f,.929f,.052f),Metal);
                Box(p,V(.214f*s,.251f,-.56f),V(.045f,.45f,.052f),Metal);
            }
        }

        static void Desk(Transform p,float x,float z,float yaw,int n)
        {
            var q=Group(p,"Pupil desk",V(x,0,z),yaw);
            Solid(q,V(0,.455f,0),V(1.03f,.87f,.679f));
            Box(q,V(0,.845f,0),V(1.056f,.095f,.703f),Maple);
            Box(q,V(0,.77f,0),V(.999f,.081f,.67f),Cedar);
            Box(q,V(0,.653f,.266f),V(.92f,.23f,.07f),Oak);
            Box(q,V(0,.555f,0),V(.935f,.045f,.572f),Oak);
            for(int a=-1;a<=1;a+=2)
                for(int s=-1;s<=1;s+=2) Box(q,V(.41f*s,.391f,.259f*a),V(.057f,.73f,.057f),Metal);
            Chair(q);
            if(n%4==1)return;
            Box(q,V(.24f,.918f,.084f),V(.327f,.045f,.422f),Books[n%7],false,n%2==0?7:-11);
            Box(q,V(.232f,.945f,.084f),V(.27f,.015f,.29f),Paper);
            if(n%3==1)
            {
                Cyl(q,V(-.289f,1.027f,.15f),.066f,.273f,Sky);
                Cyl(q,V(-.289f,1.179f,.15f),.049f,.04f,Blue);
            }
            if(n%3==0)Box(q,V(-.168f,.912f,-.12f),V(.27f,.023f,.023f),Red,false,17);
        }

        static void Workstation(Transform p,float x,float z,float yaw,int n)
        {
            var q=Group(p,"Clerk desk",V(x,0,z),yaw);
            Solid(q,V(0,.447f,0),V(2.19f,.84f,.88f));
            Box(q,V(0,.819f,0),V(2.22f,.1f,.905f),Maple);
            Box(q,V(0,.398f,.368f),V(2.06f,.736f,.08f),Jade);
            Box(q,V(.706f,.4f,0),V(.59f,.75f,.8f),Steel);
            Box(q,V(-.97f,.4f,0),V(.09f,.75f,.8f),Steel);
            for(int j=0;j<3;j++)Box(q,V(.706f,.22f+j*.213f,-.42f),V(.27f,.033f,.044f),Ink);
            Box(q,V(0,1.093f,.17f),V(.087f,.45f,.074f),Ink);
            Box(q,V(0,1.352f,.17f),V(.934f,.551f,.092f),Black,true);
            Box(q,V(0,1.352f,.113f),V(.877f,.48f,.022f),Blue);
            Box(q,V(0,1.35f,.091f),V(.62f,.324f,.011f),Ice);
            for(int j=0;j<3;j++)Box(q,V(-.06f,1.437f-j*.074f,.076f),V(.402f,.024f,.012f),j==0?Red:Steel);
            Box(q,V(0,.895f,-.235f),V(.618f,.04f,.194f),Black);
            Box(q,V(.7f,1,.0f),V(.395f,.259f,.56f),Paper);
            Box(q,V(.7f,1.146f,0),V(.406f,.046f,.57f),Books[n]);
            Pot(q,-.781f,.87f,.157f,.543f);
            Chair(q);
        }

        static void Cabinet(Transform p,float x,float z,float yaw,int n)
        {
            var q=Group(p,"Filing",V(x,0,z),yaw);
            Box(q,V(0,.684f,0),V(n,1.32f,.69f),Cedar,true);
            Box(q,V(0,1.377f,0),V(n+.07f,.069f,.735f),Maple);
            for(int j=0;j<n;j++)
            {
                float u=j-(n-1)*.5f;
                Box(q,V(u,.66f,-.36f),V(.96f,1.205f,.052f),Wall);
                Box(q,V(u+.339f,.771f,-.408f),V(.058f,.206f,.043f),Metal);
            }
            for(int i=0;i<6;i++)Box(q,V(-n*.5f+.22f+i*.14f,1.63f,0),V(.13f,.443f,.41f),Books[i]);
            Pot(q,n*.5f-.4f,1.416f,0,.78f);
        }

        static void Bench(Transform p,float x,float z,float yaw)
        {
            var q=Group(p,"Bench",V(x,0,z),yaw);
            Box(q,V(0,.451f,0),V(3.46f,.113f,.61f),Oak,true);
            Box(q,V(0,.812f,.289f),V(3.46f,.511f,.11f),Maple,true);
            for(int s=-1;s<=1;s+=2) Box(q,V(s*1.31f,.23f,0),V(.105f,.412f,.5f),Metal,true);
        }

        static void Studio(Transform p)
        {
            var q=Group(p,"Sound booth",V(-26,0,0),90);
            Box(q,V(0,.44f,0),V(4.35f,.84f,1.37f),Ink,true);
            Box(q,V(0,.899f,0),V(4.47f,.106f,1.43f),Maple);
            Box(q,V(0,.999f,-.159f),V(2.2f,.11f,.73f),Black);
            for(int i=0;i<10;i++)
            {
                float x=-.93f+.206f*i;
                Box(q,V(x,1.066f,-.211f),V(.05f,.03f,.408f),Steel);
                Box(q,V(x,1.1f,-.354f+(i%4)*.087f),V(.123f,.055f,.097f),i%3==0?Red:Ice);
                Cyl(q,V(x,1.099f,.074f),.059f,.093f,Honey);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var chair=Group(q,"DJ",V(.81f*s,0,-.364f));
                Chair(chair);
                Box(q,V(s*1.718f,1.401f,.19f),V(.635f,.89f,.571f),Black,true);
                foreach(float y in new[]{1.224f,1.605f})
                    Cyl(q,V(s*1.718f,y,-.123f),.166f,.095f,y>1.4f?Glass:Honey).localRotation=Quaternion.Euler(90,0,0);
                Cyl(q,V(s*1.289f,1.276f,-.265f),.029f,.69f,Metal);
                Beam(q,V(s*1.289f,1.61f,-.265f),V(s*.958f,1.478f,-.77f),.054f,Metal);
                Ball(q,V(s*.958f,1.478f,-.77f),V(.18f,.179f,.235f),Red);
            }
            for(int m=0;m<2;m++)
            {
                var speaker=Group(p,"Speaker",V(-27.1f,0,m==0?-4.331f:4.331f),90);
                Box(speaker,V(0,1.121f,0),V(1.56f,2.2f,1.12f),Black,true);
                for(int k=0;k<2;k++)
                {
                    float y=.633f+k*.991f;
                    Cyl(speaker,V(0,y,-.593f),.481f,.091f,Metal).localRotation=Quaternion.Euler(90,0,0);
                    Cyl(speaker,V(0,y,-.66f),.299f,.077f,Ink).localRotation=Quaternion.Euler(90,0,0);
                    Ball(speaker,V(0,y,-.7f),V(.318f,.318f,.148f),Lilac);
                }
            }
        }

        static void Facade(Transform p)
        {
            Box(p,V(-19,4.51f,-5),V(24,.22f,34.12f),Paper);
            Box(p,V(-19,8.17f,-5),V(24,.19f,34.12f),Paper);
            Box(p,V(-19,11.98f,-5),V(24,.32f,34.12f),Paper);
            Box(p,V(-19,12.25f,-5),V(24,.26f,34.12f),Blue);
            Box(p,V(-21.5f,8.23f,-5),V(19,7.41f,33.987f),Wall);
            for(int i=0;i<4;i++)
            {
                float z=Bounds[i];
                Box(p,V(-11.705f,6,z),V(.625f,12,.62f),Paper,true);
                Box(p,V(-11.70f,.7f,z),V(.68f,1.4f,.675f),Jade);
            }
            // Floor bands, recessed gallery windows, and shallow sunshades.
            for(int story=0;story<2;story++)
            {
                float y=4.58f+story*3.72f;
                Box(p,V(-7.12f,y+.43f,-5),V(.2f,1,34.13f),Mint);
                Box(p,V(-7.12f,y+.965f,-5),V(.25f,.104f,34.16f),Blue);
                Box(p,V(-7.08f,y-.06f,-5),V(.23f,.223f,34.18f),Jade);
                for(int j=0;j<9;j++)
                    Box(p,V(-7.25f,y+1.81f,-21.66f+j*4.16f),V(.43f,3.77f,.46f),Paper);
                for(int s=-1;s<=1;s+=2)
                {
                    float wx=s>0?-11.955f:-31.045f;
                    for(int j=0;j<10;j++)
                    {
                        float z=-20.31f+j*3.396f;
                        Box(p,V(wx,y+1.94f,z),V(.12f,2.31f,2.87f),Trim);
                        for(int k=-1;k<=1;k+=2)
                            Box(p,V(wx+s*.091f,y+1.82f,z+k*.683f),V(.081f,1.811f,1.27f),s>0?Shade:Glass);
                        Box(p,V(wx+s*.091f,y+2.914f,z),V(.081f,.194f,2.66f),Sky);
                    }
                    for(int j=0;j<5;j++)
                    {
                        float wz=s>0?12.02f:-22.02f,x=-28.84f+j*3.66f;
                        Box(p,V(x,y+1.95f,wz),V(2.57f,2.19f,.14f),Blue);
                        for(int k=-1;k<=1;k+=2)
                            Box(p,V(x+k*.593f,y+1.95f,wz+s*.085f),V(1.075f,2,.071f),Glass);
                    }
                }
            }
            var tower=Group(p,"Hall title",V(-7.25f,0,-5),-90);
            Box(tower,V(0,8.28f,0),V(4.17f,7.79f,.528f),Paper);
            Box(tower,V(0,8.27f,-.301f),V(3.83f,7.43f,.12f),Red);
            Sign(tower,"教\n学\n楼",V(0,8.29f,-.38f),1.58f,Paper);
            for(int j=0;j<2;j++)
            {
                float u=j==0?-10:10;
                Box(tower,V(u,8.48f,-.32f),V(13.1f,1.274f,.128f),Blue);
                Sign(tower,j==0?"运动阳光     奋斗快乐":"学海无涯     回头有门",V(u,8.46f,-.404f),.72f,Paper);
            }
        }
    }
}
