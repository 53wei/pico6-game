using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunEscape
{
    // Centimetres in the sculpting code. All generated meshes and transforms are in metres.
    // Each rigid part is one mesh, with a single swatch atlas shared by all characters.
    public sealed class CampusCast : MonoBehaviour
    {
        const int Ink=0x201e32, Eye=0x171526, Cream=0xfff4dc, Snow=0xfffdf7, Honey=0xffbc37,
            Tangerine=0xf68128, Rust=0xb94c22, Pink=0xff9990, Coral=0xe83b45, Wine=0x721e31,
            Cobalt=0x3058aa, Navy=0x25395f, Denim=0x3c5773, Aqua=0x79d6df, Sky=0x64acf8,
            Mint=0xa6ecbd, Pine=0x19545c, Jade=0x22a384, Leaf=0x78bb43, Lilac=0xb5a6dc;
        static readonly int[] Jackets={Navy,Cobalt,Coral,Honey,Jade,Denim,Cobalt};
        static readonly int[] Skin={Tangerine,0x9b9dc0,Cream,0xf6811e,Pine,0x9cacc1,0xFBC48D};
        static readonly int[] Pants={Ink,Navy,Ink,0x853b35,0x2b545d,Navy,Navy};
        static readonly int[] Soles={Ink,Cobalt,Coral,0x814f40,0x27454b,Ink,Cobalt};
        static readonly Mesh[,] Parts=new Mesh[7,7];
        static readonly Dictionary<int,Vector2> Swatches=new Dictionary<int,Vector2>();
        static Texture2D atlas;
        static Material shared;
        Transform body, head, eyes;
        readonly Transform[] arm=new Transform[2], leg=new Transform[2];
        float phase, stride;
        int kind;

        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);

        static void InitAtlas()
        {
            if (shared && atlas) return;
            atlas=new Texture2D(16,16,TextureFormat.RGBA32,false,false) {
                name="Sunshine | Campus cast", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            shared=new Material(Shader.Find("Universal Render Pipeline/Lit")) {name="Sunshine | Painted vinyl", enableInstancing=true};
            shared.SetTexture("_BaseMap",atlas);
            shared.SetColor("_BaseColor",Color.white);
            shared.SetFloat("_Smoothness",.16f);
            shared.SetFloat("_Metallic",0);
            foreach (var entry in Swatches) Put(entry.Key, entry.Value);
            atlas.Apply(false,false);
        }

        static void Put(int color,Vector2 uv)
        {
            atlas.SetPixel((int)(uv.x*16),(int)(uv.y*16),new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255));
        }

        static Vector2 Swatch(int c)
        {
            if (!Swatches.TryGetValue(c,out Vector2 uv))
            {
                int q=Swatches.Count;
                uv=new Vector2((q%16+.5f)/16,(q/16+.5f)/16);
                Swatches.Add(c,uv);
                Put(c,uv);
            }
            return uv;
        }

        public static CampusCast Create(int type,Transform parent)
        {
            InitAtlas();
            var go=new GameObject("CampusCast_"+type);
            go.transform.SetParent(parent,false);
            var npc=go.AddComponent<CampusCast>();
            npc.kind=Mathf.Clamp(type,0,6);
            npc.phase=Mathf.Repeat(go.GetInstanceID()*.217f,6.28f);
            npc.Build();
            npc.Pose(0,0,0,0);
            return npc;
        }

        Transform Segment(string label,Transform parent,int slot,Vector3 offset,Action<Clay> form)
        {
            var go=new GameObject(label);
            go.transform.SetParent(parent,false);
            go.transform.localPosition=offset*.01f;
            var mesh=Parts[kind,slot];
            if (!mesh)
            {
                var b=new Clay(); form(b);
                mesh=b.Finish("School_"+kind+"_"+label);
                Parts[kind,slot]=mesh;
            }
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=shared;
            return go.transform;
        }

        void Build()
        {
            int before=Swatches.Count;
            body=Segment("Uniform",transform,0,V(0,34,0),Torso);
            head=Segment("Mascot",body,1,V(0,56,0),Face);
            eyes=Segment("Eyes",head,2,V(0,34,0),Eyes);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                arm[i]=Segment("Sleeve_"+i,body,3+i,V(28*side,40,0),b=>Sleeve(b,side));
                leg[i]=Segment("Shoe_"+i,body,5+i,V(13*side,0,0),b=>Shoe(b,side));
            }
            if(Swatches.Count!=before) atlas.Apply(false,false);
        }

        public void Pose(float walk,float action,float hit,float t)
        {
            walk=Mathf.Clamp01(walk); hit=Mathf.Clamp01(hit); action=Mathf.Clamp01(action);
            float idle=t*(2.9f+kind*.12f)+phase;
            stride+=Time.deltaTime*(5f+walk*5f);
            float step=Mathf.Sin(stride)*walk;
            float up=Mathf.Abs(step);
            float jump=Mathf.Sin(hit*2.9f);
            body.localPosition=V(.024f*step,.34f+.035f*up+.135f*jump,.055f*action-.075f*jump);
            body.localRotation=Quaternion.Euler(7*walk+10*action-26*jump,6*step+12*action,-4*step+9*jump);
            float nod=Mathf.Sin(idle);
            head.localRotation=Quaternion.Euler(-3f+nod*2.6f-16*hit+5*action,5*Mathf.Sin(idle*.54f)-8*step,
                2*nod+(kind==1 ? -6:0)+hit*12*Mathf.Sin(35*t));
            float blink=Mathf.Abs(Mathf.Repeat(t+phase,3.6f)-1.8f);
            eyes.localScale=V(1,Mathf.Lerp(.085f,1,Mathf.Clamp01(blink*14)),1);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                float swing=side*step;
                float wave=(i==0 ? 116:45)*action;
                arm[i].localRotation=Quaternion.Euler(27*swing-wave-92*jump,side*7*action,
                    side*(7+2*nod+14*action+47*jump));
                leg[i].localRotation=Quaternion.Euler(-swing*29+side*jump*21,side*6,side*jump*12);
                leg[i].localPosition=V(.13f*side,Mathf.Max(0,-Mathf.Cos(stride)*side)*.045f*walk,0);
            }
        }

        public void PoseForPicture(int pose,float time)
        {
            Pose(0,pose==0?.96f:0,0,time);
            if(pose==1){
                head.localRotation=Quaternion.Euler(-7,4,16);
                body.localRotation=Quaternion.Euler(0,-6,10);
                arm[0].localRotation=Quaternion.Euler(-12,0,-60);
                arm[1].localRotation=Quaternion.Euler(-15,0,66);
            }
            if(pose==3){
                body.localRotation=Quaternion.Euler(9,-7,-17);
                head.localRotation=Quaternion.Euler(-12,6,10);
                for(int i=0;i<2;i++){
                    arm[i].localRotation=Quaternion.Euler(-7,0,(i*2-1)*96);
                    leg[i].localRotation=Quaternion.Euler(i==0?-43:0,0,i==0?-31:8);
                }
            }
            if(pose==2){
                head.localRotation=Quaternion.Euler(-8,0,-6);
                for(int i=0;i<2;i++){
                    int side=i*2-1;
                    arm[i].localRotation=Quaternion.Euler(-15,0,side*141);
                    leg[i].localRotation=Quaternion.Euler(12,0,side*21);
                }
            }
        }

        // Horizontal superellipse rings produce chisel cuts, domes, bevels and sewn seams.
        sealed class Clay
        {
            readonly List<Vector3> pos=new List<Vector3>();
            readonly List<Vector2> tex=new List<Vector2>();
            Vector2 uv;
            void Tri(Vector3 a,Vector3 b,Vector3 c)
            {
                pos.Add(a*.01f);pos.Add(b*.01f);pos.Add(c*.01f);
                tex.Add(uv);tex.Add(uv);tex.Add(uv);
            }
            static float Root(float x,float round) => Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),round);
            // 'profile' is (height relative to centre, X radius, Z radius) from bottom to top.
            public void Rings(int color,Vector3 center,float round,int sides,params Vector3[] profile)
            {
                uv=Swatch(color);
                Vector3 Point(int i,int row)
                {
                    var r=profile[row];
                    float a=i*2f*Mathf.PI/sides;
                    return center+V(r.y*Root(Mathf.Cos(a),round),r.x,r.z*Root(Mathf.Sin(a),round));
                }
                for(int i=0;i<sides;i++)
                {
                    int next=(i+1)%sides;
                    int top=profile.Length-1;
                    Tri(center+Vector3.up*profile[0].x,Point(i,0),Point(next,0));
                    for(int j=0;j<top;j++)
                    {
                        var a=Point(i,j);var b=Point(i,j+1);var c=Point(next,j+1);var d=Point(next,j);
                        Tri(a,b,c);Tri(a,c,d);
                    }
                    Tri(center+Vector3.up*profile[top].x,Point(next,top),Point(i,top));
                }
            }
            public void Puff(int c,float x,float y,float z,float w,float h,float d,int n=10,float round=1f)
            {
                Rings(c,V(x,y,z),round,n,V(-h,w*.42f,d*.42f),V(-h*.59f,w*.86f,d*.86f),V(0,w,d),
                    V(h*.59f,w*.86f,d*.86f),V(h,w*.42f,d*.42f));
            }
            public void Block(int c,float x,float y,float z,float w,float h,float d)
            {
                Rings(c,V(x,y,z),.25f,8,V(-h,w*.88f,d*.9f),V(-h*.76f,w,d),
                    V(h*.76f,w,d),V(h,w*.88f,d*.9f));
            }
            public void Rod(int c,Vector3 start,Vector3 end,float r,float tip=-1,int count=7)
            {
                uv=Swatch(c);
                var n=(end-start).normalized;
                var u=Vector3.Cross(n,Mathf.Abs(n.z)<.95f ? Vector3.forward:Vector3.up).normalized;
                var v=Vector3.Cross(u,n);
                Vector3 Rad(int k) => u*Mathf.Cos(k*2*Mathf.PI/count)+v*Mathf.Sin(k*2*Mathf.PI/count);
                if(tip<0) tip=r;
                for(int i=0;i<count;i++)
                {
                    var a=Rad(i);var b=Rad((i+1)%count);
                    Tri(start,start+a*r,start+b*r); Tri(end,end+b*tip,end+a*tip);
                    Tri(start+a*r,end+a*tip,end+b*tip); Tri(start+a*r,end+b*tip,start+b*r);
                }
            }
            public void Line(int c,float r,params Vector3[] nodes)
            {
                for(int i=1;i<nodes.Length;i++)Rod(c,nodes[i-1],nodes[i],r,r,6);
            }
            public void Disc(int c,float x,float y,float z,float r,float depth=1,int count=10)
            {
                Rod(c,V(x,y,z-depth),V(x,y,z),r,r,count);
            }
            public Mesh Finish(string name)
            {
                var m=new Mesh(){name=name};
                var ids=new int[pos.Count];
                for(int i=0;i<ids.Length;i++) ids[i]=i;
                m.SetVertices(pos);m.SetUVs(0,tex);m.SetTriangles(ids,0);
                m.RecalculateNormals();m.RecalculateBounds();
                return m;
            }
        }

        void Shoe(Clay b,int s)
        {
            b.Rod(Pants[kind],V(0,-23,0),V(0,5,0),8.9f,10);
            b.Rod(kind==2?Cream:Pants[kind],V(0,-25,0),V(0,-13,0),8.9f,9.7f);
            if (kind==2) b.Rod(Coral,V(0,-18,0),V(0,-16,0),9.5f);
            b.Block(Cream,0,-31.8f,3,10,2.2f,14);
            b.Puff(Soles[kind],0,-26.5f,3,10,6,13.7f,10,.67f);
            b.Block(kind==0?0x775849:Snow,0,-22,8,5,1.5f,3);
        }

        void Sleeve(Clay b,int s)
        {
            int coat=kind==0||kind==2?Cream:Jackets[kind];
            b.Puff(coat,0,-5,0,10,10,11,8);
            b.Rod(coat,V(0,-31,1),V(0,-4,0),8.5f,10);
            b.Rod(kind==0?Denim:Snow,V(0,-34,2),V(0,-28,1),8.8f,9.2f);
            b.Puff(Skin[kind],0,-39,3,8.5f,8.9f,9.5f,8);
            b.Puff(kind==0?Cream:Skin[kind],-4*s,-37,10,4.7f,4.5f,4,7);
            if(kind==0 || kind==5)
            {
                b.Rod(Coral,V(0,-19,.5f),V(0,-9,0),10.3f,11);
                b.Disc(Honey,0,-14,11.3f,3,1);
            }
            if(kind==1||kind==2)
                b.Line(kind==2?Coral:Snow,1.8f,V(9*s,-4,2),V(8*s,-26,3));
            if(kind==3 && s==1)
            {
                b.Block(Cobalt,0,-37,15,11,14,2);
                b.Block(Cream,0,-37,17,10,13,1.2f);
                b.Block(Ink,0,-25,18.3f,5,2,1);
                for(int i=0;i<3;i++) b.Block(Denim,0,-31-i*5,18.6f,6,.5f,.6f);
            }
        }

        void Torso(Clay b)
        {
            int jacket=Jackets[kind];
            b.Rings(jacket,V(0,0,0),.74f,12,V(-5,21,13),V(-1,26,17),V(33,27,16),
                V(43,29,15),V(49,21,14),V(52,12,10));
            b.Rings(Pants[kind],V(0,0,0),.74f,12,V(-6,22,14),V(-3,26,17),V(2,26,17));
            b.Rod(Skin[kind],V(0,46,0),V(0,64,0),14,12);
            if(kind==0||kind==5)
            {
                for(int s=-1;s<2;s+=2) b.Rod(Cream,V(s*13,48,12),V(0,31,17),6,.8f,4);
                b.Rod(kind==0?Coral:Navy,V(0,18,19),V(0,38,18),5,1.8f,4);
                b.Rod(kind==0?Coral:Navy,V(0,13,18),V(0,18,19),.4f,5,4);
                b.Block(Snow,15,27,15.8f,6,4,.8f);
                b.Block(Sky,17,27,16.7f,2,2,.6f);
                b.Block(Honey,0,-1,17,5,3,1);
            }
            if(kind==1 || kind==3 || kind==6)
            {
                b.Line(Cream,1.3f,V(0,2,17.2f),V(0,44,16));
                for(int s=-1;s<2;s+=2)b.Line(Cream,2.5f,V(0,23,16),V(23*s,37,11));
                b.Block(kind==3?Coral:Aqua,13,21,16,6,4,1);
                b.Block(Cream,13,21,17.3f,4,1,.7f);
                b.Block(kind==1?Navy:Rust,0,27,-18,24,22,9);
                for(int s=-1;s<2;s+=2)b.Line(Navy,3,V(18*s,18,-19),V(18*s,49,0),V(18*s,39,14),V(17*s,1,11));
            }
            if(kind==2)
            {
                b.Line(Cream,2,V(-13,47,12),V(0,37,16),V(13,47,12));
                b.Line(Cream,2.3f,V(-11,30,16.3f),V(-6,32,17),V(-6,12,18));
                b.Line(Cream,2.3f,V(4,12,18),V(4,32,17),V(14,32,16),V(14,12,17),V(4,12,18));
                b.Line(Cream,2,V(4,22,18),V(14,22,17));
            }
            if(kind==4)
            {
                b.Block(Pine,0,18,16,18,13,3);
                b.Block(Mint,0,24,19,16,2,1);
                for(int s=-1;s<2;s+=2)b.Line(Pine,4,V(17*s,49,7),V(13*s,30,16));
                b.Rod(Honey,V(9,12,19),V(13,25,20),2,2);
                b.Block(Ink,13,24,20,5,2,2);
            }
        }

        void Eyes(Clay b)
        {
            float depth=kind==0?31:kind==1?33.5f:kind==2?30:kind==3?33:kind==4?29:29;
            float x=kind==1?14:kind==4?15:13;
            for(int s=-1;s<2;s+=2)
            {
                float side=x*s;
                if(kind==1 || kind==5) b.Disc(Snow,side,0,depth-1,kind==1?10:8,7);
                float dx=side + (kind==1 ? (s==1?-2f:1f) : 0f);
                b.Puff(Eye,dx,0,depth,kind==1?4.1f:4.7f,kind==4?5.4f:6.4f,2.35f,8);
                b.Disc(Snow,dx+1.25f,2,depth+2.6f,1.55f,1,7);
            }
        }

        void Face(Clay b)
        {
            switch(kind)
            {
                case 0: Cat(b);break;
                case 1: Pigeon(b);break;
                case 2: Cow(b);break;
                case 3: Orange(b);break;
                case 4: Pack(b);break;
                case 5: Goose(b);break;
                case 6: Graduate(b);break;
            }
        }

        static void Graduate(Clay b)
        {
            // A folded paper mask, mortarboard and tassel. All three time copies share this face.
            b.Rings(0xFFDA9D,V(0,0,0),.30f,16,V(1,29,24),V(5,34,29),
                V(52,34,29),V(57,30,24));
            for(int s=-1;s<=1;s+=2){
                b.Block(Pink,s*22,23,28,9,3.8f,1.5f);
                b.Line(Rust,1.35f,V(s*9,45,29),V(s*18,46,28));
            }
            b.Line(Wine,1.65f,V(-7,23,29.4f),V(-3,19,29.6f),V(3,19,29.6f),V(7,23,29.4f));
            b.Rod(Navy,V(0,53,0),V(0,65,0),33,30,12);
            b.Rod(Ink,V(0,64,0),V(0,68,0),54,54,4);
            b.Line(Honey,1.6f,V(0,69,0),V(38,69,13),V(38,47,13));
            b.Rod(Honey,V(38,48,13),V(38,35,13),2,4,8);
            b.Puff(Coral,38,48,13,3,3,3);
        }

        static void Cat(Clay b)
        {
            b.Puff(Tangerine,0,30,0,40,32,30,16,.79f);
            b.Puff(Cream,0,20,5,37,20,26,14,.72f);
            for(int s=-1;s<2;s+=2)
            {
                b.Rod(Tangerine,V(25*s,47,1),V(35*s,70,0),15,1.5f,6);
                b.Rod(Pink,V(26*s,49,10),V(34*s,65,4),8,.5f,5);
                for(int j=0;j<3;j++)
                {
                    b.Rod(j==0?Tangerine:Cream,V(28*s,33-7*j,5),V((47-j*2)*s,38-11*j,4),8,.8f,5);
                    b.Line(Rust,.85f,V(26*s,22-j*3,26),V(43*s,26-j*7,23));
                }
                b.Block(Pink,24*s,21,25,5,1.8f,1.6f);
                // Thick acetate glasses.
                float x=14*s;
                b.Line(Ink,1.85f,V(x-11,42,33),V(x+11,42,33),V(x+10,28,33),V(x+7,25,33),
                    V(x-7,25,33),V(x-10,28,33),V(x-11,42,33));
                b.Line(Ink,1.8f,V(s*24,40,33),V(37*s,40,12),V(s*37,34,0));
                b.Rod(Rust,V(s*6,43,29),V(s*22,50,22),2.1f,3.6f);
                b.Rod(Cream,V(s*4.3f,18,33.6f),V(s*4.3f,13,34),2,.2f,5);
            }
            b.Line(Ink,1.8f,V(-4,36,33),V(4,36,33));
            for(int i=-1;i<=1;i++) b.Rod(Rust,V(i*9,59,18),V(i*8,46+Math.Abs(i)*2,27),3.3f,.8f);
            b.Rod(Wine,V(-.1f,24,32),V(0,28,32),1,4,5);
            b.Puff(Wine,0,15,30,8.5f,6,3.4f,10);
            b.Puff(Coral,0,12,32,5,2.7f,1.8f);
        }

        static void Pigeon(Clay b)
        {
            b.Puff(0x9b9dc0,0,29,-1,33,34,31,14);
            b.Puff(Aqua,0,7,1,24,12,22,12);
            b.Puff(0xdadcee,0,20,6,30,21,25,14);
            b.Line(Ink,3,V(-33,32,0),V(-30,55,0),V(-20,65,0),V(0,68,0),V(20,65,0),V(30,55,0),V(33,32,0));
            for(int s=-1;s<2;s+=2)
            {
                b.Rod(Navy,V(28*s,30,0),V(39*s,30,0),14,13,10);
                b.Rod(Honey,V(38*s,30,0),V(41*s,30,0),9,8,10);
                b.Rod(Lilac,V(1,53,11),V(14*s,67+s*4,11),5,.8f);
                b.Puff(Pink,20*s,21,24,5,2,2);
            }
            b.Puff(Tangerine,0,13,30,9,3.8f,13);
            b.Puff(Wine,0,17,30,9,2.3f,13);
            b.Puff(Honey,0,20,31,10,4.5f,14);
            b.Line(Ink,1.2f,V(-35,24,0),V(-34,12,20),V(-17,11,36));
            b.Puff(Ink,-16,11,36,5,4,4);
            b.Disc(Coral,-16,11,40,2);
        }

        static void Cow(Clay b)
        {
            b.Puff(Cream,0,32,0,35,33,29,14,.69f);
            b.Puff(Ink,16,36,16,16,17,13,12,.78f);
            b.Puff(Ink,-21,47,-9,15,14,15);
            b.Puff(Pink,0,14,21,26,13.5f,16,14,.75f);
            b.Puff(0xf58480,0,11,23,24,8,14.6f,14);
            for(int s=-1;s<=1;s+=2)
            {
                b.Rod(Ink,V(s*28,39,1),V(s*47,33,0),9,7,7);
                b.Puff(Pink,41*s,36,7,8,3.6f,2.3f);
                b.Rod(Honey,V(21*s,51,0),V(30*s,61,0),8,6);
                b.Rod(Honey,V(30*s,60,0),V(32*s,72,0),6,.7f);
                b.Puff(Wine,9*s,17,36,3.6f,3.2f,2);
                b.Line(Ink,2.2f,V(7*s,41,30),V(20*s,45,28));
            }
            b.Rings(Coral,V(0,0,0),.7f,14,V(47,34,27),V(54,32,25));
            b.Rings(Cream,V(0,0,0),.7f,14,V(50,34.5f,27.5f),V(52,34,27));
            b.Line(Wine,1.1f,V(-8,8,37),V(4,7,38),V(9,10,37));
        }

        static void Orange(Clay b)
        {
            b.Puff(0xe96b14,0,30,0,38,32,32,16,.91f);
            b.Puff(0xff9326,0,33,1,37.5f,32,32,14,.89f);
            b.Puff(0xf78522,0,61,0,13,7,13);
            b.Rod(0x643f35,V(0,58,0),V(3,74,-1),4,2);
            b.Rod(Leaf,V(1,67,0),V(-14,71,1),3,7,5);
            b.Rod(Leaf,V(-14,71,1),V(-30,68,0),7,.6f,5);
            b.Rod(0x3f883e,V(0,69,1),V(20,74,0),6,.4f,5);
            b.Line(Ink,2.8f,V(-23,49,23),V(-12,46,31),V(-7,42,32));
            b.Line(Ink,2.8f,V(7,47,31),V(14,51,29),V(21,49,25));
            b.Line(Wine,1.3f,V(-7,17,31),V(1,16,31),V(10,21,31));
            for(int s=-1;s<2;s+=2)
            {
                b.Puff(0xff6753,22*s,23,25,6,3,2);
                b.Disc(Rust,18*s,23,28.5f,1,1,6);
                b.Disc(Rust,23*s,24,27.5f,.8f,1,6);
                b.Disc(Rust,21*s,21,27.5f,.9f,1,6);
            }
        }

        static void Pack(Clay b)
        {
            b.Block(Pine,0,31,-4,38,32,25);
            b.Block(Jade,0,31,2,37,31,22);
            b.Block(0x197676,0,11,22,32,12,8);
            b.Block(0x30b691,0,40,22,36,19,6);
            b.Line(Pine,4,V(-13,58,-5),V(-11,72,-5),V(11,72,-5),V(13,58,-5));
            b.Block(Ink,0,14,30,27,1.6f,1);
            for(int i=-6;i<=6;i++)b.Block(Cream,i*4,14,31,1.2f,1,.5f);
            b.Block(Honey,-15,11,32,2,4,1);
            b.Block(0xffcf62,0,51,28,13,5,1);
            b.Block(Pine,0,51,29.5f,9,1,1);
            for(int s=-1;s<2;s+=2)
            {
                b.Block(Pine,36*s,17,0,6,12,12);
                b.Block(Ink,16*s,39,31,8,1.6f,1.5f);
                b.Line(Mint,1.4f,V(29*s,20,27),V(29*s,49,27));
            }
            b.Rod(Tangerine,V(38,17,0),V(44,46,1),4,4);
            b.Rod(Cream,V(44,46,1),V(45,51,1),4,1);
            b.Rod(Ink,V(45,51,1),V(45.5f,53,1),1,.2f);
        }

        static void Goose(Clay b)
        {
            b.Rod(0xa2acbb,V(0,0,0),V(0,29,0),13,21);
            b.Puff(0x9cacc1,0,31,0,32,26,28,14,.83f);
            b.Puff(0xd3dcea,0,23,8,30,18,19,12);
            b.Puff(0xea6f1e,0,10,34,16,4,16,12,.66f);
            b.Puff(Wine,0,13,34,16.3f,1.8f,17);
            b.Puff(Honey,0,17,34,18.2f,5.3f,18,12,.71f);
            for(int s=-1;s<2;s+=2)
            {
                b.Line(Ink,2.3f,V(5*s,38,32),V(22*s,44,24));
                b.Puff(0xb95b21,s*6,22,35,2,1,3);
                b.Rod(0x8496b0,V(s*25,28,4),V(36*s,24,-1),7,.7f,5);
            }
            b.Rings(Navy,V(0,0,-3),.9f,14,V(44,31,28),V(57,38,32),V(64,36,31),V(67,30,29));
            b.Rings(Cobalt,V(0,0,-3),.9f,14,V(45,32,29),V(52,36,31));
            b.Puff(Ink,0,45,23,30,2.1f,17,14,.7f);
            b.Disc(Honey,0,55,31,8.5f,5,6);
            b.Disc(Cobalt,0,55,32,5.7f,1.5f,6);
            b.Disc(Snow,0,55,33,3.2f,1.5f,4);
        }
    }
}
