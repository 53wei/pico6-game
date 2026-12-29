using UnityEngine;
using static SunEscape.Art;

namespace SunEscape
{
    public static class PhotoStage
    {
        public static readonly Vector3 Start = V(14,.08f,-4.35f);
        public static readonly Vector3[] Spots = {V(10.6f,.05f,4.45f),V(17.4f,.05f,4.45f),V(14,.05f,4.1f)};
        public static readonly Vector3[] Mail = {V(9.05f,1.18f,1.87f),V(18.95f,1.18f,1.87f),V(14,1.18f,-6.16f)};
        public static readonly string[] Dye = {"248BE8","F06645","FFBE2D"};
        const string Navy="183B56",White="FFF3CF",Red="E84930",Gold="FFBD28",Teal="188C89";

        public static void Build(Transform root)
        {
            var rig=Group(root,"毕业典礼",V(14,0,6.15f));
            Box(rig,V(0,.355f,0),V(6.24f,.67f,1.53f),Navy,true);
            Box(rig,V(0,.705f,0),V(6.3f,.07f,1.58f),"DE9257");
            Box(rig,V(0,.57f,-.78f),V(6.26f,.079f,.052f),Gold);
            Sign(rig,"自 由 活 动",V(-1.92f,.30f,-.80f),.23f,White);
            Sign(rig,"必 须 参 加",V(1.92f,.30f,-.80f),.23f,White);
            Box(rig,V(0,1.6f,1.15f),V(9.9f,3.12f,.26f),"62A4A7",true);
            for(int i=-9;i<=9;i++)
                Box(rig,V(i*.51f,1.6f,1),V(.48f,3.12f,.071f),i%2==0?"559895":"4D928F");
            Box(rig,V(0,3.78f,.96f),V(10.52f,1.18f,.25f),Navy);
            Box(rig,V(0,3.77f,.79f),V(10.38f,1.02f,.13f),Red);
            Box(rig,V(0,4.36f,1),V(10.93f,.105f,.59f),Gold);
            Sign(rig,"向 阳 大 学     •     毕 业 留 念",V(0,3.79f,.69f),.56f,White);
            for(int s=-1;s<=1;s+=2){
                float x=s*4.99f;
                Box(rig,V(x,1.62f,.85f),V(.28f,3.2f,.33f),Navy);
                Box(rig,V(x,1.6f,.61f),V(.68f,3.08f,.15f),Gold);
                Sign(rig,s<0?"准\n时\n到\n场":"自\n愿\n毕\n业",V(x,1.61f,.51f),.433f,Navy);
                Box(rig,V(x,.22f,.76f),V(.89f,.4f,.83f),Navy,true);
                Ball(rig,V(s*4.44f,3.78f,.65f),V(.53f,.53f,.102f),Gold);
                for(int j=0;j<8;j++){
                    float a=Mathf.PI*j/4;
                    Vector3 d=V(Mathf.Cos(a),Mathf.Sin(a),0), c=V(s*4.44f,3.78f,.64f);
                    Beam(rig,c+d*.312f,c+d*.41f,.043f,White);
                }
                for(int j=0;j<5;j++){
                    Vector3 c=V(s*(5.85f+.44f*(j%3)),1.36f+j*.46f,.35f-.16f*(j%2));
                    Beam(rig,V(s*5.75f,.18f,.43f),c,.018f,White);
                    Ball(rig,c,V(.72f,.89f,.72f),j==3?Teal:Dye[j%3]);
                    Ball(rig,c+V(-.13f,.19f,-.286f),V(.115f,.16f,.09f),White);
                }
            }
            for(int i=-7;i<=7;i++){
                float h=3.09f-.19f*Mathf.Cos(i*.43f);
                var tile=Box(rig,V(.563f*i,h,.69f),V(.19f,.19f,.045f),i%2==0?Gold:White);
                tile.localRotation=Quaternion.Euler(0,0,45);
            }
            for(int i=0;i<3;i++){
                var spot=Group(root,"站位 "+(i+1),Spots[i]);
                Cyl(spot,V(0,.012f,0),1.09f,.024f,Navy,32);
                Cyl(spot,V(0,.031f,0),1.03f,.019f,White,32);
                Cyl(spot,V(0,.047f,0),.961f,.019f,Dye[i],32);
                for(int s=-1;s<=1;s+=2){
                    Box(spot,V(s*.148f,.061f,0),V(.17f,.016f,.28f),White,false,9*s);
                    Cyl(spot,V(s*.168f,.062f,.14f),.084f,.015f,White,10);
                }
                for(int j=1;j<=7;j++){
                    Vector3 p=Vector3.Lerp(Start,Spots[i],j/9f);
                    Cyl(root,V(p.x,.06f,p.z),.093f,.02f,Dye[i],9);
                }
            }
            Tripod(Group(root,"定时相机",V(14,0,-7.25f)));
            Art.Batch(root);
        }

        static void Tripod(Transform p)
        {
            for(int i=0;i<3;i++){
                float a=2*i*Mathf.PI/3;
                Beam(p,V(.65f*Mathf.Sin(a),.04f,.65f*Mathf.Cos(a)),V(0,1.38f,0),.078f,Navy);
            }
            Box(p,V(0,1.63f,0),V(.99f,.58f,.38f),Red);
            Box(p,V(0,1.91f,0),V(1.01f,.16f,.41f),White);
            Box(p,V(.30f,2.03f,0),V(.21f,.11f,.19f),Gold);
            var lens=Group(p,"镜头",V(0,1.64f,.28f));
            lens.localRotation=Quaternion.Euler(90,0,0);
            Cyl(lens,Vector3.zero,.269f,.25f,Navy);
            Cyl(lens,V(0,.13f,0),.205f,.026f,"81CFDB");
            Cyl(lens,V(0,.151f,0),.137f,.02f,"13354B");
            Solid(p,V(0,1,0),V(1,2,.64f));
        }

        public static Transform Plane(Transform root,int i)
        {
            var p=Group(root,"折纸信 "+i,Mail[i],i==0?-32:i==1?32:160);
            // Triangular folded panels with closed edges and different paper faces.
            for(int s=-1;s<=1;s+=2){
                var fold=Group(p,"纸翼",Vector3.zero);
                fold.localRotation=Quaternion.Euler(-9,0,s*14);
                for(int j=0;j<2;j++){
                    var tip=V(0,0,-.68f);
                    var tail=V(0,0,.41f);
                    var edge=j==0?V(s*.60f,0,.59f):V(s*.072f,-.26f,.29f);
                    var part=Box(fold,Vector3.zero,Vector3.one,j==0?Dye[i]:White);
                    var m=new Mesh();
                    Vector3 a=tip,b=edge,c=tail;
                    Vector3 d=Vector3.Cross(b-a,c-a).normalized*.018f;
                    m.vertices=new[]{a,b,c,a+d,b+d,c+d};
                    m.triangles=new[]{0,2,1,3,4,5,0,1,4,0,4,3,1,2,5,1,5,4,2,0,3,2,3,5};
                    m.RecalculateNormals();m.RecalculateBounds();
                    part.GetComponent<MeshFilter>().sharedMesh=m;
                }
                Beam(fold,V(0,.02f,-.68f),V(s*.60f,.02f,.59f),.027f,White);
            }
            Art.Batch(p);
            return p;
        }
    }
}
