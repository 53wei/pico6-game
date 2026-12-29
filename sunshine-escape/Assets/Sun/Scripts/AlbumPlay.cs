using UnityEngine;

namespace SunEscape
{
    public partial class SunGame
    {
        const int Roof=Yearbook.Roof;
        readonly NegativePuzzle puzzle=new NegativePuzzle();
        Yearbook yearbook;
        Phase previousScreen;
        int page,focusTile,roundSerial;
        bool sorting,reference,stickReady,keptPrint,personalPrint;
        Texture2D albumImage;
        bool Wings=>(records&(1<<Roof))!=0;
        int PoseCount=>Wings?4:3;

        void OpenAlbum()
        {
            if(phase!=Phase.Cover && phase!=Phase.Results)return;
            previousScreen=phase;
            int first=phase==Phase.Results && finish>=0?finish:Roof;
            phase=Phase.Album;stickReady=false;
            ReadPage(first);
            ui.ShowScreen();
        }
        void ClearImage()
        {
            if(personalPrint && albumImage)Destroy(albumImage);
            personalPrint=false;albumImage=null;
        }
        void ReadPage(int number)
        {
            if(phase!=Phase.Album||number<0||number>Roof)return;
            ClearImage();
            page=number;
            sorting=reference=false;
            if(page==Roof)albumImage=Resources.Load<Texture2D>("Negative");
            else if(page>=Yearbook.First){
                albumImage=yearbook.Read(page);
                personalPrint=albumImage!=null;
            }
            audioFx.Play("paper",.6f);
            ui.PaintAlbum();
        }
        void ReplayPage()
        {
            if(phase!=Phase.Album)return;
            ClearImage();sorting=reference=false;
            if(page>=Yearbook.First)BeginPhoto();
            else if(page>=8)BeginNight();
            else{
                Begin();
                route=page>=6?3:page==1?1:page==2?2:0;
                TickRoute(0);UpdateUI();
            }
        }
        void StartPuzzle()
        {
            if(phase!=Phase.Album || !albumImage)return;
            sorting=true;reference=false;focusTile=0;
            puzzle.Deal(701+page*37+roundSerial++);
            audioFx.Play("paper");ui.PaintAlbum();
        }
        void AlbumConfirm()
        {
            if(!sorting){
                if(albumImage)StartPuzzle();
                else ReplayPage();
                return;
            }
            if(puzzle.Done){sorting=false;ui.PaintAlbum();return;}
            if(reference){reference=false;ui.PaintAlbum();return;}
            int before=puzzle.Correct;
            puzzle.Pick(focusTile);
            if(puzzle.Done){
                yearbook.NoteBest(page,puzzle.Moves);
                if(page==Roof){
                    records|=1<<Roof;
                    if(!Application.isBatchMode)PlayerPrefs.SetInt("sun.ends",records);
                }
                if(!Application.isBatchMode)PlayerPrefs.Save();
                audioFx.Play("win");
            }else audioFx.Play(puzzle.Correct>before?"stamp":puzzle.Held<0?"paper":"click",.7f);
            ui.PaintAlbum();
        }
        void AlbumAlternate()
        {
            if(!sorting){
                if(albumImage)ReplayPage();
                else ReadPage(Roof);
                return;
            }
            if(puzzle.Done){StartPuzzle();return;}
            reference=!reference;audioFx.Play("click");ui.PaintAlbum();
        }
        void AlbumBack()
        {
            if(sorting){
                if(reference)reference=false;
                else if(puzzle.Held>=0)puzzle.Drop();
                else sorting=false;
                ui.PaintAlbum();
            }else{
                ClearImage();phase=previousScreen;ui.ShowScreen();
            }
            audioFx.Play("paper",.6f);
        }
        void AlbumStep(int dx,int dy)
        {
            if(sorting&&(reference||puzzle.Done))return;
            int columns=sorting?4:5,rows=sorting?2:3;
            int index=sorting?focusTile:page;
            int target=((index/columns+dy+rows)%rows)*columns+(index%columns+columns+dx)%columns;
            if(!sorting)ReadPage(target);
            else{focusTile=target;audioFx.Play("click",.48f);ui.PaintAlbum();}
        }
        void AlbumInput(bool use,bool next,bool back)
        {
            if(back){AlbumBack();return;}
            if(next){AlbumAlternate();return;}
            if(!VR && Input.GetMouseButtonDown(0)){ui.TapAlbum();return;}
            if(use){AlbumConfirm();return;}
            int x=Key(KeyCode.LeftArrow)||Key(KeyCode.A)?-1:Key(KeyCode.RightArrow)||Key(KeyCode.D)?1:0;
            int y=Key(KeyCode.UpArrow)||Key(KeyCode.W)?-1:Key(KeyCode.DownArrow)||Key(KeyCode.S)?1:0;
            if(VR){
                var v=SunXR.Move;
                if(v.magnitude<.32f)stickReady=true;
                if(stickReady && v.magnitude>.64f){
                    if(Mathf.Abs(v.x)>Mathf.Abs(v.y))x=v.x>0?1:-1;
                    else y=v.y>0?-1:1;
                    stickReady=false;
                }
            }
            if(x!=0||y!=0)AlbumStep(x,x==0?y:0);
        }
    }
}
