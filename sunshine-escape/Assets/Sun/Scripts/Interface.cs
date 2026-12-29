using UnityEngine;
using UnityEngine.UI;
using static SunEscape.Art;

namespace SunEscape {
 public partial class SunGame {
    Display ui;
    void BuildInterface(){ui=new Display(this);}
    void UpdateUI()=>ui.Playing();

    partial class Display {
        const string InkBlue="143951",Gold="FFCA36",Paper="FFF6DA",Orange="ED4B2E",Sea="0A827A",White="FFFFFF";
        readonly SunGame g;
        readonly Canvas canvas;
        readonly RectTransform anchor,card,game,guide,dialog,window,strip,shade;
        readonly Text titleProgress,titleFoot,buttonNight,buttonA,buttonB,buttonC,small,aim,clock,hearts,mission,detail,objective,hint,toast,toolbar,miniTitle,actionLine,statHeadline,statMessage,statBottom,reportTag,swipe;
        readonly RectTransform primary,secondary,nightButton,tertiary,tip,bar,needle,zone,tabTop,tabLow,crown;
        readonly Image danger,heatFill,nightColor,primaryColor,secondaryColor,tertiaryColor;
        readonly RectTransform ticket,photoButton,report,postcard;
        readonly Image photoColor;
        readonly RawImage picture;
        readonly Text photoLabel,caption,endingNote;
        readonly Text[] meals=new Text[3];
        readonly Image[] checks=new Image[3];
        readonly Text[] medals=new Text[3];
        readonly RectTransform[] marks;
        bool isXR;
        int lastW,lastH;
        float sx;
        Sprite circle;
        static RectTransform Panel(Transform p,float x,float y,float w,float h,float angle=0,string name="Layout"){
            var a=new GameObject(name,typeof(RectTransform));a.layer=5;
            var t=a.GetComponent<RectTransform>();t.SetParent(p,false);
            t.anchorMin=t.anchorMax=new Vector2(.5f,.5f);
            t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x,y);
            t.localRotation=Quaternion.Euler(0,0,angle);return t;
        }
        Image Block(Transform p,float x,float y,float w,float h,string hex,float alpha=1,float angle=0,bool round=false){
            var t=Panel(p,x,y,w,h,angle,"Ink");
            var i=t.gameObject.AddComponent<Image>();i.raycastTarget=false;
            Color c=Ink(hex);c.a=alpha;i.color=c;if(round)i.sprite=circle;return i;
        }
        Text Print(Transform p,string words,float x,float y,int size,string color,int width=700,TextAnchor align=TextAnchor.MiddleCenter,int height=0,bool heavy=false){
            var t=Panel(p,x,y,width,height==0?size*1.9f:height,0,"Type");
            var a=t.gameObject.AddComponent<Text>();
            a.font=Art.Font;a.fontSize=size;a.raycastTarget=false;a.alignment=align;
            a.horizontalOverflow=HorizontalWrapMode.Overflow;a.verticalOverflow=VerticalWrapMode.Overflow;
            a.color=Ink(color);a.text=words;a.lineSpacing=.91f;
            if(heavy){var ol=t.gameObject.AddComponent<Outline>();ol.effectColor=a.color;ol.effectDistance=new Vector2(.9f,-.9f);}
            return a;
        }
        void Sun(Transform parent,float x,float y,float radius,string color){
            var sun=Panel(parent,x,y,1,1);
            for(int j=0;j<12;j++){
                float a=j*Mathf.PI/6f;
                Block(sun,radius*.83f*Mathf.Cos(a),radius*.83f*Mathf.Sin(a),radius*.32f,radius*.115f,color,1,j*30);
            }
            Block(sun,0,0,radius*1.2f,radius*1.2f,color,1,0,true);
        }
        public Display(SunGame owner){
            g=owner;marks=new RectTransform[g.titles.Length];
            var o=new GameObject("校园手册",typeof(RectTransform),typeof(Canvas));o.layer=5;
            canvas=o.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=g.cam;canvas.planeDistance=.05f;
            canvas.sortingOrder=60;
            anchor=Panel(canvas.transform,0,0,1440,900);
            var d=new Texture2D(128,128,TextureFormat.RGBA32,false);
            var pix=new Color[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)pix[y*128+x]=new Color(1,1,1,Mathf.Clamp01(63.5f-Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f))));
            d.SetPixels(pix);d.Apply();circle=Sprite.Create(d,new Rect(0,0,128,128),Vector2.one*.5f);
            card=Panel(anchor,0,0,1440,900);
            Block(card,-950,0,1652,2600,Gold,1,-7);
            Block(card,-965,0,1646,2600,InkBlue,1,-7);
            Block(card,-976,0,1650,2600,Paper,1,-7);
            Block(card,-633,0,2,2000,"D8906C",.4f);
            for(int i=0;i<16;i++)Block(card,-676,403-54*i,15,15,InkBlue,.23f,0,true);
            var cover=Panel(card,-376,0,520,800);
            Sun(cover,-187,340,32,Orange);
            Print(cover,"向 阳 大 学",-71,354,24,InkBlue,170);
            Print(cover,"XIANGYANG   UNIVERSITY",-65,326,12,InkBlue,200);
            Block(cover,123,337,134,36,InkBlue,1,0);
            Print(cover,"学 生 手 册",123,339,16,Paper,150);
            Block(cover,-10,292,424,3,InkBlue);
            crown=Panel(cover,-9,127,480,280,5);
            Block(crown,12,-80,415,21,Gold,1,-2);
            Print(crown,"向着阳光的",0,64,77,InkBlue,460,TextAnchor.MiddleCenter,132,true);
            Print(crown,"盛大逃亡",3,-40,101,"FFBF39",480,TextAnchor.MiddleCenter,170);
            Print(crown,"盛大逃亡",0,-38,101,Orange,480,TextAnchor.MiddleCenter,170,true);
            Print(cover,"“ 自 由 活 动 ，必 须 参 加 。 ”",-7,-22,24,InkBlue,540);
            primary=Panel(cover,-18,-90,394,58);
            Block(primary,5,-5,394,58,InkBlue);
            primaryColor=Block(primary,0,0,394,58,Orange);
            buttonA=Print(primary,"开始逃亡",0,3,31,White,365);
            secondary=Panel(cover,-18,-161,394,54);
            Block(secondary,0,0,394,54,InkBlue);
            secondaryColor=Block(secondary,0,0,388,48,Paper);
            buttonB=Print(secondary,"自由课间",0,2,25,InkBlue,370);
            nightButton=Panel(cover,-18,-226,394,54);
            nightColor=Block(nightButton,0,0,394,54,"25335A");
            buttonNight=Print(nightButton,"",0,2,25,Gold,370);
            photoButton=Panel(cover,-18,-292,394,55);
            photoColor=Block(photoButton,0,0,394,55,Sea);
            photoLabel=Print(photoButton,"",0,2,25,White,370);
            titleProgress=Print(cover,"",-18,-349,18,Sea,470);
            titleFoot=Print(cover,"",-18,-389,17,InkBlue,550);
            var seal=bookTab=Panel(card,466,-311,340,82,4);
            Block(seal,4,-6,340,81,InkBlue,.88f);
            bookTint=Block(seal,0,0,340,81,Gold);
            Block(seal,-103,0,2,48,InkBlue);
            Print(seal,"15", -135,2,24,InkBlue,58);
            bookKey=Print(seal,"",34,13,23,InkBlue,267);
            Print(seal,"新挑战   /   第十五张底片",34,-16,16,InkBlue,270);
            Block(seal,-24,41,90,19,White,.60f,-6);

            game=Panel(anchor,0,0,1440,900);
            ticket=Panel(game,-486,251,406,58);
            Block(ticket,0,0,406,58,InkBlue,.88f);
            for(int i=0;i<3;i++){
                var slot=Panel(ticket,(i-1)*131,0,124,44);
                checks[i]=Block(slot,0,0,124,44,Paper);
                meals[i]=Print(slot,"",0,1,18,InkBlue,124);
            }
            danger=Block(game,0,0,3500,2200,Orange,0);
            tabTop=Panel(game,-486,355,400,122);
            Block(tabTop,3,-3,407,123,InkBlue,.20f);
            Block(tabTop,0,0,406,122,InkBlue,.94f);
            Block(tabTop,-199,0,8,122,Gold);
            mission=Print(tabTop,"",7,21,26,White,364,TextAnchor.MiddleLeft);
            detail=Print(tabTop,"",7,-23,19,Gold,364,TextAnchor.MiddleLeft);
            tabLow=Panel(game,536,354,286,120);
            Block(tabLow,0,0,296,122,InkBlue,.93f);
            clock=Print(tabLow,"",0,26,27,White,258);
            hearts=Print(tabLow,"",0,-16,19,Paper,258);
            Block(tabLow,0,-43,250,7,"537287");
            heatFill=Block(tabLow,-125,-43,250,7,Orange);
            heatFill.rectTransform.pivot=new Vector2(0,.5f);
            guide=Panel(game,0,358,245,70);
            Block(guide,0,0,222,56,Paper,.96f);
            tip=Panel(guide,-80,0,40,40);
            Block(tip,-6,2,7,21,Orange,1,-35);Block(tip,6,2,7,21,Orange,1,35);
            objective=Print(guide,"",23,2,20,InkBlue,167);
            aim=Print(game,"+",0,1,31,White,70);var sh=aim.gameObject.AddComponent<Shadow>();sh.effectColor=Ink(InkBlue);sh.effectDistance=new Vector2(1,-1);
            dialog=Panel(game,0,-147,432,52);
            Block(dialog,0,0,432,52,Gold,.98f);
            hint=Print(dialog,"",0,3,22,InkBlue,420);
            strip=Panel(game,0,-290,820,60);
            Block(strip,0,0,822,58,InkBlue,.95f);Block(strip,-407,0,8,58,Gold);
            toast=Print(strip,"",0,1,22,Paper,800);
            toolbar=Print(game,"",0,-398,19,White,1250);
            var barBg=Block(game,0,-399,1120,52,InkBlue,.88f);
            barBg.transform.SetSiblingIndex(toolbar.transform.GetSiblingIndex());
            swipe=Print(game,"",0,-352,19,Gold,1020);swipe.gameObject.AddComponent<Shadow>().effectColor=Ink(InkBlue);

            window=Panel(game,0,18,780,257);
            Block(window,8,-8,780,257,InkBlue,.5f);Block(window,0,0,780,257,Paper);
            Block(window,0,93,780,71,InkBlue);
            miniTitle=Print(window,"",0,94,27,Gold);
            bar=Panel(window,0,-1,624,42);
            Block(bar,0,0,624,42,"DFC597");
            zone=Block(bar,0,0,200,42,Sea).rectTransform;
            needle=Block(bar,0,0,12,64,Orange).rectTransform;
            actionLine=Print(window,"",0,-72,22,InkBlue);
            shade=Panel(anchor,0,0,1440,900);
            Block(shade,0,0,4000,2400,"081F31",.71f);
            report=Panel(shade,0,0,885,620);
            Block(report,11,-13,885,620,InkBlue);
            Block(report,0,0,885,620,Paper);
            Block(report,0,245,885,130,InkBlue);
            Sun(report,-363,245,37,Gold);
            statHeadline=Print(report,"",16,251,44,White,730,TextAnchor.MiddleCenter,110,true);
            reportTag=Print(report,"",0,138,22,Orange,850);
            statMessage=Print(report,"",0,45,25,InkBlue,835,TextAnchor.MiddleCenter,150);
            statBottom=Print(report,"",0,-74,19,Sea,800);
            for(int j=0;j<marks.Length;j++){
                var z=marks[j]=Panel(report,(j-(marks.Length-1)*.5f)*53,-134,49,33);
                Block(z,0,0,49,33,InkBlue);
                Print(z,(j+1).ToString("00"),0,2,19,Paper,98);
            }
            for(int j=0;j<3;j++){
                var tile=Panel(report,(j-1)*267,-176,256,38);
                Block(tile,0,0,255,38,InkBlue,.08f);
                medals[j]=Print(tile,"",0,2,17,Sea,250);
            }
            postcard=Panel(shade,0,0,900,800);
            Block(postcard,8,-9,896,814,InkBlue);
            Block(postcard,0,0,896,814,Paper);
            var photoBox=Panel(postcard,0,146,848,477);
            picture=photoBox.gameObject.AddComponent<RawImage>();picture.raycastTarget=false;
            Block(postcard,-236,384,122,24,Gold,.81f,6);
            Block(postcard,248,384,122,24,Gold,.81f,-4);
            caption=Print(postcard,"",0,-142,37,InkBlue,806,TextAnchor.MiddleCenter,72,true);
            endingNote=Print(postcard,"",0,-222,23,InkBlue,828,TextAnchor.MiddleCenter,100);
            Block(postcard,0,-280,812,2,Sea,.52f);
            tertiary=Panel(shade,0,-247,667,74);
            tertiaryColor=Block(tertiary,-170,0,319,72,Orange);
            returnTint=Block(tertiary,170,0,319,72,InkBlue);
            buttonC=Print(tertiary,"",-170,2,25,White,319);
            small=Print(tertiary,"",170,2,25,Paper,319);
            resultTab=Panel(tertiary,0,0,256,72);
            Block(resultTab,0,0,256,72,Sea);
            resultKey=Print(resultTab,"",0,1,22,White,256);
            BuildAlbum();
            XR(false);
        }
        public void XR(bool on){
            if(isXR!=on){
                isXR=on;
                if(on){
                    canvas.renderMode=RenderMode.WorldSpace;canvas.transform.SetParent(g.head,false);
                    ((RectTransform)canvas.transform).sizeDelta=new Vector2(1440,900);
                    canvas.transform.localPosition=Vector3.forward*.96f;canvas.transform.localRotation=Quaternion.identity;
                    canvas.transform.localScale=Vector3.one*.00105f;
                }else{
                    canvas.transform.SetParent(null,false);canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=g.cam;canvas.planeDistance=.05f;
                }
                lastW=0;ShowScreen();
            }
            if(lastW!=g.cam.pixelWidth||lastH!=g.cam.pixelHeight){
                lastW=g.cam.pixelWidth;lastH=g.cam.pixelHeight;
                sx=on?1f:Mathf.Min(lastW/1440f,lastH/900f);
                anchor.localScale=Vector3.one*sx;
            }
        }
        void Visible(RectTransform r,bool on){if(r.gameObject.activeSelf!=on)r.gameObject.SetActive(on);}
        public void Expose(Camera lens){
            canvas.enabled=false;
            try{lens.Render();}
            finally{canvas.enabled=true;}
        }
        string Medals(){
            int n=0;for(int i=0;i<g.titles.Length;i++)if((g.records&(1<<i))!=0)n++;
            int time=PlayerPrefs.GetInt("sun.best",999);
            return "结局档案  "+n+" / "+g.titles.Length+"     ·     "+(time==999?"暂无离校纪录":"白天最快  "+time+" 秒");
        }
        public void ShowScreen(){
            bool reading=g.phase==Phase.Album;
            Visible(album,reading);
            if(reading){
                Visible(card,false);Visible(game,false);Visible(shade,false);
                PaintAlbum();return;
            }
            bookPhoto.texture=null;
            for(int i=0;i<tiles.Length;i++)tiles[i].texture=null;
            bool play=g.phase==Phase.Running;
            bool cover=g.phase==Phase.Cover;
            Visible(card,cover);Visible(game,play);Visible(shade,!play&&!cover);
            bool printed=g.Photo&&g.phase==Phase.Results;
            Visible(report,!printed);Visible(postcard,printed);
            bool results=g.phase==Phase.Results;
            Visible(resultTab,results);
            float dx=results?270:170,width=results?254:319;
            foreach(var rect in new[]{tertiaryColor.rectTransform,buttonC.rectTransform,returnTint.rectTransform,small.rectTransform}){
                rect.sizeDelta=new Vector2(width,72);
                rect.anchoredPosition=new Vector2((rect==buttonC.rectTransform||rect==tertiaryColor.rectTransform)?-dx:dx,0);
            }
            string binding=isXR?"右握把":"H";
            bookKey.text="毕业纪念册   [ "+binding+" ]";
            resultKey.text=(printed&&!g.keptPrint?"照片未保存":"纪念册")+"  [ "+binding+" ]";
            tertiary.anchoredPosition=new Vector2(0,printed?-343:-247);
            if(printed){
                picture.texture=g.classPhoto;
                caption.text="结局  "+(g.finish+1)+"    /    "+g.titles[g.finish];
                endingNote.text=g.epilogues[g.finish];
            }
            string a=isXR?"A":"回车",b=isXR?"X":"Tab";
            if(cover){
                buttonA.text="开始逃亡    [ "+a+" ]";
                buttonB.text="自由课间    [ "+b+" ]";
                buttonNight.text="熄灯查寝    [ "+(isXR?"Y":"N")+" ]";
                photoLabel.text="七秒毕业照    [ "+(isXR?"左扳机":"G")+" ]";
                titleProgress.text=Medals();
                titleFoot.text=isXR?"A 确认      X 自由模式      B 暂停":"WASD 移动     E 互动     鼠标右键 出击";
            }else if(!play){
                bool end=g.phase==Phase.Results;
                statHeadline.text=end?g.titles[g.finish]:"课 间 暂 停";
                reportTag.text=end?(g.free?"自由课间   /   演练不计入档案":"结局  "+(g.finish+1).ToString("00")+"   /   向阳大学离校回执"):g.Photo?"七秒毕业照   /   让两个过去的自己一起入镜":g.Night?"熄灯查寝   /   关灯时更难被发现，躲到墙后可以消除警戒":g.free?"自由课间   /   不限时，社团章可以保留":"18:00 前离校   /   盖章、广播、跑步或送外卖";
                statMessage.text=end?g.epilogues[g.finish]:g.Photo?
                    ("在蓝圈和红圈各留一段走位，最近七秒会自动回放。\n两人到齐后，七秒内站进金圈，或留在场外。\n"+
                    (isXR?"右扳机 留影     右握把 回起点     Y 撤回一段":"E 留影     F 回起点     Q 撤回一段     R 重开")):g.Night?
                    (isXR?"扳机互动    Y 开关手电    右握把遥控闹钟\n左握把加速    右摇杆转身    B 继续":"E 互动    Q 开关手电    F 遥控闹钟    Shift 加速\n躲开猫宿管，去 102 借把手，再从 101 翻窗。\nEsc 继续    R 重新开始    M 音效开关"):
                    (isXR?"左摇杆移动     左握把加速     右摇杆转身\n右扳机互动     右握把出击或投掷\nX 切换路线     Y 使用物品     B 继续":
                    "WASD 移动      Shift 跑      空格跳      Tab 换路线\n左键 / E 互动      右键出击或投掷      Q 使用物品\nM 音效开关       Esc 继续游戏       R 重新开始");
                statBottom.text=g.Night?("被抓 "+(3-g.lives)+" 次   ·   "+(g.answered?"第七人已答到":g.readList?"已读点名册":"未读点名册")+"     /     "+Medals()):end?("交谈 "+g.meet+" 人   ·   投掷 "+g.throws+" 次   ·   命中 "+g.hits+" 次     /     "+Medals()):Medals();
                for(int i=0;i<marks.Length;i++)marks[i].GetComponentInChildren<Image>().color=Ink((g.records&(1<<i))!=0?Sea:"968B77");
                for(int j=0;j<3;j++){
                    bool earned=(g.badges&(1<<j))!=0;
                    medals[j].text=earned?"已获章  /  "+honors[j]:"社团  /  "+clubs[j];
                    medals[j].color=Ink(earned?Sea:InkBlue);
                }
                buttonC.text=(end?"再来一局":g.Photo?"继续拍照":"继续逃亡")+"   [ "+a+" ]";
                small.text="返回首页   [ "+b+" ]";
            }
        }
        bool Inside(RectTransform t)=>!isXR && RectTransformUtility.RectangleContainsScreenPoint(t,Input.mousePosition,g.cam);
        public void Menu(bool use,bool next,bool pause,bool nightKey,bool photoKey){
            bool tap=Input.GetMouseButtonDown(0)&&!isXR;
            if(g.phase==Phase.Cover){
                bookTint.color=Ink(Inside(bookTab)?"FFECA9":Gold);
                primaryColor.color=Ink(Inside(primary)?"D03F27":Orange);
                secondaryColor.color=Ink(Inside(secondary)?"FFDA63":Paper);
                nightColor.color=Ink(Inside(nightButton)?"41588A":"25335A");
                photoColor.color=Ink(Inside(photoButton)?"075B59":Sea);
                crown.localRotation=Quaternion.Euler(0,0,4.5f+Mathf.Sin(Time.time*1.6f)*.55f);
                if(use||tap&&Inside(primary))g.Begin();
                else if(next||tap&&Inside(secondary))g.Begin(true);
                else if(nightKey||tap&&Inside(nightButton))g.BeginNight();
                else if(photoKey||tap&&Inside(photoButton))g.BeginPhoto();
                else if(!isXR&&Input.GetKeyDown(KeyCode.Escape))Application.Quit();
                return;
            }
            bool paused=g.phase==Phase.Pause;
            tertiaryColor.color=Ink(Inside(tertiaryColor.rectTransform)?"C43B26":Orange);
            if(next||tap&&Inside(small.rectTransform)||(!paused&&pause)){g.ToCover();return;}
            if(paused && Input.GetKeyDown(KeyCode.R)){g.Pause();g.RestartRound();return;}
            if(use||tap&&Inside(tertiaryColor.rectTransform)||paused&&pause){
                if(paused)g.Pause();else g.RestartRound();
            }
        }
        public void Playing(){
            bool active=g.mini!=0;
            danger.color=new Color(.95f,.16f,.07f,Mathf.Max(0,g.flash)*.28f);
            mission.text=g.goal;
            Visible(ticket,g.courses>=0&&g.DeliveryActive&&g.rush<=0);
            if(ticket.gameObject.activeSelf){
                for(int j=0;j<3;j++){
                    bool ready=j<g.courses;
                    checks[j].color=Ink(ready?Sea:j==g.courses?Gold:Paper);
                    meals[j].color=Ink(ready?White:InkBlue);
                    meals[j].text=FoodCourt.Dishes[g.order[j]];
                }
            }
            detail.text=g.via;
            int left=Mathf.CeilToInt(g.timeLeft);
            clock.text=g.free?"自由课间":((g.Night?"查寝倒计时  ":"离晚自习   ")+(left/60).ToString("00")+" : "+(left%60).ToString("00"));
            clock.color=Ink(left<45&&!g.free?"FFA85F":White);
            hearts.text=g.Night?("机会  "+g.lives+" / 3      警戒  "+Mathf.RoundToInt(g.heat*20)+"%"):"精神  "+g.lives+" / 3      处分  "+Mathf.CeilToInt(g.heat)+" / 5";
            heatFill.rectTransform.localScale=new Vector3(g.heat/5,1,1);
            tip.localRotation=Quaternion.Euler(0,0,-g.bearing);
            float dist=g.Dist(g.nextPoint);
            objective.text=(Mathf.Abs(g.bearing)>132?"回头":Mathf.Abs(g.bearing)<24?"直行":g.bearing>0?"向右":"向左")+"   "+Mathf.CeilToInt(dist)+" m";
            dialog.anchoredPosition=new Vector2(0,g.Night||g.Photo?-207:-147);
            Visible(dialog,!active&&!string.IsNullOrEmpty(g.prompt));
            hint.text=g.held!=null&&g.held.id==1&&g.Basket(g.RayNow,out _)?(isXR?"右握把":"右键")+"   /   瞄准篮筐投篮":(isXR?"扳机":"E")+"   /   "+g.prompt;
            Visible(strip,g.toastTime>0);toast.text=g.message;
            aim.enabled=!isXR&&!active;
            aim.color=Ink(!string.IsNullOrEmpty(g.prompt)?Gold:White);
            Visible(window,active);
            if(active){
                miniTitle.text=g.mini==1?"教务处   /   请把章盖在指定位置":"广播室   /   调到放学频道     "+g.success+" / 2";
                actionLine.text="红线进入绿色区域时按 "+(isXR?"扳机":"E 或左键")+"      "+(isXR?"B":"Esc")+" 取消";
                zone.sizeDelta=new Vector2(1248*g.Range,42);
                zone.anchoredPosition=new Vector2((g.Sweet-.5f)*624,0);
                needle.anchoredPosition=new Vector2((g.Needle-.5f)*624,0);
            }
            if(g.Photo){
                int countdown=Mathf.CeilToInt(g.timeLeft);
                clock.text=g.Ready?"快门   "+countdown+"  秒":g.takeCount==2?"正在回放":"已留影   "+g.takeCount+" / 2";
                clock.color=Ink(g.Ready&&countdown<=3?Gold:White);
                hearts.text="已到位 "+g.posed+" / 2     纸飞机 "+g.mailCount+" / 3";
                float progress=g.Ready?g.timeLeft/EchoTake.Window:g.takeCount==2?Mathf.Clamp01(g.passTime/Mathf.Max(.01f,g.FilmTime)):g.live.Duration/EchoTake.Window;
                heatFill.rectTransform.localScale=new Vector3(progress,1,1);
                toolbar.text=isXR?"右扳机 留影     X 换姿势     右握把 回起点     Y 撤回一段     左握把 加速     B 暂停":
                    "WASD 移动     E 留影     Tab 换姿势     F 回起点     Q 撤回一段     Shift 加速     Esc 暂停";
                swipe.text="姿势  /  "+gestures[g.gesture]+"      "+(g.Ready?(g.CurrentPad()==2?"已入镜，站稳等快门":"还没入镜！快去金圈"):g.takeCount==2?"两段走位正在同步回放":"最近七秒会被录下，试试绕去拿纸飞机");
                return;
            }
            if(g.Night){
                string alarm=!g.tucked?"待命":g.alarmCooldown>0?Mathf.CeilToInt(g.alarmCooldown)+" 秒后可用":"可用";
                toolbar.text=(isXR?"扳机 互动     Y 手电":"E 互动     Q 手电")+(g.torch.enabled?" 开":" 关")
                    +(isXR?"     右握把 闹钟":"     F 闹钟")+" "+alarm+(isXR?"     左握把 跑     B 暂停":"     Shift 跑     Esc 暂停");
                if(g.outside)toolbar.text=isXR?"左摇杆 移动     左握把 跑     Y 手电     B 暂停":"WASD 移动     Shift 跑     Q 手电     Esc 暂停";
                swipe.text=g.seen?"宿管看见你了！快躲到墙后":g.damageWait>0?"暂时安全":g.distraction>0?"103 的闹钟响了":g.heat>0?"正在消除警戒":"";
                return;
            }
            toolbar.text=g.held==null?(isXR?"扳机 互动     右握把 出击     左握把 加速     X 换路线     B 暂停":"WASD 移动      Shift 跑      E 互动      右键 出击      Tab 换路线      Esc 暂停"):
                items[g.held.id]+"     /     "+(isXR?"扳机 放下     右握把 投掷     Y ":"E 放下     右键 投掷     Q ")+tricks[g.held.id];
            swipe.text=g.shieldTimer>0?"不粘锅护盾生效":g.zoom>0?"加速中":g.damageWait>0?"记过保护中":g.heat>1.82f?"巡逻队正在查找闹事同学":"";
        }
    }
 }
}
