using UnityEngine;
using UnityEngine.Rendering;

namespace TinyAlpineMR
{
    /// <summary>引雨点灯。光点在水车蓄满后越过小桥，等玩家触碰灯座。</summary>
    public sealed class MRFireflyQuest
    {
        public const int Count = 8;
        public const float ChargeSeconds = 2.5f;
        const float FlightSeconds = 2.2f;
        public const float CelebrationSeconds = 12f;

        readonly MRTabletopInputRouter router;
        readonly MRWatermillAndStreamAnimator mill;
        readonly Transform root, slot, bridge;
        readonly Transform[] motes = new Transform[Count];
        float flightTime, rewardTime;
        bool waitForDry;
        public float Charge { get; private set; }
        public bool WaitingForTap => Charge >= 1f;
        public enum Journey { Idle, Meet, PassLight, Home, Arrival }
        public Journey Step { get; private set; }
        public bool Guiding => Step == Journey.Meet || Step == Journey.PassLight || Step == Journey.Home;
        public bool CanInvite => router.FirefliesUnlocked && router.unlockableLanternObject.activeSelf &&
            router.timeController.IsNightOrDusk && !router.cloudController.IsRaining &&
            !router.workFocusSafeLock && !WaitingForTap && router.villagerAgent != null &&
            router.villagerAgent.islandWaypoints.Length >= 8 && Step == Journey.Idle;
        float arrival;

        public bool Invite()
        {
            if (Guiding) return true;
            if (!CanInvite) return false;
            Step = Journey.Meet;
            router.villagerAgent.EscortTo(6);
            return true;
        }

        public bool HandLight()
        {
            if (!Guiding) return false;
            if (Step == Journey.PassLight)
            {
                Step = Journey.Home;
                router.villagerAgent.EscortTo(0);
            }
            return true;
        }

        void TickJourney(float dt)
        {
            if (Step == Journey.Arrival && (arrival -= dt) <= 0) Step = Journey.Idle;
            if (!Guiding) return;
            var walker = router.villagerAgent;
            if (router.workFocusSafeLock || router.cloudController.IsRaining ||
                !router.timeController.IsNightOrDusk || !router.unlockableLanternObject.activeSelf)
            {
                Step = Journey.Idle;
                walker.EndEscort();
                return;
            }
            if (Step == Journey.Meet && walker.AtStop(6)) Step = Journey.PassLight;
            if (Step == Journey.Home && walker.AtStop(0))
            {
                Step = Journey.Arrival;
                arrival = 8;
                walker.EndEscort();
                router.CompleteJourney();
            }
        }

        public MRFireflyQuest(MRTabletopInputRouter router, MRWatermillAndStreamAnimator mill)
        {
            this.router = router;
            this.mill = mill;
            root = router.transform;
            slot = router.lanternSlotIndicator.transform.parent;
            var waypoints = router.villagerAgent != null ? router.villagerAgent.islandWaypoints : null;
            if (waypoints != null && waypoints.Length > 4) bridge = waypoints[4];
            var gold = router.timeController.lampLitMat;
            Mesh mesh = MRAlpineTimeAndLightController.GetOrCreateLowPolyIcosahedronMesh();
            for (int i = 0; i < Count; i++)
            {
                var go = new GameObject("Firefly_" + i);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = gold;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                motes[i] = go.transform;
            }
        }

        public void Hide()
        {
            foreach (var mote in motes)
                if (mote && mote.gameObject.activeSelf) mote.gameObject.SetActive(false);
        }

        public bool TryLight()
        {
            if (!WaitingForTap) return false;
            Charge = 0f;
            rewardTime = CelebrationSeconds;
            waitForDry = true;
            return true;
        }

        public void Tick(float dt)
        {
            TickJourney(dt);
            var cloud = router.cloudController;
            bool unlocked = router.FirefliesUnlocked;
            bool playing = cloud.IsPlayerRain && !router.workFocusSafeLock;
            if (!playing) waitForDry = false;
            rewardTime = Mathf.Max(0, rewardTime - dt);
            if (!WaitingForTap && rewardTime <= 0 && !waitForDry)
            {
                // Automatic showers can power the wheel but cannot solve the puzzle.
                float rate = playing && mill.CatchingRain ? 1f : -.65f;
                Charge = Mathf.Clamp01(Charge + dt * rate / ChargeSeconds);
                if (WaitingForTap) flightTime = 0;
            }
            else if (WaitingForTap) flightTime += dt;

            if (router.workFocusSafeLock) { Hide(); return; }
            Vector3 hub = root.InverseTransformPoint(mill.wheelRotor.position);
            Vector3 lamp = root.InverseTransformPoint(slot.position) + Vector3.up * .019f;
            Vector3 crossing = bridge ? root.InverseTransformPoint(bridge.position) : (hub + lamp) * .5f;
            float t = Time.time;
            for (int i = 0; i < Count; i++)
            {
                float angle = i * 2f * Mathf.PI / Count;
                float pulse = .5f + .5f * Mathf.Sin(4f * t + 3f * angle);
                Vector3 ring = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 start = hub + ring * .023f + Vector3.up * .024f;
                if (Step == Journey.Home || Step == Journey.Arrival)
                {
                    float swirl = Step == Journey.Arrival ? .033f : .012f;
                    var center = Step == Journey.Home
                        ? root.InverseTransformPoint(router.villagerAgent.transform.position)
                        : root.InverseTransformPoint(router.villagerAgent.islandWaypoints[0].position);
                    var offset = ring * swirl + Vector3.up * (.018f + pulse * .017f);
                    Show(i, center + Quaternion.Euler(0, t * 88, 0) * offset, .0014f + pulse * .0011f);
                }
                else if (WaitingForTap)
                {
                    float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01((flightTime - i * .11f) / (FlightSeconds - .77f)));
                    Vector3 dest = lamp + Quaternion.Euler(0, -t * 65, 0) * ring * .014f + Vector3.up * (.004f * pulse);
                    Vector3 peak = crossing + Vector3.up * (.045f + i * .0015f);
                    Vector3 pos = Vector3.Lerp(Vector3.Lerp(start, peak, u), Vector3.Lerp(peak, dest, u), u);
                    Show(i, pos, .00165f + .0008f * pulse);
                }
                else if (rewardTime > 0 || (!playing && unlocked && router.timeController.IsNightOrDusk && router.unlockableLanternObject.activeSelf))
                {
                    float spread = Mathf.SmoothStep(0, 1, (CelebrationSeconds - rewardTime) / 2.2f);
                    Vector3 flight = new Vector3(.058f * Mathf.Cos(t * .64f + angle),
                        .013f + .015f * Mathf.Sin(t * 1.47f + i), .039f * Mathf.Sin(t * .88f + angle));
                    Show(i, lamp + Vector3.Lerp(ring * .014f, flight, spread), .0008f + .0011f * pulse);
                }
                else if (playing || Charge > 0)
                {
                    float filled = Mathf.Clamp01(Charge * Count - i);
                    Show(i, start, .0009f + pulse * .0004f + .00165f * filled);
                }
                else
                {
                    // A single drifting spark occasionally shows the way. No HUD or extra collider.
                    float u = Mathf.Repeat(t, 7f) / 2.4f;
                    if (!unlocked && i == 0 && u < 1f)
                        Show(i, Vector3.Lerp(root.InverseTransformPoint(cloud.transform.position) - Vector3.up * .018f,
                            hub + Vector3.up * .023f, u), Mathf.Sin(u * Mathf.PI) * .0027f);
                    else if (motes[i].gameObject.activeSelf) motes[i].gameObject.SetActive(false);
                }
            }
        }

        void Show(int i, Vector3 position, float size)
        {
            Transform mote = motes[i];
            mote.localPosition = position;
            mote.localScale = Vector3.one * Mathf.Max(.0001f, size);
            if (!mote.gameObject.activeSelf) mote.gameObject.SetActive(true);
        }
    }
}
