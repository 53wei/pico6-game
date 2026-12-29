using System;
using UnityEngine;

namespace SunEscape
{
    // Any two pieces can trade places. One cycle of eight pieces means seven swaps
    // are sufficient and necessary on every board, even after replaying a page.
    public sealed class NegativePuzzle
    {
        public const int Count=8;
        readonly int[] pieces=new int[Count];
        public int this[int i]=>pieces[i];
        public int Held {get;private set;}=-1;
        public int Moves {get;private set;}
        public int Correct {get;private set;}
        public bool Done=>Correct==Count;
        public void Deal(int seed)
        {
            var rng=new System.Random(seed);
            Held=-1;Moves=Correct=0;
            for(int i=0;i<Count;i++)pieces[i]=i;
            for(int i=Count-1;i>0;i--){
                int j=rng.Next(i);
                int item=pieces[i];pieces[i]=pieces[j];pieces[j]=item;
            }
        }

        public void Drop()=>Held=-1;
        public void Pick(int i)
        {
            if(Done||i<0||i>=Count)return;
            if(Held<0){Held=i;return;}
            if(Held!=i){
                int temp=pieces[i];pieces[i]=pieces[Held];pieces[Held]=temp;
                Moves++;Correct=0;
                for(int j=0;j<Count;j++)if(pieces[j]==j)Correct++;
            }
            Drop();
        }
    }

    // Only the game's tripod render is stored. Three bounded JPEGs fit alongside
    // the existing small preferences. Batch tests never write the player's profile.
    public sealed class Yearbook
    {
        public const int First=11, Roof=14;
        const int Width=960,Height=540,MaxBytes=135000;
        readonly bool memory;
        readonly string[] prints=new string[3];
        readonly int[] best=new int[4];
        public Yearbook(bool memoryOnly)
        {
            memory=memoryOnly;
            if(!memory)for(int i=0;i<best.Length;i++)best[i]=PlayerPrefs.GetInt("sun.steps."+i,0);
        }
        public int Best(int page)=>page>=First && page<=Roof?best[page-First]:0;
        public bool NoteBest(int page,int moves)
        {
            if(page<First||page>Roof||moves<7)return false;
            if(Best(page)>0&&Best(page)<=moves)return false;
            best[page-First]=moves;
            if(!memory)PlayerPrefs.SetInt("sun.steps."+(page-First),moves);
            return true;
        }

        public bool Keep(RenderTexture source,int page)
        {
            if(page<First||page>=Roof||!source||!source.IsCreated())return false;
            var previous=RenderTexture.active;
            RenderTexture scaled=null;
            Texture2D copy=null;
            try{
                scaled=RenderTexture.GetTemporary(Width,Height,0,RenderTextureFormat.ARGB32);
                Graphics.Blit(source,scaled);
                RenderTexture.active=scaled;
                copy=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                copy.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                copy.Apply(false,false);
                for(int quality=88;quality>=40;quality-=12){
                    byte[] bytes=copy.EncodeToJPG(quality);
                    if(bytes==null||bytes.Length>MaxBytes)continue;
                    string value=Convert.ToBase64String(bytes);
                    int slot=page-First;
                    if(memory)prints[slot]=value;
                    else PlayerPrefs.SetString("sun.print."+slot,value);
                    return true;
                }
                return false;
            }catch(Exception e){
                Debug.LogWarning("Could not archive class photo: "+e.GetType().Name);
                return false;
            }finally{
                RenderTexture.active=previous;
                if(scaled)RenderTexture.ReleaseTemporary(scaled);
                if(copy)UnityEngine.Object.Destroy(copy);
            }
        }

        public Texture2D Read(int page)
        {
            if(page<First||page>=Roof)return null;
            int slot=page-First;
            return Decode(memory?prints[slot]:PlayerPrefs.GetString("sun.print."+slot,""));
        }
        public static Texture2D Decode(string value)
        {
            if(string.IsNullOrEmpty(value)||value.Length>MaxBytes*4/3)return null;
            Texture2D picture=null;
            try{
                byte[] jpg=Convert.FromBase64String(value);
                if(jpg.Length<16||jpg[0]!=255||jpg[1]!=216||jpg[jpg.Length-2]!=255||jpg[jpg.Length-1]!=217)return null;
                picture=new Texture2D(2,2,TextureFormat.RGB24,false);
                if(picture.LoadImage(jpg,true)&&picture.width==Width&&picture.height==Height){
                    picture.wrapMode=TextureWrapMode.Clamp;
                    return picture;
                }
            }catch(Exception){ /* A missing or unreadable print can always be retaken. */ }
            if(picture)UnityEngine.Object.Destroy(picture);
            return null;
        }
    }
}
