using UnityEngine;
using static SunEscape.Art;

namespace SunEscape.Editor
{
    // An old photography-club negative, staged once in the editor. No runtime rooftop or extra camera.
    static class LostNegative
    {
        public static void Stage(SunGame game,Transform friend)
        {
            var root=Group(game.transform,"摄影社 · 五月的天台",V(0,120,0));
            game.Warp(V(0,120,0),0);
            var cam=game.cam;
            cam.transform.position=root.position+V(0,1.12f,-7.64f);
            cam.transform.LookAt(root.position+V(0,1.35f,0));
            cam.fieldOfView=30;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Ink("FFB576");
            RenderSettings.fog=false;
            RenderSettings.ambientLight=Ink("DBCCD2");
            RenderSettings.sun.transform.rotation=Quaternion.LookRotation(V(-.42f,-.82f,.5f));
            RenderSettings.sun.color=Ink("FFE1B4");
            RenderSettings.sun.intensity=1.08f;
            Box(root,V(0,-.154f,0),V(16,.3f,13),"C08460");
            for(int i=-6;i<=6;i++)
                Box(root,V(i*.8f,.003f,0),V(.778f,.014f,13),i%2==0?"D29769":"E2A577");
            const string blue="233956",rim="FFF2CB",red="E44235";
            for(int s=0;s<2;s++){
                for(int j=-11;j<=11;j++){
                    float y=.2f+1.34f*(.5f+.5f*Mathf.Sin(j*13.3f+2.6f*s))-.61f*s;
                    var house=Group(root,"教学楼",V(1.32f*j,0,6.5f-s*2.2f));
                    Box(house,V(0,y-1.36f,0),V(1.28f,2.72f,1.1f),s==0?"CC7560":"846077");
                    for(int k=-1;k<=1;k++)Box(house,V(.36f*k,y-.25f,-.56f),V(.2f,.19f,.04f),"FFCE7E");
                }
            }
            var disc=Cyl(root,V(6.83f,3.72f,9),1.28f,.06f,rim,48);
            disc.localRotation=Quaternion.Euler(90,0,0);
            for(int s=-1;s<=1;s+=2){
                Ball(root,V(s*5.35f,3.78f+s*.06f,6),V(3.6f,.21f,.5f),"FFDAA8");
                Ball(root,V(s*4.89f,3.64f+s*.06f,6),V(1.86f,.29f,.31f),"FFDAA8");
            }
            for(int i=-6;i<=6;i++)Box(root,V(i*.89f,.55f,2.8f),V(.057f,1.1f,.055f),blue);
            for(int i=0;i<2;i++)Box(root,V(0,.65f+i*.45f,2.8f),V(13,.065f,.06f),blue);
            for(int i=-6;i<=6;i++){
                float x=i*.72f,h=3.12f+.017f*i*i;
                Beam(root,V(x,h,1.65f),V(x+.72f,3.12f+.017f*(i+1)*(i+1),1.65f),.018f,blue);
                if(Mathf.Abs(i)<3)continue;
                var flag=Box(root,V(x,h-.17f,1.65f),V(.41f,.49f,.04f),i%2==0?"067775":red);
                flag.localRotation=Quaternion.Euler(0,0,i*2);
                Ball(root,V(x,h-.094f,1.57f),V(.112f,.112f,.11f),rim);
            }
            var sign=Group(root,"布横幅",V(0,2.98f,1.66f));
            sign.localRotation=Quaternion.Euler(0,0,3.1f);
            Box(sign,V(0,-.05f,.01f),V(4.14f,.62f,.065f),blue);
            Box(sign,Vector3.zero,V(4.1f,.61f,.071f),red);
            Sign(sign,"向 阳 大 学    /    摄 影 社",V(0,.015f,-.05f),.276f,rim);
            int[] kinds={2,0,3,6,1,5};
            for(int i=0;i<kinds.Length;i++){
                float x=(i%3+1)*1.113f*(i<3?-1:1);
                var actor=CampusCast.Create(kinds[i],root);
                actor.transform.localPosition=V(x,.011f,.14f*Mathf.Abs(x)-.53f);
                actor.transform.localRotation=Quaternion.Euler(0,180+6*x,0);
                actor.PoseForPicture(new[]{0,1,2,0,1,2}[i],1.52f);
                actor.transform.Find("Uniform/Mascot/Eyes").localScale=Vector3.one;
            }
            var ghost=Object.Instantiate(friend,root);
            ghost.gameObject.SetActive(true);
            ghost.localPosition=V(.01f,1.31f,-1.23f);
            ghost.localRotation=Quaternion.Euler(0,0,-9);
            for(int s=-1;s<=1;s+=2){
                Beam(ghost,V(0,-.135f,-.432f),V(.079f*s,-.084f,-.435f),.027f,blue);
                Ball(ghost,V(.217f*s,-.027f,-.37f),V(.1f,.055f,.04f),"FE8E75");
                var plane=PhotoStage.Plane(root,s<0?0:2);
                plane.localPosition=V(2.40f*s,2.35f+s*.076f,.07f);
                plane.localRotation=Quaternion.Euler(-33,-62*s,10*s);
                plane.localScale=Vector3.one*.66f;
            }
            var prop=Group(root,"老相机",V(0,.59f,-1.42f),-10);
            Box(prop,Vector3.zero,V(.64f,.36f,.21f),blue);
            Box(prop,V(0,.115f,-.008f),V(.668f,.109f,.234f),"F7CE83");
            for(int j=0;j<3;j++){
                var lens=Cyl(prop,V(.048f,0,-.148f-.054f*j),.161f-.036f*j,.082f,j==0?blue:j==1?rim:"216182",16);
                lens.localRotation=Quaternion.Euler(90,0,0);
            }
            Ball(prop,V(.083f,.039f,-.303f),V(.04f,.039f,.014f),rim);
            Box(prop,V(-.211f,.205f,0),V(.103f,.058f,.128f),red);
            for(int j=-1;j<=1;j++)Beam(prop,V(0,-.156f,0),V(j*.28f,-.592f,j==0?-.199f:.1f),.05f,blue);
        }
    }
}
