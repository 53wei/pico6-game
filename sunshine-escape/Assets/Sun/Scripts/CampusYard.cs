using UnityEngine;

namespace SunEscape
{
    /// <summary>Campus exterior in metres. North is +Z. All painted surfaces share one walkable plane.</summary>
    public static class CampusYard
    {
        const string White="#FFF6D9", Ink="#23465B", Blue="#387D96", Coral="#D8593E",
            Yellow="#FFC555", Steel="#51757A", Sand="#E6C69F", Leaves="#4D986C", Wood="#985B3C";
        const float LaneX=14f, Half=3.65f, GrassR=8.6f, Radius=12.2f;

        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Transform G(Transform p,string n,float x,float z,float a=0) => Art.Group(p,n,V(x,0,z),a);
        static Transform B(Transform p,float x,float y,float z,float w,float h,float d,string c,bool solid=false)
            => Art.Box(p,V(x,y,z),V(w,h,d),c,solid);
        static void Ground(Transform p,float x,float z,float w,float d,string c,float y=.01f)
            => B(p,x,y-.008f,z,w,.016f,d,c);
        static void Line(Transform p,float x,float z,float w,float d,float level=.041f)
            => Ground(p,x,z,w,d,White,level);

        public static void Build(Transform parent)
        {
            var root=G(parent,"向阳大学 · 田径场",0,0);
            B(root,0,-.17f,3,150,.34f,152,"#EFD9BA",true);
            Avenue(root);
            Track(G(root,"田径场",LaneX,1));
            Court(G(root,"篮球场",14,-19));
            Stands(G(root,"东看台",27,1,90));
            Landscaping(root);
            Fence(root,0,-24,64,0);
            Fence(root,-32,4,56,90);
            Fence(root,32,4,56,90);
            Fence(root,-19.5f,32,25,0);
            Fence(root,16.5f,32,31,0);
            Gate(G(root,"向阳大学 · 北门",-3,32));
            Beyond(root);
        }

        // Circular ground markings and rims. This replaces the unit mesh but reuses its flat material.
        static void Arc(Transform p,float x,float y,float z,float r0,float r1,string color,
                        float start=0,float sweep=360,int count=40)
        {
            var tr=B(p,x,y,z,1,1,1,color);
            var v=new Vector3[(count+1)*2];
            var t=new int[count*(r0>0 ? 6:3)];
            var normals=new Vector3[v.Length];
            int next=0;
            for(int j=0;j<=count;j++)
            {
                float a=(start+sweep*j/count)*Mathf.Deg2Rad;
                Vector3 u=V(Mathf.Cos(a),0,Mathf.Sin(a));
                int k=j*2;
                v[k]=u*r0; v[k+1]=u*r1;
                normals[k]=normals[k+1]=Vector3.up;
                if(j==count) continue;
                if(r0>0) { t[next++]=k; t[next++]=k+2; t[next++]=k+3; }
                t[next++]=k; t[next++]=k+3; t[next++]=k+1;
            }
            var m=new Mesh { name="Yard arc", vertices=v, triangles=t, normals=normals, uv=new Vector2[v.Length] };
            m.RecalculateBounds();
            tr.GetComponent<MeshFilter>().sharedMesh=m;
        }

        static void Capsule(Transform p,float outer,float inner,float y,string tint)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Arc(p,0,y,s*Half,inner,outer,tint,s<0?180:0,180,48);
                if(inner>0) Ground(p,s*(outer+inner)/2f,0,outer-inner,Half*2,tint,y);
            }
            if(inner==0) Ground(p,0,0,outer*2,Half*2,tint,y);
        }

        static void Track(Transform p)
        {
            Capsule(p,Radius,0,.016f,"#D4654D");
            Capsule(p,Radius-.90f,Radius-1.8f,.018f,"#DE6E52");
            Capsule(p,Radius-2.7f,GrassR,.018f,"#E17759");
            Capsule(p,GrassR,0,.022f,"#60B980");
            for(int i=0;i<=4;i++)
            {
                float radius=GrassR+i*.9f;
                Capsule(p,radius,radius-.056f,.034f,White);
            }
            for(int i=0;i<4;i++)
            {
                float x=-(GrassR+.45f+i*.9f);
                var number=Art.Sign(p,(i+1).ToString(),V(x,.047f,1.15f),.50f,White);
                number.transform.localRotation=Quaternion.Euler(90,0,0);
                Line(p,x,-2.24f,.4f,.045f);
                Line(p,x,-2.42f,.065f,.32f);
            }
            Line(p,-10.4f,1.72f,3.6f,.105f);
            for(int i=0;i<10;i++) Ground(p,0,-8.28f+i*1.84f,12.8f,1.84f,(i%2==0)?"#60B980":"#6CC58A",.027f);
            for(int s=-1;s<=1;s+=2)
            {
                Line(p,s*6.4f,0,.082f,18.4f);
                Line(p,0,s*9.2f,12.88f,.082f);
                Line(p,0,s*6.32f,7.32f,.08f);
                Line(p,s*3.62f,7.76f,.08f,2.88f);
                Line(p,s*3.62f,-7.76f,.08f,2.88f);
                Goal(G(p,"球门",0,s*9.2f,s<0?180:0));
            }
            Line(p,0,0,12.8f,.08f);
            Arc(p,0,.044f,0,2.37f,2.45f,White);
            Arc(p,0,.046f,0,0,.14f,White,0,360,12);
        }

        static void Goal(Transform p)
        {
            foreach(int s in new[]{-1,1})
            {
                B(p,2.09f*s,1,0,.12f,2,.12f,White,true);
                B(p,2.09f*s,.75f,1.05f,.074f,1.50f,.075f,Blue);
                Art.Beam(p,V(2.09f*s,1.96f,0),V(2.09f*s,1.49f,1.05f),.08f,Blue);
                Art.Beam(p,V(2.09f*s,.08f,0),V(2.09f*s,.08f,1.05f),.076f,White);
            }
            B(p,0,2,0,4.3f,.12f,.12f,White,true);
            B(p,0,1.49f,1.05f,4.22f,.067f,.071f,Blue);
            for(int i=-7;i<=7;i++)
            {
                B(p,i*.27f,.77f,1.05f,.016f,1.44f,.018f,"#C7DAD4");
                Art.Beam(p,V(i*.27f,1.98f,0),V(i*.27f,1.49f,1.05f),.016f,"#C7DAD4");
            }
            for(int i=0;i<6;i++) B(p,0,.1f+i*.245f,1.04f,4.18f,.018f,.014f,"#C7DAD4");
            Art.Solid(p,V(0,.76f,1.05f),V(4.2f,1.52f,.06f));
        }

        static void Court(Transform p)
        {
            Ground(p,0,0,20,8,"#469497");
            Ground(p,0,0,18,7.15f,"#62B5AC",.017f);
            Line(p,0,0,.072f,7.13f);
            Arc(p,0,.044f,0,1.29f,1.36f,White);
            foreach(int s in new[]{1,-1})
            {
                Line(p,0,s*3.55f,18,.078f);
                Line(p,s*9,0,.078f,7.15f);
                Ground(p,7.15f*s,0,3.62f,2.96f,"#F19B68",.025f);
                Line(p,s*7.15f,1.49f,3.7f,.068f); Line(p,s*7.15f,-1.49f,3.7f,.068f);
                Line(p,s*5.3f,0,.065f,3.03f);
                Arc(p,s*5.3f,.046f,0,1.41f,1.48f,White);
                Arc(p,s*7.65f,.047f,0,3.37f,3.44f,White,s>0?90:-90,180,32);
                var hoop=G(p,"篮架",s*9.32f,0,s*90);
                B(hoop,0,1.57f,0,.21f,3.14f,.26f,Ink,true);
                B(hoop,0,.66f,0,.43f,1.32f,.46f,Blue,true);
                Art.Beam(hoop,V(0,2.1f,0),V(0,3.16f,-1.07f),.12f,Ink);
                B(hoop,0,3.2f,-.54f,.145f,.15f,1.07f,Ink);
                B(hoop,0,3.23f,-1.08f,1.96f,1.27f,.12f,White,true);
                B(hoop,0,3.18f,-1.145f,.94f,.63f,.024f,Coral);
                B(hoop,0,3.18f,-1.161f,.83f,.52f,.021f,White);
                B(hoop,0,2.91f,-1.27f,.23f,.088f,.25f,Coral);
                for(int i=0;i<12;i++)
                {
                    float a=i*Mathf.PI/6, b=(i+1)*Mathf.PI/6;
                    Vector3 rim=V(0,2.93f,-1.63f), u=V(Mathf.Cos(a),0,Mathf.Sin(a)), v=V(Mathf.Cos(b),0,Mathf.Sin(b));
                    Art.Beam(hoop,rim+.305f*u,rim+.305f*v,.049f,Coral);
                    Art.Beam(hoop,rim+.30f*u,rim+.185f*v-Vector3.up*.38f,.019f,White);
                }
            }
        }

        static void Stands(Transform p)
        {
            // Front edge faces west. Warm panels and indigo roof.
            for(int row=0;row<4;row++)
            {
                float h=.42f*(row+1),z=.52f+row*1.02f;
                B(p,0,h*.5f,z,19,h,1.02f,row%2==0?"#D6B596":Sand,true);
                for(int k=-13;k<=13;k++)
                {
                    if(k==0||Mathf.Abs(k)==7) continue;
                    string seat=(k+row)%5==0 ? Yellow : (row%2==0?"#417DAD":"#6BADCF");
                    B(p,k*.68f,h+.097f,z,.57f,.185f,.52f,seat);
                    B(p,k*.68f,h+.35f,z+.224f,.57f,.42f,.094f,seat);
                }
            }
            for(int i=-2;i<=2;i++)
            {
                B(p,i*4.5f,2.55f,4.33f,.2f,5.1f,.22f,Ink,true);
                Art.Beam(p,V(i*4.5f,3,4.33f),V(i*4.5f,4.95f,-.13f),.15f,Ink);
            }
            B(p,0,5.13f,2.13f,19.85f,.2f,5.25f,Ink);
            for(int i=-9;i<=9;i++) B(p,i*1.035f,5.25f,2.13f,.976f,.12f,5.21f,(i%2==0)?Blue:"#66A2A2");
            B(p,0,4.62f,-.55f,18.7f,.86f,.12f,Coral);
            Art.Sign(p,"友 谊 第 一     全 勤 第 二     休 息 第 三",V(0,4.62f,-.625f),.54f,White);
            B(p,0,.23f,-.04f,19,.40f,.11f,Ink);
            for(int i=-9;i<=9;i++) B(p,i,.235f,-.105f,.58f,.13f,.035f,Yellow);
        }

        static void Avenue(Transform p)
        {
            Ground(p,-3.5f,4,7,55,"#DEBFA1");
            foreach(int s in new[]{1,-1})
            {
                Ground(p,-3.5f+s*3.32f,4,.21f,55,White,.023f);
                for(int i=-4;i<=5;i++) Ground(p,-3.5f+s*3.09f,5*i, .06f,3,Yellow,.021f);
            }
            for(int i=-11;i<=15;i++) Ground(p,-3.5f,i*2,6.4f,.025f,"#CBA685",.017f);
            for(int i=-1;i<=2;i++)
            {
                float z=i*11+.3f;
                foreach(int s in new[]{1,-1})
                    Art.Box(p,V(-3.5f+s*.28f,.02f,z),V(.84f,.016f,.15f),White,false,40*s);
                Line(p,-3.5f,z-.43f,.18f,.96f,.028f);
            }
        }

        static void Fence(Transform root,float x,float z,float length,float yaw)
        {
            Transform p=G(root,"围墙",x,z,yaw);
            Art.Solid(p,V(0,1.4f,0),V(length,2.8f,.4f));
            B(p,0,.36f,0,length,.72f,.34f,Sand);
            B(p,0,.78f,0,length,.12f,.4f,White);
            B(p,0,2.46f,0,length,.085f,.08f,Ink);
            B(p,0,1,0,length,.07f,.081f,Ink);
            int sets=Mathf.CeilToInt(length/4);
            for(int i=0;i<=sets*11;i++)
            {
                float a=length*(i/(sets*11f)-.5f);
                if(i%11==0)
                {
                    B(p,a,1.33f,0,.46f,2.66f,.47f,White);
                    B(p,a,2.72f,0,.55f,.13f,.55f,Steel);
                }
                else B(p,a,1.72f,0,.046f,1.82f,.048f,Steel);
            }
        }

        static void Gate(Transform p)
        {
            foreach(int s in new[]{-1,1})
            {
                float a=s*4.8f;
                B(p,a,2.65f,0,1.6f,5.3f,1.7f,White,true);
                B(p,a,.46f,0,1.72f,.92f,1.85f,Ink,true);
                B(p,a,2.47f,-.88f,1.24f,3.06f,.13f,Coral);
                for(int i=0;i<3;i++) B(p,a,1.23f+.17f*i,-.955f,.82f,.067f,.042f,Yellow);
                B(p,a,5.48f,0,1.85f,.34f,1.93f,Ink);
                Art.Ball(p,V(a,6f,0),V(.75f,.75f,.75f),Yellow);
                Art.Sign(p,s<0?"出\n校":"通\n道",V(a,2.73f,-.961f),.67f,White);
            }
            B(p,0,4.64f,0,12.5f,1.44f,1.88f,White,true);
            B(p,0,5.4f,0,13.1f,.24f,2.2f,Ink);
            B(p,0,4.66f,-.97f,7.97f,1.30f,.14f,Ink);
            B(p,0,3.93f,-.3f,13,.13f,1.9f,Yellow);
            Art.Sign(p,"向 阳 大 学",V(.24f,4.68f,-1.053f),1,White);
            Art.Sign(p,"向 阳 大 学",V(0,4.68f,.96f),1,Ink,180);
            Art.Cyl(p,V(-3,4.68f,-1.09f),.31f,.06f,Yellow,20).localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<12;i++)
            {
                float a=i*30*Mathf.Deg2Rad;
                var n=V(Mathf.Cos(a),Mathf.Sin(a),0);
                Art.Beam(p,V(-3,4.68f,-1.1f)+.4f*n,V(-3,4.68f,-1.1f)+.54f*n,.054f,Yellow);
            }
        }

        static void Tree(Transform p,float x,float z,int n,float s=1,bool solid=true)
        {
            var t=G(p,"树",x,z,n*137f);
            t.localScale=Vector3.one*s;
            Art.Cyl(t,V(0,1.5f,0),.19f,3,Wood,7);
            if(solid) Art.Solid(t,V(0,1.45f,0),V(.48f,2.9f,.48f));
            Art.Beam(t,V(0,1.88f,0),V(1.15f,3.57f,0),.18f,Wood);
            bool amber=n%5==0;
            Art.Ball(t,V(0,3.64f,0),V(3.72f,2.43f,3.6f),amber?"#D78442":Leaves);
            Art.Ball(t,V(-.41f,4.75f,-.18f),V(3.2f,2.86f,3.35f),amber?"#F0B54D":"#89BA63");
            Art.Ball(t,V(1.24f,3.94f,.2f),V(2.23f,2,2.47f),amber?Yellow:"#A4CA6B");
        }

        static void Landscaping(Transform p)
        {
            for(int i=0;i<6;i++)
            {
                float z=-21+i*8;
                Tree(p,.83f,z,i,.89f);
                if(i%2==0)
                {
                    Art.Cyl(p,V(.8f,1.72f,z+3),.071f,3.44f,Ink);
                    Art.Solid(p,V(.8f,1.72f,z+3),V(.17f,3.44f,.17f));
                    B(p,.8f,3.49f,z+3,.55f,.25f,.55f,White);
                    B(p,.8f,3.67f,z+3,.68f,.12f,.68f,Ink);
                    B(p,1.25f,2.37f,z+3,.8f,1.44f,.05f,Coral);
                    Art.Sign(p,"向\n阳",V(1.25f,2.37f,z+2.955f),.46f,White);
                }
            }
            for(int i=0;i<9;i++)
            {
                float x=-28+7*i;
                if(x>-10&&x<4)continue;
                Ground(p,x,29,6.99f,5,"#95C881");
                Tree(p,x,29,i+2,1.08f);
                B(p,x,.26f,27,5,.52f,1,Sand,true);
                B(p,x,.64f,27,4.91f,.38f,.87f,Leaves);
                for(int k=-4;k<=4;k++)
                    Art.Ball(p,V(x+k*.52f,.87f,27),V(.31f,.24f,.31f),k%2==0?Yellow:Coral);
            }
            for(int i=0;i<5;i++) Tree(p,29.5f,i<2?-20+i*6:13+(i-2)*5,2+i);
        }

        static void Beyond(Transform p)
        {
            Ground(p,0,41,145,10,"#647A88",.015f);
            for(int i=-14;i<=14;i++) Ground(p,i*5,41,2.74f,.16f,Yellow,.023f);
            for(int i=0;i<10;i++) Line(p,-3,36.5f+i,6,.6f);
            for(int i=0;i<4;i++)
            {
                var side=G(p,"校外",0,0,i*90);
                for(int j=-4;j<=4;j++)
                {
                    float x=j*14, height=7+(j*31+i*17+200)%15;
                    if(i==0 && j==0)continue;
                    float z=52+(i+j)%3*2;
                    B(side,x,height/2,z,12,height,9,j%2==0?"#C6C0B9":"#CCD6D4");
                    B(side,x,height+.85f,z,7,1.7f,6,"#A7B9B6");
                    for(float y=2;y<height-1;y+=2.8f)
                    {
                        B(side,x,y,z-4.54f,10.91f,1.35f,.13f,"#7B9BAB");
                        B(side,x,y-.71f,z-4.65f,11.2f,.18f,.6f,White);
                    }
                    for(int k=-1;k<=1;k++) B(side,x+k*3.25f,height/2,z-4.64f,.31f,height,.13f,"#DDD9CD");
                    Tree(side,x+1, i==0?48:36,j+i,1.57f,false);
                }
                for(int j=-2;j<=2;j++)
                {
                    float x=j*33;
                    Art.Ball(side,V(x,0,85),V(60,26+(j+i)%4*5,33),"#8DB2A9");
                    if(j%2!=0)continue;
                    Vector3 c=V(x*.6f,20+(i+j+3)%5*4,57);
                    Art.Ball(side,c,V(27,3,11),"#F6EBDD");
                    Art.Ball(side,c+V(1,1.2f,0),V(12,5.8f,8),"#FFF7E7");
                }
            }
        }
    }
}
