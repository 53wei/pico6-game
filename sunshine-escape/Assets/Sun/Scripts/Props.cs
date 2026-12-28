using UnityEngine;
using static SunEscape.Art;

namespace SunEscape
{
    public static class Props
    {
        const string Dark="#243B4C", Gold="#F3B840", Red="#CB342F", Paper="#FFF1CC", Green="#36B580";
        static void B(Transform t,float x,float y,float z,float w,float h,float d,string c)
            => Box(t,V(x,y,z),V(w,h,d),c);
        static void Disk(Transform t,float z,float r,float d,string c) =>
            Cyl(t,V(0,0,z),r,d,c,16).localRotation=Quaternion.Euler(90,0,0);
        static void Top(Transform t,string s,float x,float y,float z,float size,string c) =>
            Sign(t,s,V(x,y,z),size,c).transform.localRotation=Quaternion.Euler(90,0,0);

        public static Transform Item(int id,Transform parent)
        {
            var t=Group(parent,"Prop "+id,Vector3.zero);
            switch(id)
            {
                case 0:
                    B(t,0,0,0,.292f,.066f,.385f,Paper);
                    B(t,-.145f,0,0,.027f,.084f,.4f,Red);
                    foreach(int s in new[]{1,-1})
                    {
                        B(t,0,s*.039f,0,.31f,.012f,.4f,Red);
                        B(t,.008f,.046f,.18f*s,.254f,.003f,.006f,Gold);
                        B(t,.008f+s*.124f,.046f,0,.006f,.003f,.362f,Gold);
                    }
                    Top(t,"高 数",.006f,.051f,.075f,.074f,Paper);
                    Top(t,"必 修",.006f,.051f,-.108f,.032f,Gold);
                    break;
                case 1:
                    Ball(t,Vector3.zero,Vector3.one*.35f,"#F57A2E");
                    for(int i=0;i<3;i++)
                        Cyl(t,Vector3.zero,.1765f,.009f,Dark,20).localRotation=Quaternion.Euler(i==1?90:0,0,i==2?90:0);
                    break;
                case 2:
                    Disk(t,.116f,.076f,.196f,Green); Disk(t,.207f,.063f,.03f,Dark);
                    Disk(t,.037f,.086f,.04f,Gold);
                    for(int i=0;i<6;i++) Disk(t,.005f-i*.032f,.087f+i*.011f,.034f,Green);
                    Disk(t,-.18f,.157f,.03f,Paper); Disk(t,-.198f,.133f,.013f,Dark);
                    Disk(t,-.21f,.048f,.038f,Gold);
                    B(t,0,-.118f,.116f,.058f,.158f,.072f,Dark);
                    B(t,0,-.116f,.076f,.046f,.045f,.028f,Red);
                    break;
                case 3:
                    Cyl(t,Vector3.zero,.105f,.294f,"#D09560");
                    Cyl(t,V(0,.148f,0),.124f,.041f,Paper);
                    Cyl(t,V(0,.013f,0),.109f,.129f,Paper);
                    Sign(t,"续命",V(0,.014f,-.112f),.065f,Red);
                    Beam(t,V(.021f,.144f,0),V(.079f,.304f,0),.023f,Red);
                    for(int i=0;i<13;i++)
                        Ball(t,V(.093f*Mathf.Cos(i*.483f),-.115f,.093f*Mathf.Sin(i*.483f)),Vector3.one*.042f,Dark);
                    break;
                case 4:
                    B(t,0,0,0,.418f,.12f,.214f,"#F694A6");
                    B(t,.042f,0,0,.202f,.127f,.222f,"#BB3465");
                    Top(t,"撤销",.042f,.066f,0,.064f,Paper);
                    B(t,.15f,0,0,.018f,.128f,.223f,Paper);
                    break;
                default:
                    Cyl(t,V(0,0,-.07f),.174f,.065f,Dark,20);
                    Cyl(t,V(0,.033f,-.07f),.172f,.012f,"#81989F",20);
                    Cyl(t,V(0,.04f,-.07f),.158f,.005f,"#344353",20);
                    B(t,0,0,.13f,.05f,.04f,.112f,"#8299A1");
                    B(t,0,0,.238f,.062f,.054f,.16f,"#954031");
                    B(t,0,0,.18f,.068f,.06f,.024f,Gold);
                    break;
            }
            return t;
        }

        public static Transform Station(int id, Transform parent)
        {
            var root=Group(parent,"Station "+id,Vector3.zero);
            var t=Group(root,"Front",Vector3.zero,-90);
            string c=id==0?"#287FB1":id==1?Red:"#B87527";
            string label=id==0?"自愿申请":id==1?"盖章处":"全校广播";
            B(t,0,.48f,0,1.26f,.88f,.758f,c);
            B(t,0,.07f,0,1.32f,.14f,.8f,Dark);
            B(t,0,.95f,0,1.4f,.10f,.86f,Paper);
            B(t,0,.87f,0,1.35f,.06f,.819f,Dark);
            B(t,0,.77f,-.386f,1.17f,.025f,.022f,Gold);
            Sign(t,"0"+(id+1),V(0,.47f,-.39f),.32f,Paper);
            foreach(int s in new[]{1,-1}) B(t,s*.45f,1.22f,.36f,.052f,.48f,.05f,Dark);
            B(t,0,1.49f,.36f,1.36f,.41f,.078f,Dark);
            B(t,0,1.49f,.31f,1.31f,.36f,.04f,c);
            Sign(t,label,V(0,1.49f,.28f),.254f,Paper);
            if(id==0)
            {
                B(t,0,1.028f,-.048f,.51f,.056f,.623f,"#F88F24");
                B(t,0,1.065f,-.066f,.425f,.02f,.52f,"#FFDB79");
                B(t,0,1.09f,.18f,.23f,.04f,.102f,Dark);
                for(int i=0;i<4;i++) B(t,0,1.078f,.038f-i*.059f,.32f,.006f,.009f,Dark);
                B(t,.32f,1.023f,-.074f,.03f,.044f,.396f,c);
            }
            else if(id==1)
            {
                Cyl(t,V(-.11f,1.045f,-.04f),.204f,.09f,Red);
                Cyl(t,V(-.11f,1.1f,-.04f),.187f,.029f,Gold);
                Cyl(t,V(-.11f,1.196f,-.04f),.081f,.198f,Red);
                Ball(t,V(-.11f,1.312f,-.04f),V(.28f,.16f,.28f),Red);
                B(t,.332f,1.043f,-.107f,.343f,.086f,.287f,Dark);
                B(t,.332f,1.09f,-.107f,.296f,.018f,.249f,Red);
            }
            else
            {
                Cyl(t,V(-.24f,1.036f,-.096f),.158f,.072f,Dark);
                Cyl(t,V(-.24f,1.205f,-.096f),.032f,.31f,Gold);
                Ball(t,V(-.24f,1.416f,-.096f),V(.208f,.31f,.185f),Dark);
                for(int i=-2;i<=2;i++)B(t,-.24f,1.416f+i*.04f,-.182f,.164f,.018f,.028f,Gold);
                B(t,.26f,1.05f,-.07f,.52f,.10f,.453f,Dark);
                for(int i=0;i<3;i++)
                {
                    B(t,.11f+i*.144f,1.11f,-.07f,.03f,.025f,.33f,Paper);
                    B(t,.11f+i*.144f,1.144f,-.166f+i*.075f,.103f,.043f,.066f,i==1?Red:Gold);
                }
            }
            return root;
        }
    }
}
