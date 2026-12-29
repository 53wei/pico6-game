using System.Runtime.InteropServices;
using UnityEngine;

namespace SunEscape
{
    /// <summary>
    /// WebXR uses local space, so the initial camera position can be calibrated for seated play.
    /// The parent of the head remains the locomotion root. Public button state is level-triggered.
    /// </summary>
    [DefaultExecutionOrder(-8000)]
    public sealed class SunXR : MonoBehaviour
    {
        static SunXR rig;
        static readonly float[] packet = new float[82];

        public static bool Active { get; private set; }
        public static Vector2 Move => Active ? Vector2.ClampMagnitude(new Vector2(packet[69], packet[70]), 1f) : Vector2.zero;
        public static float Turn => Active ? packet[71] : 0;
        public static bool LeftTrigger => Active && packet[72] > .5f;
        public static bool LeftGrip => Active && packet[73] > .5f;
        public static bool X => Active && packet[74] > .5f;
        public static bool Y => Active && packet[75] > .5f;
        public static bool Trigger => Active && packet[76] > .5f;
        public static bool Grip => Active && packet[77] > .5f;
        public static bool A => Active && packet[78] > .5f;
        public static bool B => Active && packet[79] > .5f;
        public static Ray Aim => Pointer(60,68);
        public static Ray LeftAim => Pointer(53,67);

        Vector3 calibration = Vector3.zero;
        static Vector3 Point(int i) => new Vector3(packet[i], packet[i+1], -packet[i+2]);
        static Quaternion Rotation(int i) => new Quaternion(-packet[i], -packet[i+1], packet[i+2], packet[i+3]);

        static Ray Pointer(int offset, int present)
        {
            if (!rig) return new Ray(Vector3.zero, Vector3.forward);
            Transform head = rig.transform;
            if (!Active || packet[present] == 0) return new Ray(head.position, head.forward);
            Vector3 p = Point(offset) + rig.calibration;
            Vector3 d = Rotation(offset+3) * Vector3.forward;
            Transform root = head.parent;
            return root ? new Ray(root.TransformPoint(p), root.TransformDirection(d)) : new Ray(p,d);
        }

        // The desktop view is blanked during immersive sessions. Keep the actual scene
        // background on both eyes, including when a player changes modes inside XR.
        public static CameraClearFlags SceneClear(Camera view)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Active && rig && view == rig.main) return rig.desktopClear;
#endif
            return view.clearFlags;
        }

        public static void SetBackground(Camera view, CameraClearFlags clear, Color color)
        {
            view.backgroundColor = color;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Active && rig && view == rig.main)
            {
                rig.desktopClear = clear;
                foreach (Camera c in rig.eye)
                {
                    c.clearFlags = clear;
                    c.backgroundColor = color;
                }
                return;
            }
#endif
            view.clearFlags = clear;
        }

        public static void Install(Camera head)
        {
            if (!head || (rig && rig.gameObject == head.gameObject)) return;
            if (rig) Destroy(rig);
            rig = head.gameObject.AddComponent<SunXR>();
#if UNITY_WEBGL && !UNITY_EDITOR
            rig.main = head;
            // Capture the gameplay anchor before the shorter cinematic menu pose is applied.
            rig.desktopPosition = head.transform.localPosition;
            // Emscripten must schedule its loop from XRSession.requestAnimationFrame.
            Application.targetFrameRate = -1;
            Application.runInBackground = true;
            SunnyXRSetup();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void SunnyXRSetup();
        [DllImport("__Internal")] static extern int SunnyXRRead([Out] float[] data);
        [DllImport("__Internal")] static extern void SunnyXRViews(int leftTexture, int rightTexture, int width, int height);

        Camera main;
        readonly Camera[] eye = new Camera[2];
        Vector3 desktopPosition;
        Quaternion desktopRotation;
        int desktopMask;
        CameraClearFlags desktopClear;

        void Update()
        {
            int state = SunnyXRRead(packet);
            if (state == 0) { Restore(); return; }
            if (state == 1) return; // no pose during a temporary loss of tracking
            if (!Active)
            {
                desktopRotation = transform.localRotation;
                desktopMask = main.cullingMask;
                desktopClear = main.clearFlags;
                calibration = desktopPosition - Point(0);
                for (int i = 0; i != 2; ++i)
                {
                    var child = new GameObject(i == 0 ? "XR Left" : "XR Right");
                    child.transform.SetParent(transform, false);
                    var c = eye[i] = child.AddComponent<Camera>();
                    c.CopyFrom(main);
                    c.stereoTargetEye = StereoTargetEyeMask.None;
                    c.depth = main.depth - 1;
                    c.allowHDR = false;
                    c.allowMSAA = false;
                    c.rect = new Rect(0, 0, 1, 1);
                }
                // Keep the tagged camera active for lookups and audio, without drawing a third view.
                main.cullingMask = 0;
                main.clearFlags = CameraClearFlags.SolidColor;
                Active = true;
            }
            int w = Mathf.Clamp((int)packet[80], 64, 2048);
            int h = Mathf.Clamp((int)packet[81], 64, 2048);
            var old = eye[0].targetTexture;
            if (!old || old.width != w || old.height != h || !old.IsCreated())
            {
                for (int i = 0; i < 2; ++i)
                {
                    ReleaseTarget(eye[i]);
                    var rt = new RenderTexture(w,h,24,RenderTextureFormat.ARGB32) { antiAliasing=1 };
                    rt.Create();
                    eye[i].targetTexture = rt;
                }
                SunnyXRViews(eye[0].targetTexture.GetNativeTexturePtr().ToInt32(),
                    eye[1].targetTexture.GetNativeTexturePtr().ToInt32(),w,h);
            }

            Vector3 center = Point(0);
            Quaternion rotation = Rotation(3);
            transform.localPosition = center + calibration;
            transform.localRotation = rotation;
            Quaternion inv = Quaternion.Inverse(rotation);
            for(int i=0;i<2;++i)
            {
                int offset = 7 + 23*i;
                Camera c = eye[i];
                c.transform.localPosition = inv * (Point(offset) - center);
                c.transform.localRotation = inv * Rotation(offset+3);
                // WebXR projection is OpenGL column-major. Unity camera space also looks down -Z.
                var projection = new Matrix4x4();
                for (int k=0;k<16;k++) projection[k]=packet[offset+7+k];
                c.projectionMatrix = projection;
            }
        }

        static void ReleaseTarget(Camera c)
        {
            var rt = c.targetTexture;
            if (!rt) return;
            c.targetTexture = null;
            rt.Release();
            Destroy(rt);
        }

        void Restore()
        {
            if (!Active || rig != this) return;
            Active = false;
            SunnyXRViews(0,0,0,0);
            foreach (Camera c in eye)
            {
                if (!c) continue;
                c.enabled=false;
                ReleaseTarget(c);
                Destroy(c.gameObject);
            }
            if (main) {
                main.cullingMask = desktopMask;
                main.clearFlags = desktopClear;
                transform.localPosition = desktopPosition;
                transform.localRotation = desktopRotation;
            }
        }
        void OnDisable() { Restore(); }
#endif
        void OnDestroy()
        {
            if (rig == this) { rig = null; Active = false; }
        }
    }
}
