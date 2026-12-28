#if UNITY_EDITOR || UNITY_STANDALONE || UNITY_WEBGL
using UnityEngine;
using UnityEngine.UI;
using SunEscape;
using Step = TinyAlpineMR.MRFireflyQuest.Journey;

namespace TinyAlpineMR
{
    // Playback layer for ordinary screens and immersive WebXR. No skybox or
    // background geometry is added to the transparent, metre-scale MR scene.
    [DefaultExecutionOrder(500)]
    public sealed class IslandPlayer : MonoBehaviour
    {
        MRTabletopInputRouter router;
        MRFireflyQuest quest;
        MRWatermillAndStreamAnimator mill;
        MRInteractableTarget cloud, dial, lockButton, villager;
        Camera eye;
        Transform rig;
        Vector3 center;
        Canvas canvas;
        RectTransform layout, bar;
        Text chapter, prompt, status, control, hint, phase;
        Image[] stops = new Image[2];
        Image panel;
        Font font;
        Transform pointer, trace;
        bool drawing,oldTrigger,oldA,oldB,oldX,oldY,oldGrip,turnReady=true,immersive,hidden;
        float yaw,pitch=31,radius=.467f,vrDistance=.415f,vrYaw;
        Vector3 firstRay;
        bool moved;
        static readonly Color Ink = C("173B36"), Paper = C("FFF4D7"), Gold = C("FFCC65");
        static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var value);return value;}
        public bool XR => SunXR.Active;
        public string CurrentPrompt => prompt.text;

        void Start()
        {
            router=GetComponent<MRTabletopInputRouter>();
            mill=GetComponent<MRWatermillAndStreamAnimator>();
            quest=router.FireflyQuest;
            eye=Camera.main;
            if(eye==null || mill==null || quest==null){enabled=false;return;}
            foreach(var target in GetComponentsInChildren<MRInteractableTarget>(true))
            {
                switch(target.kind)
                {
                    case MRInteractableKind.WeatherCloud: cloud=target;break;
                    case MRInteractableKind.DayNightDial: dial=target;break;
                    case MRInteractableKind.FocusLockToggle: lockButton=target;break;
                    case MRInteractableKind.Villager: villager=target;break;
                }
            }
            center=transform.TransformPoint(Vector3.up*.069f);
            rig=new GameObject("Table view").transform;
            rig.position=center;
            eye.transform.SetParent(rig,false);
            eye.transform.localPosition=new Vector3(0,.135f,-.415f);
            eye.transform.localRotation=Quaternion.identity;
            eye.nearClipPlane=.016f;
            eye.allowHDR=false;
            SunXR.Install(eye);
            font=Resources.Load<Font>("SunFont");
            BuildGuide();
            pointer=Marker("Aim",Vector3.one*.006f);
            trace=Marker("Controller ray",Vector3.one);
            PlaceCamera();
            DrawGuide();
            Debug.Log("ALPINE PLAY READY");
        }

        Transform Marker(string label,Vector3 scale)
        {
            var go=new GameObject(label);
            go.AddComponent<MeshFilter>().sharedMesh=MRAlpineTimeAndLightController.GetOrCreateLowPolyIcosahedronMesh();
            go.AddComponent<MeshRenderer>().sharedMaterial=router.timeController.lampLitMat;
            go.transform.localScale=scale;
            go.SetActive(false);
            return go.transform;
        }

        public void ResetView()
        {
            pitch=31;yaw=vrYaw=0;radius=.467f;vrDistance=.415f;
        }

        void PlaceCamera()
        {
            if(XR)
            {
                rig.rotation=Quaternion.Euler(0,vrYaw,0);
                rig.position=center+rig.forward*(.415f-vrDistance);
            }
            else
            {
                rig.SetPositionAndRotation(center,Quaternion.identity);
                var q=Quaternion.Euler(pitch,yaw,0);
                float adjust=Mathf.Max(1f,1.19f/Mathf.Max(.36f,eye.aspect));
                eye.transform.localPosition=q*Vector3.back*radius*adjust;
                eye.transform.localRotation=q;
                float time=router.timeController.normalizedTimeOfDay;
                float daylight=Mathf.SmoothStep(0,1,Mathf.Clamp01((.27f-Mathf.Abs(time-.44f))*16));
                Color sky=Color.Lerp(C("213945"),C("DEE1C9"),daylight);
                eye.backgroundColor=new Color(sky.r,sky.g,sky.b,0);
            }
        }

        public void Action()
        {
            if(router.workFocusSafeLock){router.HandleClick(lockButton);return;}
            if(quest.Step==Step.PassLight || quest.WaitingForTap){router.ToggleLanternProp();return;}
            if(quest.Guiding || quest.Step==Step.Arrival)return;
            if(!router.FirefliesUnlocked)
            {
                if(router.cloudController.IsBeingDragged)return;
                router.HandleBeginDrag(cloud);
                router.HandleDragWorld(cloud,mill.wheelRotor.position);
                router.HandleEndDrag(cloud);
            }
            else if(!router.unlockableLanternObject.activeSelf)router.ToggleLanternProp();
            else if(!router.timeController.IsNightOrDusk)router.HandleClick(dial);
            else if(quest.CanInvite)router.HandleClick(villager);
        }

        static bool Pressed(bool current,ref bool previous)
        {
            bool edge=current&&!previous;previous=current;return edge;
        }

        void EndPointer()
        {
            if(drawing)router.HandleEndDrag(cloud);
            drawing=false;oldTrigger=false;
            if(pointer)pointer.gameObject.SetActive(false);
            if(trace)trace.gameObject.SetActive(false);
        }

        void OnDisable(){if(router)EndPointer();}
        void OnDestroy()
        {
            if(pointer)Destroy(pointer.gameObject);
            if(trace)Destroy(trace.gameObject);
            if(canvas)Destroy(canvas.gameObject);
            if(rig){if(eye)eye.transform.SetParent(null,true);Destroy(rig.gameObject);}
        }

        void Controller()
        {
            if(Pressed(SunXR.LeftGrip,ref oldGrip))hidden=!hidden;
            if(Pressed(SunXR.A,ref oldA))Action();
            if(Pressed(SunXR.B,ref oldB))ResetView();
            if(Pressed(SunXR.X,ref oldX))router.HandleClick(lockButton);
            if(Pressed(SunXR.Y,ref oldY))router.HandleClick(dial);
            if(Mathf.Abs(SunXR.Turn)<.29f)turnReady=true;
            if(turnReady&&Mathf.Abs(SunXR.Turn)>.74f)
            {
                vrYaw+=30f*Mathf.Sign(SunXR.Turn);
                turnReady=false;
            }
            vrDistance=Mathf.Clamp(vrDistance-SunXR.Move.y*Time.deltaTime*.16f,.32f,.68f);
            PlaceCamera();
            Ray ray=SunXR.Aim;
            bool down=Pressed(SunXR.Trigger,ref oldTrigger);
            bool hit=Physics.Raycast(ray,out var info,1.8f);
            var target=hit?info.collider.GetComponentInParent<MRInteractableTarget>():null;
            if(down&&target!=null)
            {
                if(target==cloud&&!router.workFocusSafeLock)
                {
                    drawing=true;moved=false;firstRay=ray.direction;
                    router.HandleBeginDrag(target);
                }
                else router.HandleClick(target);
            }
            if(drawing)
            {
                if(!router.cloudController.IsBeingDragged)drawing=false;
                else if(!SunXR.Trigger)
                {
                    router.HandleEndDrag(cloud);drawing=false;
                    if(!moved){router.cloudController.CancelPlayerRain();router.HandleClick(cloud);}
                }
                else if(moved||Vector3.Angle(firstRay,ray.direction)>1.1f)
                {
                    moved=true;router.HandleDragScreenRay(cloud,ray);
                }
            }
            float d=hit?info.distance:.55f;
            if(drawing&&new Plane(transform.up,mill.wheelRotor.position).Raycast(ray,out var ground))
                d=Mathf.Clamp(ground,.03f,1.8f);
            pointer.gameObject.SetActive(SunXR.RightPose);
            trace.gameObject.SetActive(SunXR.RightPose);
            pointer.position=ray.GetPoint(d);
            pointer.localScale=Vector3.one*(target!=null||drawing?.0075f:.0035f);
            trace.position=ray.GetPoint(d*.5f);
            trace.rotation=Quaternion.FromToRotation(Vector3.up,ray.direction);
            trace.localScale=new Vector3(.00085f,d,.00085f);
        }

        void Update()
        {
            if(XR!=immersive)
            {
                immersive=XR;EndPointer();hidden=false;ResetView();
                if(XR)
                {
                    canvas.renderMode=RenderMode.WorldSpace;
                    canvas.transform.SetParent(eye.transform,false);
                    ((RectTransform)canvas.transform).sizeDelta=new Vector2(1280,800);
                    canvas.transform.localPosition=Vector3.forward*.60f;
                    canvas.transform.localRotation=Quaternion.identity;
                    canvas.transform.localScale=Vector3.one*.000665f;
                }
                else
                {
                    canvas.transform.SetParent(null,false);
                    canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                }
            }
            if(XR)Controller();
            else
            {
                if(Input.GetMouseButton(1)){
                    yaw+=Input.GetAxis("Mouse X")*3.5f;
                    pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*3.2f,13,67);
                }
                radius=Mathf.Clamp(radius-Input.mouseScrollDelta.y*.025f,.265f,.65f);
                if(Input.GetKeyDown(KeyCode.R))ResetView();
                if(Input.GetKeyDown(KeyCode.H))hidden=!hidden;
                if(Input.GetKeyDown(KeyCode.L))router.HandleClick(lockButton);
                if(Input.GetKeyDown(KeyCode.Space))router.HandleClick(dial);
                if(Input.GetKeyDown(KeyCode.E))Action();
                PlaceCamera();
            }
            DrawGuide();
        }

        RectTransform Rect(Transform parent,float x,float y,float w,float h)
        {
            var r=new GameObject("Guide",typeof(RectTransform)).GetComponent<RectTransform>();
            r.gameObject.layer=5;r.SetParent(parent,false);
            r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);
            return r;
        }
        Image Block(Transform p,float x,float y,float w,float h,Color c,float angle=0)
        {
            var t=Rect(p,x,y,w,h);
            t.localRotation=Quaternion.Euler(0,0,angle);
            var i=t.gameObject.AddComponent<Image>();i.color=c;i.raycastTarget=false;
            return i;
        }
        Text Word(Transform p,string s,float x,float y,int size,Color c,int w=700,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var t=Rect(p,x,y,w,size*2).gameObject.AddComponent<Text>();
            t.font=font;t.fontSize=size;t.text=s;t.color=c;t.alignment=align;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;
            return t;
        }
        void BuildGuide()
        {
            canvas=new GameObject("Isle field notes",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=21;
            layout=Rect(canvas.transform,0,0,1280,800);
            var top=Rect(layout,0,342,1170,70);
            Block(top,-552,0,53,53,Gold,45);
            Block(top,-552,0,29,29,Ink,45);
            Block(top,-552,-3,20,16,Ink);
            Block(top,-552,-6,5,10,Gold);
            chapter=Word(top,"北欧森林木屋岛",-302,9,26,Ink,384,TextAnchor.MiddleLeft);
            status=Word(top,"T I N Y   A L P I N E   I S L E",-301,-19,13,Ink,384,TextAnchor.MiddleLeft);
            phase=Word(top,"",446,2,21,Ink,270,TextAnchor.MiddleRight);
            panel=Block(layout,0,-334,866,91,Ink);
            Block(panel.transform,-431,0,4,91,Gold);
            for(int i=0;i<2;i++)stops[i]=Block(panel.transform,-391+i*23,9,12,12,Gold,45);
            prompt=Word(panel.transform,"",-43,12,24,Paper,563,TextAnchor.MiddleLeft);
            hint=Word(panel.transform,"",-43,-19,16,C("BFDBCA"),563,TextAnchor.MiddleLeft);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            var click=Block(panel.transform,327,0,164,47,Gold);
            click.raycastTarget=true;
            var action=click.gameObject.AddComponent<Button>();
            action.targetGraphic=click;
            action.navigation=new Navigation{mode=Navigation.Mode.None};
            action.onClick.AddListener(Action);
            control=Word(panel.transform,"",327,1,19,Ink);
            bar=Block(panel.transform,0,-44,864,4,Gold).rectTransform;
            bar.pivot=new Vector2(0,.5f);bar.anchoredPosition=new Vector2(-432,-44);
        }

        void DrawGuide()
        {
            if(!canvas||quest==null)return;
            layout.gameObject.SetActive(!hidden);
            if(hidden)return;
            float scale=XR?1:Mathf.Min(eye.pixelWidth/1280f,eye.pixelHeight/800f);
            layout.localScale=Vector3.one*scale;
            float gap=XR?0:Mathf.Max(0,eye.pixelHeight*.5f/Mathf.Max(.01f,scale)-400);
            layout.GetChild(0).GetComponent<RectTransform>().anchoredPosition=new Vector2(0,XR?394:342+gap);
            panel.rectTransform.anchoredPosition=new Vector2(0,XR?260:-334-gap);
            panel.rectTransform.localScale=Vector3.one*(XR?1.2f:1f);
            var t=router.timeController.normalizedTimeOfDay;
            var name=t<.2f||t>=.88f?"星夜":t<.42f?"清晨":t<.68f?"午后":"黄昏";
            var tint=XR||t<.217f||t>.665f?Paper:Ink;
            chapter.color=status.color=phase.color=tint;
            phase.text=(router.workFocusSafeLock?"已锁定     /     ":"")+name+"     "+Mathf.FloorToInt(t*24).ToString("00")+" : "+Mathf.FloorToInt(t*1440%60).ToString("00");
            hint.text=XR?"右扳机  互动    Y  时段    X  锁定    B  复位    左握把  隐藏":"右键  环视    滚轮  缩放    空格  时段    L  锁定    R  复位    H  隐藏";
            string line,button;
            var step=quest.Step;
            if(router.workFocusSafeLock){line="小岛已锁定，时光仍在流动";button="解锁";}
            else if(step==Step.Arrival){line="萤火虫到家了，窗边亮起一束光";button="已送达";}
            else if(step==Step.Meet){line="村民正在赶往右岸的路灯";button="等他靠近";}
            else if(step==Step.PassLight){line="再点一下路灯，把光交给村民";button="交给他";}
            else if(step==Step.Home){line="萤光正跟着村民穿过小桥";button="回家途中";}
            else if(quest.WaitingForTap){line="点亮右岸的星形灯座";button="点灯";}
            else if(!router.FirefliesUnlocked)
            {
                line=mill.CatchingRain&&router.cloudController.IsPlayerRain?"水车正在收集雨滴":"把云拖到桥后方的水车上";
                button="引雨";
            }
            else if(!router.unlockableLanternObject.activeSelf){line="点一下星形灯座，重新摆好路灯";button="放路灯";}
            else if(!router.timeController.IsNightOrDusk){line="拨动托盘的日月盘，等到黄昏";button="换时段";}
            else if(router.cloudController.IsRaining){line="等雨停，村民就能来取萤火";button="避雨中";}
            else{line=router.JourneyComplete?"萤火归家  ·  点村民可以再来一次":"点击村民，邀请他来灯边取萤火";button="招呼村民";}
            prompt.text=line;
            bool waiting=step==Step.Meet||step==Step.Home||step==Step.Arrival||button=="避雨中";
            control.text=(waiting?"":XR?"A   ":"E   ")+button;
            stops[0].color=router.FirefliesUnlocked?Gold:Paper;
            stops[1].color=router.JourneyComplete?Gold:C("759487");
            bar.localScale=new Vector3(router.workFocusSafeLock?0:quest.Charge,1,1);
        }
    }
}
#endif
