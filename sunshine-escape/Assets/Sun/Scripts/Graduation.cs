using UnityEngine;
using static SunEscape.Art;
using static SunEscape.PhotoStage;

namespace SunEscape
{
    public partial class SunGame
    {
        public bool Photo { get; private set; }
        readonly EchoTake live = new EchoTake();
        readonly EchoTake[] tracks = {new EchoTake(),new EchoTake()};
        readonly CampusCast[] doubles = new CampusCast[2], classmates = new CampusCast[3];
        readonly Transform[] airplanes = new Transform[3], notices = new Transform[3];
        readonly TextMesh[] noticeText = new TextMesh[3];
        readonly int[] takeOrder = new int[2];
        static readonly string[] gestures={"挥手","歪头","欢呼","起飞"};
        readonly int[] poses = new int[2];
        int gesture;
        readonly float[] paperTime = new float[2];
        Transform studio,visitor;
        CampusCast graduate;
        Camera tripod;
        RenderTexture classPhoto;
        int takeCount,mailCount,posed,lastTick;
        float passTime;
        bool goldMail;
        const float Reach = 1.03f;
        static readonly string[] padNames={"蓝圈","红圈","金圈"};
        bool Ready => posed==2;
        float FilmTime => Mathf.Max(tracks[0].Duration,tracks[1].Duration);

        void PrepareStudio()
        {
            studio=Group(transform,"七秒毕业照",Vector3.zero);
            PhotoStage.Build(Group(studio,"典礼布置",Vector3.zero));
            for(int i=0;i<3;i++){
                var who=classmates[i]=CampusCast.Create(i==0?3:i==1?0:2,studio);
                who.transform.SetPositionAndRotation(V(14+(i-1)*2.05f,.75f,6.03f),Quaternion.Euler(0,180+8*(i-1),0));
                airplanes[i]=PhotoStage.Plane(studio,i);
                var tag=notices[i]=Group(studio,"留影提示",Spots[i]+Vector3.up*2.35f);
                Box(tag,Vector3.zero,V(1.69f,.42f,.032f),"153750");
                Box(tag,V(0,-.219f,0),V(1.69f,.042f,.04f),Dye[i]);
                noticeText[i]=Sign(tag,"",V(0,0,-.021f),.206f,"FFF7D8");
                var cast=CampusCast.Create(6,studio);
                var scarf=Group(cast.transform.Find("Uniform"),"领巾",V(0,.34f,.17f));
                for(int s=-1;s<=1;s+=2)
                    Beam(scarf,V(.20f*s,.105f,-.074f),V(0,-.05f,.046f),.065f,Dye[i]);
                Box(scarf,V(0,-.103f,.049f),V(.078f,.163f,.043f),Dye[i]);
                if(i==2)graduate=cast;
                else doubles[i]=cast;
            }
            visitor=Instantiate(ghost,studio);
            visitor.name="来拍照的 07";
            visitor.SetPositionAndRotation(V(15.05f,2.09f,5.78f),Quaternion.identity);
            visitor.localScale=Vector3.one*.84f;
            for(int s=-1;s<=1;s+=2)Beam(visitor,V(0,-.113f,-.42f),V(.085f*s,-.068f,-.422f),.024f,"182844");
            var t=Group(studio,"毕业照取景器",V(14,1.66f,-6.68f));
            t.LookAt(V(14,2.06f,5.3f));
            tripod=t.gameObject.AddComponent<Camera>();
            tripod.enabled=false;
            tripod.stereoTargetEye=StereoTargetEyeMask.None;
            // XR deliberately sets the desktop camera mask to zero. Use the tripod's own mask.
            tripod.cullingMask &= ~(1<<5);
            tripod.nearClipPlane=.1f;tripod.farClipPlane=110;
            tripod.allowHDR=false;tripod.fieldOfView=26;tripod.aspect=16f/9f;
            classPhoto=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
            classPhoto.name="本局合影";tripod.targetTexture=classPhoto;
        }

        public void BeginPhoto()
        {
            Begin(false);
            if(!studio)PrepareStudio();
            studio.gameObject.SetActive(true);
            Photo=true;
            CrowdVisible(false);
            for(int i=0;i<2;i++)tracks[i].Reset(PhotoStage.Start,0);
            takeCount=0;gesture=Wings?3:0;
            RewindShot();
            Say("先跑进蓝圈或红圈，按"+(VR?"右扳机":" E ")+"留下七秒前的自己。",4);
            UpdateUI();
        }

        void CloseStudio()
        {
            if(!Photo)return;
            studio.gameObject.SetActive(false);
            Photo=false;
            if(classPhoto && classPhoto.IsCreated())classPhoto.Release();
        }

        void RewindShot()
        {
            foreach(var t in notices)t.gameObject.SetActive(true);
            passTime=0;timeLeft=EchoTake.Window;lastTick=8;
            goldMail=false;posed=mailCount=0;
            paperTime[0]=paperTime[1]=float.NegativeInfinity;
            graduate.gameObject.SetActive(false);
            Warp(PhotoStage.Start,0);
            live.Reset(Here,0);
            Physics.SyncTransforms();
            AdvanceShot(0);
        }

        int CurrentPad()
        {
            if(Here.y>.49f)return -1;
            for(int i=0;i<3;i++)if(Dist(Spots[i])<=Reach)return i;
            return -1;
        }

        void SaveStand()
        {
            int pad=CurrentPad();
            if(pad<0){Say(takeCount==2?"到金圈合影，留在圈外就只能当摄影师。":"站进有颜色的圆圈再留影。");return;}
            if(pad==2){
                if(Ready)TakePicture();
                else Say(takeCount==2?"两道身影还在路上。":"先在两侧各留下一个自己。");
                return;
            }
            if(tracks[pad].Saved){Say("这个位置已经有人了！按"+(VR?" Y ":" Q ")+"可撤回上一段。");return;}
            bool caught=passTime-paperTime[pad]<=EchoTake.Window;
            tracks[pad].Save(live);
            poses[pad]=gesture;gesture=(gesture+1)%PoseCount;
            takeOrder[takeCount++]=pad;
            audioFx.Play("stamp");
            RewindShot();
            Say((caught?"纸飞机已录进路线！":"留影成功！")+(takeCount==1?"再去另一侧留影。":"两人到齐后七秒快门，快进金圈！"),3);
        }

        void RedoShot(bool undo)
        {
            if(undo&&takeCount>0){
                int removed=takeOrder[--takeCount];
                gesture=poses[removed];tracks[removed].Reset(PhotoStage.Start,0);
            }
            RewindShot();
            audioFx.Play("paper");
            Say(undo?(takeCount==0?"重新留影，旧路线已清空。":"撤销一段，另一段仍在。"):"回到起点，已经录好的路线保留。");
        }

        void ChangePose()
        {
            gesture=(gesture+1)%PoseCount;
            audioFx.Play("click");
            Say("拍照动作已换成「"+gestures[gesture]+"」。",1.2f);
        }

        void TickPhoto(bool use,bool replay,bool undo,bool next)
        {
            if(undo||replay)RedoShot(undo);
            else{
                if(next)ChangePose();
                Move();
                AdvanceShot(dt);
                if(phase!=Phase.Running)return;
                if(use)SaveStand();
            }
            if(phase!=Phase.Running)return;
            TickItems();UpdateUI();
        }

        void AdvanceShot(float step)
        {
            passTime+=step;toastTime-=step;
            live.Append(step,Here,player.transform.eulerAngles.y);
            posed=0;mailCount=0;
            for(int i=0;i<2;i++){
                var track=tracks[i];var actor=doubles[i];
                bool saved=track.Saved;
                var pose=track.At(passTime);
                bool arrived=saved && passTime>=track.Duration;
                if(arrived)posed++;
                // Avoid a face filling both eyes when a replay starts at the player's position.
                actor.gameObject.SetActive(saved && Dist(pose.point)>.64f);
                if(saved){
                    Vector3 velocity=Flat(pose.point-track.At(Mathf.Max(0,passTime-.065f)).point);
                    float blend=Mathf.SmoothStep(0,1,(passTime-track.Duration+.26f)/.26f);
                    actor.transform.SetPositionAndRotation(pose.point,Quaternion.Euler(0,Mathf.LerpAngle(pose.yaw,180,blend),0));
                    if(arrived)actor.PoseForPicture(poses[i],passTime);
                    else actor.Pose(velocity.magnitude*4,0,0,passTime);
                }
                Vector3 courier=saved?pose.point:Here;
                bool near=Flat(courier-Mail[i]).sqrMagnitude<1.17f;
                bool before=passTime-paperTime[i]<=EchoTake.Window;
                if(near){
                    if(!before&&step>0){
                        audioFx.Play("pickup",.55f);
                        if(!saved)Say("收到纸飞机！七秒内在"+padNames[i]+"留影。",1.8f);
                    }
                    paperTime[i]=passTime;
                }
                bool hit=saved?paperTime[i]>=0:passTime-paperTime[i]<=EchoTake.Window;
                if(saved&&hit)mailCount++;
                airplanes[i].gameObject.SetActive(!hit);
                noticeText[i].text=arrived?gestures[poses[i]]+"  ·  到位":saved?"回放中":i==0?"01   蓝圈":"02   红圈";
                notices[i].localPosition=Spots[i]+Vector3.up*(saved?2.18f:1.29f);
            }
            if(takeCount==2&&!goldMail&&Dist(Mail[2])<1.09f){
                goldMail=true;audioFx.Play("pickup");Say("金色纸飞机到手，回金圈等快门。");
            }
            if(goldMail)mailCount++;
            visitor.gameObject.SetActive(mailCount==3);
            airplanes[2].gameObject.SetActive(takeCount==2&&!goldMail);
            for(int i=0;i<3;i++){
                var plane=airplanes[i];
                plane.position=Mail[i]+Vector3.up*(.15f*Mathf.Sin(3.9f*passTime+i));
                plane.localRotation=Quaternion.Euler(-15+10*Mathf.Cos(2*passTime),i==0?-32:i==1?32:160,14*Mathf.Sin(passTime*3));
                classmates[i].Pose(0,.48f+.43f*Mathf.Sin(i+passTime*2.8f),0,passTime);
                Face(notices[i]);
            }
            notices[2].gameObject.SetActive(false);
            if(Ready){
                timeLeft=Mathf.Max(0,EchoTake.Window-(passTime-FilmTime));
                int count=Mathf.CeilToInt(timeLeft);
                if(count==0){TakePicture();return;}
                if(count!=lastTick){if(count<=3||count==7)audioFx.Play("click");lastTick=count;}
            }
            GuideShot();
        }

        void GuideShot()
        {
            int pad=CurrentPad();
            int dest=takeCount==2?2:pad>=0&&pad<2&&!tracks[pad].Saved?pad:tracks[0].Saved?1:0;
            nextPoint=Spots[dest];
            if(takeCount<2){
                goal=takeCount==0?"在两侧分别留影":"再录一段走位";
                via=takeCount==0?"先选蓝圈或红圈，站进去互动":"去"+padNames[dest]+"，别和自己抢位置";
            }else{
                goal=Ready?(pad==2?"已入镜，准备微笑":"快跑进中间的金圈"):"两个自己正在赶来";
                via=mailCount==3?"第七位同学也来了":!goldMail?"金色纸飞机在起点背后":"纸飞机随录好的路线一起回放";
            }
            prompt=pad>=0&&pad<2&&!tracks[pad].Saved?"留住最近七秒的走位":Ready&&pad==2?"立即拍照":"";
            Vector3 way=Flat(nextPoint-Here);
            bearing=Vector3.SignedAngle(Flat(head.forward),way,Vector3.up);
            targetMarker.gameObject.SetActive(pad!=dest && dest!=2);
            targetMarker.position=nextPoint+Vector3.up*(1.75f+.11f*Mathf.Sin(passTime*4));
            Face(targetMarker);
        }

        void TakePicture()
        {
            if(!Photo || !Ready || phase!=Phase.Running)return;
            bool joined=CurrentPad()==2;
            graduate.gameObject.SetActive(joined);
            graduate.transform.SetPositionAndRotation(Spots[2],Quaternion.Euler(0,180,0));
            graduate.PoseForPicture(gesture,passTime);
            for(int i=0;i<2;i++){
                doubles[i].gameObject.SetActive(true);
                doubles[i].transform.SetPositionAndRotation(Spots[i],Quaternion.Euler(0,i==0?164:196,0));
                doubles[i].PoseForPicture(poses[i],passTime);
            }
            foreach(var t in airplanes)t.gameObject.SetActive(false);
            foreach(var t in notices)t.gameObject.SetActive(false);
            targetMarker.gameObject.SetActive(false);glove.gameObject.SetActive(false);
            laser.gameObject.SetActive(false);laserDot.gameObject.SetActive(false);
            audioFx.Play("click");
            // A single render from the tripod. The headset camera never moves to the tripod.
            ui.Expose(tripod);
            int ending=!joined?13:mailCount==3?12:11;
            keptPrint=yearbook.Keep(classPhoto,ending);
            Finish(ending);
        }
    }
}
