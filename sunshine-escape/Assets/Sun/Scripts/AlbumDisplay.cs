using UnityEngine;
using UnityEngine.UI;
using static SunEscape.Art;

namespace SunEscape
{
    public partial class SunGame
    {
        partial class Display
        {
            const string Velvet="0D3042",Mint="84E7C7";
            RectTransform album,bookTab,resultTab,receipt,puzzleGrid,pageGrid,actionAlt,actionBack,actionGo,topImage;
            Image bookTint,returnTint;
            RawImage bookPhoto;
            Text bookKey,resultKey,folio,chapter,photoInfo,annotation,subject,entry,memo,stamp,headline,altKey,goKey,backKey;
            readonly RawImage[] tiles=new RawImage[8];
            readonly Image[] edges=new Image[8],fixedMark=new Image[8];
            readonly Image[] labels=new Image[15];
            readonly Text[] numbers=new Text[15];
            static readonly string[] hints={
                "隔壁教务处的章正好能盖在那条线上。","有人把下课铃锁在了广播室里。",
                "操场上有五个圈，先去找牛来同学。","鹅队长的签名有时可以省掉。",
                "被巡逻队请回去三次，会有奖励吗？","当你决定什么都不做，太阳也会下班。",
                "有份外卖的收货地址写着北门。","装满餐盒之后，试着再按一次铃。",
                "窗户在 101，把手却借给了 102。","别急着翻窗，桌上的点名册多了一行。",
                "熄灯后，试试做一个从不缺席的学生。",
                "三个位置，只有你一个人来拍照。","三封折起来的邀请函，最后一封在身后。",
                "如果按下快门的人忘了入镜呢？","把散落的八块底片拼回去。"
            };
            static readonly string[] letters={
                "我数了三遍，还是三个你。","那三封邀请函，我都收到了。","这一次，我替你按快门。"
            };

            public bool AlbumTapped()=>!isXR && Input.GetMouseButtonDown(0) &&
                Inside(g.phase==Phase.Cover?bookTab:resultTab);

            void BuildAlbum()
            {
                album=Panel(anchor,0,0,1440,900,0,"毕业纪念册");
                Block(album,0,0,3400,2200,"082330",.96f);
                Block(album,0,0,1368,826,"092131");
                Block(album,0,4,1364,822,InkBlue);
                Block(album,0,44,1364,736,Velvet);
                for(int i=0;i<34;i++){
                    float x=(i-16.5f)*39;
                    Block(album,x,392,20,11,"06212E");
                    Block(album,x,-305,20,11,"06212E");
                }
                Sun(album,-603,332,30,Gold);
                headline=Print(album,"",-254,334,36,Paper,596,TextAnchor.MiddleLeft,74);
                folio=Print(album,"",401,334,20,Gold,454,TextAnchor.MiddleRight);
                Block(album,0,289,1256,2,"446777");

                var frame=Panel(album,-212,7,856,538,-1);
                Block(frame,6,-8,856,538,"051824");
                Block(frame,0,0,856,538,Paper);
                topImage=Panel(frame,0,18,824,464);
                bookPhoto=topImage.gameObject.AddComponent<RawImage>();
                bookPhoto.raycastTarget=false;
                receipt=Panel(frame,0,18,824,464);
                Block(receipt,0,0,824,464,"FFE8B1");
                for(int i=0;i<9;i++)Block(receipt,0,-194+i*44,764,1,"CDAE74",.52f);
                Block(receipt,-317,0,2,443,"C8704B",.48f);
                Block(receipt,0,162,824,104,InkBlue);
                Sun(receipt,-348,162,30,Gold);
                subject=Print(receipt,"",36,164,32,Paper,654,TextAnchor.MiddleLeft);
                entry=Print(receipt,"",54,22,22,InkBlue,704,TextAnchor.MiddleLeft,176);
                var seal=Panel(receipt,236,-147,244,71,7);
                Block(seal,0,0,244,71,Orange);
                Block(seal,0,0,238,65,"FFE8B1");
                stamp=Print(seal,"",0,1,26,Orange,235);
                Block(frame,-244,253,122,26,Gold,.80f,5);
                Block(frame,259,252,118,25,Gold,.83f,-5);
                photoInfo=Print(frame,"",0,-236,20,InkBlue,804,TextAnchor.MiddleLeft,68);
                puzzleGrid=Panel(album,-212,19,848,478);
                for(int i=0;i<8;i++){
                    var cell=Panel(puzzleGrid,(i%4-1.5f)*214,(.5f-i/4)*242,212,240);
                    edges[i]=Block(cell,0,0,212,240,Paper);
                    var tile=Panel(cell,0,0,202,230);
                    tiles[i]=tile.gameObject.AddComponent<RawImage>();
                    tiles[i].raycastTarget=false;
                    fixedMark[i]=Block(cell,78,92,29,29,Sea,1,0,true);
                    Block(fixedMark[i].transform,-5,-2,3,9,White,1,44);
                    Block(fixedMark[i].transform,3,1,3,16,White,1,-39);
                }

                var sidebar=Panel(album,447,3,372,524);
                Block(sidebar,0,0,372,524,"10384A");
                Block(sidebar,0,228,372,68,Gold);
                chapter=Print(sidebar,"",0,230,24,InkBlue,352);
                annotation=Print(sidebar,"",0,144,24,Paper,344,TextAnchor.MiddleCenter,98);
                pageGrid=Panel(sidebar,0,0,345,177);
                for(int i=0;i<15;i++){
                    var tag=Panel(pageGrid,(i%5-2)*67,(1-i/5)*60,58,49);
                    labels[i]=Block(tag,0,0,58,49,InkBlue);
                    numbers[i]=Print(tag,"",0,1,23,White,58);
                }
                memo=Print(sidebar,"",0,-171,19,Mint,350,TextAnchor.MiddleCenter,134);

                actionBack=Panel(album,-493,-363,278,61);
                Block(actionBack,0,0,278,61,Velvet);
                backKey=Print(actionBack,"",0,2,22,Paper,270);
                actionAlt=Panel(album,-138,-363,392,61);
                Block(actionAlt,0,0,392,61,Paper);
                altKey=Print(actionAlt,"",0,2,22,InkBlue,387);
                actionGo=Panel(album,355,-363,554,61);
                Block(actionGo,0,0,554,61,Orange);
                goKey=Print(actionGo,"",0,2,24,White,540);
                album.gameObject.SetActive(false);
            }

            public void PaintAlbum()
            {
                var p=g.puzzle;
                int n=g.page,best=g.yearbook.Best(n);
                bool done=g.sorting&&p.Done,play=g.sorting&&!done,grid=play&&!g.reference;
                bool saved=(g.records&(1<<n))!=0,has=g.albumImage!=null;
                string confirm=isXR?"A":"回车",back=isXR?"B":"Esc",alt=isXR?"X":"Tab";
                string section=n<8?"白天逃亡":n<11?"熄灯查寝":n==Roof?"摄影社来信":"七秒毕业照";
                string pageNumber=(n+1).ToString("00");
                string record=best==0?"最少步数待记录":"个人最佳  "+best+"  步";
                Visible((RectTransform)topImage.parent,!grid);
                Visible(topImage,has);Visible(receipt,!has);
                Visible(pageGrid,!g.sorting);Visible(puzzleGrid,grid);
                headline.text=play?"底片修复室":done?"底片已复原":"向阳大学   /   毕业纪念册";
                folio.text=play?"第  "+pageNumber+"  张     /     "+record:Medals();
                chapter.text="NO. "+pageNumber+"    /    "+section;
                bool caption=has&&saved&&!g.sorting;
                topImage.anchoredPosition=new Vector2(0,caption?29:18);
                topImage.localScale=Vector3.one*(caption?.946f:1);
                photoInfo.rectTransform.anchoredPosition=new Vector2(0,caption?-222:-236);
                photoInfo.fontSize=caption?18:20;
                bookPhoto.texture=g.albumImage;
                for(int i=0;i<tiles.Length;i++)tiles[i].texture=g.albumImage;
                if(!g.sorting){
                    memo.rectTransform.anchoredPosition=new Vector2(0,-171);
                    for(int i=0;i<15;i++){
                        bool got=(g.records&(1<<i))!=0;
                        labels[i].color=Ink(i==n?Gold:got?Sea:"234F60");
                        numbers[i].text=(i+1).ToString("00");
                        numbers[i].color=Ink(i==n?Velvet:got?White:"BDD0C8");
                    }
                    annotation.text=saved?g.titles[n]:n==Roof?"第十五张底片":"尚未解锁";
                    memo.text=(isXR?"左摇杆":"方向键")+"  选页    绿色  已解锁\n\n"+
                        (has?record+"\n"+(n==Roof?(saved?"已解锁新姿势「起飞」":"拼好照片，解锁新姿势"):"本页保留最近一次合影"):
                        n>=Yearbook.First?"再拍一张存入本页":"按确认键进入对应路线");
                    photoInfo.text=caption?g.epilogues[n]:n==Roof?"摄影社留影    /    那天，相机架在了天台上。":
                        has?"我的毕业照    /    "+g.titles[n]+"      ·      本地留存":section+"    /    向阳大学学生处      ·      第 "+pageNumber+" 号";
                    if(!has){
                        subject.text=saved?g.titles[n]:"下一份线索";
                        entry.text=saved?g.epilogues[n]:hints[n];
                        stamp.text=saved?"已   归   档":"待   解   锁";
                    }
                    goKey.text=(has?"开始拼图":n>=11?"去拍毕业照":n>=8?"去宿舍":"去白天挑战")+"     [ "+confirm+" ]";
                    altKey.text=(has?"去拍毕业照":"跳到第 15 页")+"    [ "+alt+" ]";
                    backKey.text="返回   [ "+back+" ]";
                    return;
                }
                if(done){
                    annotation.text=n==Roof?g.titles[n]:"修复成功";
                    memo.rectTransform.anchoredPosition=Vector2.zero;
                    memo.text=(n==Roof?"背面原本写着\n「摄影师不计入人数」\n\n六种笔迹，每人补了一个字\n\n我 们 等 你 入 镜\n\n已解锁新姿势「起飞」":
                        "07 在照片背后写道\n\n"+letters[n-Yearbook.First]+"\n\n"+record);
                    photoInfo.text="第 "+pageNumber+" 张底片      /      "+p.Moves+" 步复原      ·      "+(p.Moves==7?"完美，已经不能更少了":record);
                    goKey.text="返回纪念册    [ "+confirm+" ]";
                    altKey.text="再拼一次    [ "+alt+" ]";
                    backKey.text="返回   [ "+back+" ]";
                    return;
                }
                for(int i=0;i<8;i++){
                    int id=p[i];
                    tiles[i].uvRect=new Rect((id%4)*.25f,id<4?.5f:0,.25f,.5f);
                    edges[i].color=Ink(p.Held==i?Orange:i==g.focusTile?Gold:id==i?Mint:InkBlue);
                    Visible(fixedMark[i].rectTransform,id==i);
                }
                annotation.text="归位   "+p.Correct+" / 8      交换   "+p.Moves+" 次";
                memo.rectTransform.anchoredPosition=Vector2.zero;
                memo.text=g.reference?"这是完整的照片。\n\n记住人物和横幅的位置，\n再回到底片。":
                    "先选一块，再选另一块交换。\n\n"+(isXR?"左摇杆  移动黄框":"方向键移到目标，或点击底片")+
                    "\n红框  已拿起     绿勾  已归位\n\n"+(p.Held>=0?"再选同一块可以放下。":"最少只要七步。");
                photoInfo.text="参考原图    /    第 "+pageNumber+" 张";
                goKey.text=(g.reference?"继续拼图":p.Held<0?"拿起底片":p.Held==g.focusTile?"放下底片":"交换两块底片")+"    [ "+confirm+" ]";
                altKey.text=(g.reference?"收起原图":"查看原图")+"    [ "+alt+" ]";
                backKey.text=(g.reference?"收起":p.Held>=0?"放下":"退出拼图")+"   [ "+back+" ]";
            }

            public void TapAlbum()
            {
                if(Inside(actionBack)){g.AlbumBack();return;}
                if(Inside(actionGo)){g.AlbumConfirm();return;}
                if(Inside(actionAlt)){g.AlbumAlternate();return;}
                if(!g.sorting){
                    for(int i=0;i<labels.Length;i++)if(Inside(labels[i].rectTransform)){g.ReadPage(i);return;}
                    if(g.albumImage&&Inside(topImage))g.StartPuzzle();
                }else if(!g.puzzle.Done&&!g.reference){
                    for(int i=0;i<8;i++)if(Inside(edges[i].rectTransform)){
                        g.focusTile=i;g.AlbumConfirm();return;
                    }
                }
            }
        }
    }
}
