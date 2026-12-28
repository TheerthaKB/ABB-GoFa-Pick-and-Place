using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GoFaCell.Safety
{
    /// <summary>
    /// Plays the worker's own Walk/Run clips through its Animator (Playables, so the empty controller is left
    /// untouched). The model has no Idle clip and its bind pose is mid-stride, so a standing pose is built from
    /// the skeleton at start-up and blended in when the worker is not moving.
    /// </summary>
    public class WorkerAnimator : MonoBehaviour
    {
        public AnimationClip walkClip, runClip;
        public float walkClipSpeed = 1.3f, runClipSpeed = 2.8f;   // ground speed matching each clip
        [System.NonSerialized] public float CurrentSpeed;

        Animator animator;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable walk, run;
        Transform[] bones; Vector3[] idlePos; Quaternion[] idleRot;
        float moveWeight; double walkTime, runTime;

        void Start()
        {
            animator = GetComponent<Animator>();
            if (animator == null || walkClip == null) { Debug.LogWarning("[PredictiveSafe] Worker Animator or walk clip missing: animation disabled."); enabled = false; return; }
            if (runClip == null) runClip = walkClip;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            BuildIdlePose();

            graph = PlayableGraph.Create("WorkerLocomotion");
            var output = AnimationPlayableOutput.Create(graph, "Worker", animator);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            walk = AnimationClipPlayable.Create(graph, walkClip);
            run = AnimationClipPlayable.Create(graph, runClip);
            walk.SetSpeed(0); run.SetSpeed(0);
            graph.Connect(walk, 0, mixer, 0);
            graph.Connect(run, 0, mixer, 1);
            mixer.SetInputWeight(0, 1f);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        void Update()
        {
            if (!graph.IsValid()) return;
            float dt = Time.deltaTime;
            moveWeight = Mathf.MoveTowards(moveWeight, CurrentSpeed > 0.08f ? 1f : 0f, dt * 5f);
            float runBlend = Mathf.InverseLerp(walkClipSpeed, runClipSpeed, CurrentSpeed);
            mixer.SetInputWeight(0, 1f - runBlend);
            mixer.SetInputWeight(1, runBlend);
            if (CurrentSpeed > 0.08f)
            {
                walkTime = (walkTime + dt * Mathf.Clamp(CurrentSpeed / walkClipSpeed, 0.4f, 1.6f)) % walkClip.length;
                runTime = (runTime + dt * Mathf.Clamp(CurrentSpeed / runClipSpeed, 0.6f, 1.3f)) % runClip.length;
            }
            walk.SetTime(walkTime); run.SetTime(runTime);
        }

        void LateUpdate()   // runs after the Animator has written the clip pose
        {
            if (bones == null || moveWeight >= 0.999f) return;
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].localPosition = Vector3.Lerp(idlePos[i], bones[i].localPosition, moveWeight);
                bones[i].localRotation = Quaternion.Slerp(idleRot[i], bones[i].localRotation, moveWeight);
            }
        }

        void BuildIdlePose()
        {
            var map = new Dictionary<string, Transform>();
            var list = new List<Transform>();
            Transform hips = null;
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) { map[t.name] = t; if (t.name == "Hips") hips = t; }
            if (hips == null) return;
            list.AddRange(hips.GetComponentsInChildren<Transform>(true));
            bones = list.ToArray();
            var bindPos = new Vector3[bones.Length]; var bindRot = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) { bindPos[i] = bones[i].localPosition; bindRot[i] = bones[i].localRotation; }

            // ground height of the toes, taken from the walk clip itself
            float ground = float.MaxValue;
            for (int s = 0; s < 20; s++)
            {
                walkClip.SampleAnimation(gameObject, walkClip.length * s / 20f);
                ground = Mathf.Min(ground, LowestToe(map));
            }
            for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = bindPos[i]; bones[i].localRotation = bindRot[i]; }

            Level(map, hips, "LeftUpLeg", "RightUpLeg");
            foreach (string side in new[] { "Left", "Right" })
            {
                float x = side == "Left" ? -1f : 1f;
                Aim(map, side + "UpLeg", side + "Leg", new Vector3(0.03f * x, -1f, 0f));
                Aim(map, side + "Leg", side + "Foot", new Vector3(0f, -1f, -0.02f));
                Aim(map, side + "Foot", side + "ToeBase", new Vector3(0.1f * x, -0.55f, 0.83f));
                Aim(map, side + "Arm", side + "ForeArm", new Vector3(0.18f * x, -1f, 0f));
                Aim(map, side + "ForeArm", side + "Hand", new Vector3(0.08f * x, -1f, 0.18f));
            }
            float low = LowestToe(map);
            if (ground < float.MaxValue && low < float.MaxValue) hips.position += Vector3.up * (ground - low);

            idlePos = new Vector3[bones.Length]; idleRot = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) { idlePos[i] = bones[i].localPosition; idleRot[i] = bones[i].localRotation; }
        }

        static float LowestToe(Dictionary<string, Transform> m)
        {
            float y = float.MaxValue; Transform t;
            if (m.TryGetValue("LeftToeBase", out t)) y = Mathf.Min(y, t.position.y);
            if (m.TryGetValue("RightToeBase", out t)) y = Mathf.Min(y, t.position.y);
            return y;
        }

        /// <summary>Remove the twist/tilt of a left-right bone pair by rotating their parent.</summary>
        void Level(Dictionary<string, Transform> m, Transform parent, string left, string right)
        {
            Transform l, r;
            if (!m.TryGetValue(left, out l) || !m.TryGetValue(right, out r)) return;
            parent.rotation = Quaternion.FromToRotation(r.position - l.position, transform.right) * parent.rotation;
        }

        /// <summary>Rotate 'bone' so the direction to 'child' matches dir (in character space).</summary>
        void Aim(Dictionary<string, Transform> m, string bone, string child, Vector3 dir)
        {
            Transform b, c;
            if (!m.TryGetValue(bone, out b) || !m.TryGetValue(child, out c)) return;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, transform.TransformDirection(dir.normalized)) * b.rotation;
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
