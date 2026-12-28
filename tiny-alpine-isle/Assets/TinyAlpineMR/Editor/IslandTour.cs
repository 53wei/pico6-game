using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TinyAlpineMR.Editor
{
    // Run in a disposable checkout with graphics, -batchmode -executeMethod and no -quit.
    [InitializeOnLoad]
    public static class IslandTour
    {
        const string Key="Isle.Tests";
        static string Folder=>Path.GetFullPath("../Checks");
        static MRTabletopInputRouter router;
        static IslandPlayer player;
        static int frame=-1;
        static IEnumerator run;
        static IslandTour(){EditorApplication.update+=Update;}
        public static void Verify()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Use a batch-mode test checkout.");
            if(File.Exists("UserSettings/tiny_alpine_mr_save.json"))throw new InvalidOperationException("Use a fresh test checkout.");
            Directory.CreateDirectory(Folder);
            EditorSceneManager.OpenScene(IslandBuild.Level);
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }
        static void Update()
        {
            if(!SessionState.GetBool(Key,false)||!Application.isPlaying||Time.frameCount<4||frame==Time.frameCount)return;
            frame=Time.frameCount;
            try
            {
                if(run==null){Time.captureFramerate=30;ShaderUtil.allowAsyncCompilation=false;run=Play();}
                if(run.MoveNext())return;
                Debug.Log("PICO2 TOUR PASSED");Finish(0);
            }
            catch(Exception ex){Debug.LogException(ex);Finish(2);}
        }
        static void Finish(int exit){SessionState.EraseBool(Key);EditorApplication.Exit(exit);}
        static void Check(bool value,string message)
        {
            if(!value)throw new Exception("FAILED "+message+" at frame "+frame);
            Debug.Log("PICO2 OK "+message);
        }
        static void Snap(string label)
        {
            var cam=Camera.main;
            var canvas=GameObject.Find("Isle field notes").GetComponent<Canvas>();
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
            cam.targetTexture=rt;
            var guide=(RectTransform)canvas.transform.GetChild(0);
            guide.localScale=Vector3.one;
            ((RectTransform)guide.GetChild(0)).anchoredPosition=new Vector2(0,342);
            ((RectTransform)guide.GetChild(1)).anchoredPosition=new Vector2(0,-334);
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=.025f;
            Canvas.ForceUpdateCanvases();
            cam.Render();RenderTexture.active=rt;
            var copy=new Texture2D(1280,800,TextureFormat.RGB24,false);
            copy.ReadPixels(new Rect(0,0,1280,800),0,0);copy.Apply();
            File.WriteAllBytes(Path.Combine(Folder,label+".png"),copy.EncodeToPNG());
            UnityEngine.Object.Destroy(copy);cam.targetTexture=null;RenderTexture.active=old;
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            RenderTexture.ReleaseTemporary(rt);
        }
        static IEnumerator Play()
        {
            router=UnityEngine.Object.FindObjectOfType<MRTabletopInputRouter>();
            player=router.GetComponent<IslandPlayer>();
            var c=router.cloudController;
            var q=router.FireflyQuest;
            var time=router.timeController;
            var mill=router.GetComponent<MRWatermillAndStreamAnimator>();
            var folk=router.villagerAgent;
            var cloud=c.GetComponent<MRInteractableTarget>();
            var pad=router.GetComponentsInChildren<MRInteractableTarget>(true);
            var pin=Array.Find(pad,t=>t.kind==MRInteractableKind.FocusLockToggle);
            Check(player&&q!=null&&pad.Length>=5,"bindings");
            for(int i=0;i<28;i++)yield return null;
            Snap("IsleDay");
            Check(!router.FirefliesUnlocked&&!router.JourneyComplete&&player.CurrentPrompt.Contains("水车"),"fresh prompt");
            router.HandleClick(pin);router.HandleBeginDrag(cloud);
            Check(!c.IsBeingDragged,"lock blocks rain");
            player.Action();Check(!router.workFocusSafeLock,"shortcut unlock");
            router.HandleBeginDrag(cloud);
            var cam=Camera.main;
            router.HandleDragScreenRay(cloud,cam.ScreenPointToRay(cam.WorldToScreenPoint(mill.wheelRotor.position)));
            router.HandleEndDrag(cloud);
            for(int i=0;i<52;i++)yield return null;
            Check(c.IsPlayerRain&&mill.CatchingRain&&q.Charge>.35f&&!q.WaitingForTap,"world drag and charging");
            Snap("IsleRain");
            for(int i=0;i<45;i++)yield return null;
            Check(q.WaitingForTap&&mill.CurrentSpeed>36,"lit path and wheel");
            player.Action();yield return null;
            Check(router.FirefliesUnlocked&&router.unlockableLanternObject.activeSelf,"unlock");
            player.Action();player.Action();yield return null;
            Check(time.IsNightOrDusk&&!q.CanInvite,"dusk waits for rain");
            for(int i=0;i<200&&c.IsRaining;i++)yield return null;
            Check(q.CanInvite,"invitation");
            player.Action();yield return null;
            Check(q.Guiding&&folk.Escorting,"escort start");
            router.HandleClick(pin);yield return null;yield return null;
            Check(!q.Guiding&&!folk.Escorting,"locked cancellation");
            player.Action();player.Action();yield return null;
            for(int i=0;i<320&&q.Step!=MRFireflyQuest.Journey.PassLight;i++)yield return null;
            Check(q.Step==MRFireflyQuest.Journey.PassLight&&folk.AtStop(6),"reached lantern after retry");
            Snap("IsleLantern");
            player.Action();yield return null;
            Check(q.Step==MRFireflyQuest.Journey.Home,"pass light");
            bool bridge=false;
            for(int i=0;i<330&&q.Guiding;i++)
            {
                if(!bridge&&Vector3.Distance(folk.transform.position,folk.islandWaypoints[4].position)<.0035f)
                {bridge=true;Snap("IsleBridge");}
                yield return null;
            }
            Check(bridge&&router.JourneyComplete&&!folk.Escorting,"crossing and arrival");
            for(int i=0;i<18;i++)yield return null;
            Snap("IsleHome");
            router.LoadState();Check(router.JourneyComplete&&router.FirefliesUnlocked,"save restore");
            Check(JsonUtility.FromJson<AlpineIslandSaveData>("{\"schemaVersion\":2,\"firefliesUnlocked\":true}").journeyComplete==false,"old save defaults");
            for(int i=0;i<250;i++)yield return null;
            player.Action();yield return null;
            Check(q.Guiding,"repeatable");
            c.TriggerRainBurst(4);yield return null;yield return null;
            Check(!q.Guiding&&!folk.Escorting&&router.JourneyComplete,"rain cancels safely");
        }
    }
}
