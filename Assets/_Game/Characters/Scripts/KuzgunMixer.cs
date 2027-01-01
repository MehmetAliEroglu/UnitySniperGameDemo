using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Two live inputs, even though the shared FBX contains 36 takes.
public sealed class KuzgunMixer
{
    public static readonly string[] Required = ("RifleIdle RelaxedIdle RifleWalk RifleRun Sprint WalkBackward StrafeLeft StrafeRight " +
        "RifleAim RifleFire Reload CrouchIdle CrouchWalk ProneIdle ProneMovement StandToCrouch CrouchToStand CoverEnter " +
        "CoverIdle CoverPeek CoverExit Alert LookAround RadioCall HitReaction DeathToRagdoll SniperIdle SniperWalk " +
        "SniperCrouch SniperProne SniperAim SniperReload SniperObservation ProneToCrouch EliteObservation MasterObservation").Split(' ');

    public static string Key(AnimationClip clip) => clip.name.Substring(clip.name.LastIndexOf('|') + 1);
    public static bool Complete(AnimationClip[] clips)
    {
        if (clips == null || clips.Length != Required.Length) return false;
        for (int i=0;i<clips.Length;i++)
            if (!clips[i] || clips[i].length <= 0 || clips[i].legacy || Key(clips[i]) != Required[i]) return false;
        return true;
    }

    readonly Dictionary<string,AnimationClip> bank = new Dictionary<string,AnimationClip>();
    readonly SoldierBrain owner;
    readonly PlayableGraph graph;
    readonly AnimationMixerPlayable mixer;
    readonly string observation;
    readonly AnimationClipPlayable[] channels = new AnimationClipPlayable[2];
    string action, current;
    int active;
    float blend, remaining, phase;
    readonly float[] strides = new float[2];
    readonly float[] durations = new float[2];
    readonly string[] keys = new string[2];
    readonly float modelScale;
    readonly Sole[] soles = new Sole[2];
    bool checkFeet;

    // Cache the heel and toe profile in each ankle's bind space. The boot is
    // weighted to Foot, so rotating Toe alone cannot keep the tread above ground.
    sealed class Sole
    {
        readonly Transform ankle;
        readonly Vector3[] hull;
        public Sole(Transform bone, Transform root, float scale)
        {
            ankle = bone;
            Vector3 Local(float y, float z) =>
                bone.InverseTransformVector((-root.forward * y + root.up * z) * scale);
            hull = new[] {
                Local(.0766f,-.09f), Local(-.13245f,-.09f), Local(-.14748f,-.08995f),
                Local(-.162525f,-.088717f), Local(-.181828f,-.085577f),
                Local(-.192948f,-.082913f), Local(-.1966f,-.081902f), Local(-.2025f,-.0767f)
            };
        }

        public void LiftIfNeeded(float floor)
        {
            float bottom = floor;
            foreach (Vector3 point in hull) bottom = Mathf.Min(bottom, ankle.TransformPoint(point).y);
            if (bottom >= floor || floor-bottom > .10f) return;
            var shin = ankle.parent;
            var thigh = shin.parent;
            Vector3 upper = shin.position-thigh.position;
            Vector3 lower = ankle.position-shin.position;
            Vector3 target = ankle.position + Vector3.up * (floor-bottom+.0003f);
            Vector3 line = target-thigh.position;
            float d = line.magnitude;
            if (d < .001f || d >= upper.magnitude+lower.magnitude) return;
            Vector3 bend = Vector3.ProjectOnPlane(upper,line);
            if (bend.sqrMagnitude < 1e-8f) return;
            float along = (d*d + upper.sqrMagnitude-lower.sqrMagnitude)/(2*d);
            float height = Mathf.Sqrt(Mathf.Max(0,upper.sqrMagnitude-along*along));
            Quaternion rotation = ankle.rotation;
            thigh.rotation = Quaternion.FromToRotation(upper,line.normalized*along+bend.normalized*height) * thigh.rotation;
            shin.rotation = Quaternion.FromToRotation(ankle.position-shin.position,target-shin.position) * shin.rotation;
            ankle.rotation = rotation;
        }
    }

    public void AfterPose()
    {
        if (!checkFeet) return;
        foreach (var sole in soles) sole?.LiftIfNeeded(owner.transform.position.y);
    }
    bool low, inCover;
    Vector3 previous;

    public KuzgunMixer(PlayableGraph graph, SoldierBrain owner, KuzgunVisual look)
    {
        this.graph = graph;
        this.owner = owner;
        previous = owner.transform.position;
        // Setup scales the commander's common rig by 1.028 before spawning it.
        modelScale = (look.outfit == "Commander" ? 1.028f : 1f) * Mathf.Abs(owner.transform.lossyScale.z);
        foreach (Transform bone in look.animator.GetComponentsInChildren<Transform>())
            if (bone.name == "Foot.L" || bone.name == "Foot.R")
                soles[bone.name == "Foot.L" ? 0 : 1] = new Sole(bone,owner.transform,modelScale);
        observation = look.outfit == "MasterSniper" ? "MasterObservation" :
                      look.outfit == "EliteSniper" ? "EliteObservation" : "SniperObservation";
        foreach (var clip in look.clips) bank.Add(Key(clip), clip);
        // Dünya Kurucu'nun iş hareketleri: aynı iskelet, ayrı dosya. Yoksa asker normal durur.
        foreach (var clip in KitSoldier.Tasks) if (clip && !clip.legacy && !bank.ContainsKey(Key(clip))) bank.Add(Key(clip), clip);
        look.animator.applyRootMotion = false;
        // The bones also drive live hitboxes and eyes, including off camera.
        look.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        mixer = AnimationMixerPlayable.Create(graph, 2);
        AnimationPlayableOutput.Create(graph, "Kuzgun", look.animator).SetSourcePlayable(mixer);
        Switch(owner.IsSniper ? "SniperIdle" : "RifleIdle");
        channels[active].SetTime(Mathf.Repeat(previous.z * .27f, bank[current].length));
        blend = 1;
        mixer.SetInputWeight(active, 1);
    }

    // Metres per complete left/right cycle on the unscaled rig (gait.py).
    static float Stride(string key)
    {
        switch (key)
        {
            case "RifleWalk": return 1.50f;
            case "SniperWalk": return 1.44f;
            case "RifleRun": return 2.80f;
            case "Sprint": return 2.52f;
            case "CrouchWalk": return 1.10f;
            case "WalkBackward": return 1.17f;
            case "StrafeLeft": case "StrafeRight": return .74f;
            default: return 0f;
        }
    }

    static bool Rest(string key) => key == "RifleIdle" || key == "SniperIdle" || key == "RelaxedIdle";

    void Switch(string key)
    {
        int old = 1 - active;
        if (blend < 1 && keys[old] == key && (strides[active] > 0 || strides[old] > 0)
            && remaining <= 0)
        {
            // Reversing a locomotion fade must not restart either clip.
            active = old;
            current = key;
            blend = 1 - blend;
            return;
        }
        if (blend >= .5f || !channels[old].IsValid() || (strides[active] == 0 && Stride(key) == 0))
            active = old;
        if (channels[active].IsValid())
        {
            graph.Disconnect(mixer, active);
            graph.DestroyPlayable(channels[active]);
        }
        channels[active] = AnimationClipPlayable.Create(graph, bank[key]);
        channels[active].SetApplyFootIK(false);
        keys[active] = key;
        durations[active] = bank[key].length;
        strides[active] = Stride(key) * modelScale;
        if (strides[active] > 0)
        {
            // A single phase drives both legs. Pose sampling never translates the owner.
            channels[active].SetSpeed(0);
            if (strides[1-active] == 0) phase = 0;
        }
        graph.Connect(channels[active], 0, mixer, active);
        current = key;
        blend = 0;
    }

    // For scripted visual events. Never emits game actions or root motion.
    public bool Play(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        if (owner.IsSniper)
        {
            if (key == "Reload") key = "SniperReload";
            if (key == "ProneIdle") key = "SniperProne";
        }
        if (!bank.TryGetValue(key, out var clip)) return false;
        if (remaining > 0 && action == "HitReaction" && key != action) return false;
        action = key;
        remaining = clip.length;
        if (current == key) channels[active].SetTime(0);
        return true;
    }

    string Choose(float speed, Vector3 delta)
    {
        if (remaining > 0) return action;
        bool sniper = owner.IsSniper;
        if (owner.TaskPose != null && bank.ContainsKey(owner.TaskPose)) return owner.TaskPose;
        if (sniper && owner.Prone) return "SniperProne";
        if (low)
        {
            if (speed > .1f) return "CrouchWalk";
            return sniper ? "SniperCrouch" : inCover ? "CoverIdle" : "CrouchIdle";
        }
        if (speed > .1f)
        {
            if (delta.z < -Mathf.Abs(delta.x)) return "WalkBackward";
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.z)*1.4f) return delta.x < 0 ? "StrafeLeft" : "StrafeRight";
            if (speed > 2.5f) return owner.IsAssaulting ? "Sprint" : "RifleRun";
            return sniper ? "SniperWalk" : "RifleWalk";
        }
        if (owner.IsAimingAtPlayer) return "SniperAim";
        if (owner.IsPeeking) return "CoverPeek";
        if (sniper) return owner.CurrentState == SoldierBrain.State.Patrol ? "SniperIdle" : observation;
        if (owner.IsCallingAlarm) return "RadioCall";
        switch (owner.CurrentState)
        {
            case SoldierBrain.State.Combat: return "RifleAim";
            case SoldierBrain.State.Alert: return "Alert";
            case SoldierBrain.State.Suspicious: return "LookAround";
            default: return owner.IsVip ? "RelaxedIdle" : "RifleIdle";
        }
    }

    public void Tick(float speed, bool crouching, float dt)
    {
        Vector3 pos = owner.transform.position;
        Vector3 delta = owner.transform.InverseTransformDirection(pos - previous);
        previous = pos;
        if (low != crouching && !owner.IsPeeking &&
            (remaining <= 0 || action == "CoverEnter" || action == "StandToCrouch" || action == "CoverExit" || action == "CrouchToStand"))
            Play(crouching ? (owner.IsInCoverPose ? "CoverEnter" : "StandToCrouch") : (inCover ? "CoverExit" : "CrouchToStand"));
        inCover = owner.IsInCoverPose;
        low = crouching;
        // Move() can clamp the last step or block movement altogether. Use the
        // distance actually covered in the horizontal plane, ignoring slopes.
        float distance = new Vector2(delta.x,delta.z).magnitude;
        if (dt <= 0f) return;
        if (distance > Mathf.Max(.65f,owner.runSpeed * dt * 1.6f)) distance = 0; // teleport
        string next = Choose(distance > .00001f ? speed : 0f,delta);
        if (current != next) Switch(next);
        var node = channels[active];
        float duration = bank[current].length;
        if (strides[active] == 0 && remaining <= 0 && node.GetTime() >= duration)
            node.SetTime(node.GetTime() % duration);

        int fading = 1 - active;
        bool changingGait = strides[active] > 0 && strides[fading] > 0;
        bool toRest = strides[fading] > 0 && Rest(current);
        bool locomotion = changingGait || toRest || (strides[active] > 0 && Rest(keys[fading]));
        float rate = locomotion ? 1f / (changingGait ? .267f : toRest ? .30f : .21f)
                                : remaining > 0 ? 14f : 7f;
        blend = Mathf.MoveTowards(blend,1,dt * rate);
        float weight = locomotion ? Mathf.SmoothStep(0,1,blend) : blend;
        checkFeet = blend < 1 && locomotion;
        if (toRest)
        {
            if (blend < 1) node.SetTime(0);
            node.SetSpeed(blend < 1 ? 0 : 1);
        }
        if (strides[active] > 0)
        {
            float stride = changingGait ? Mathf.Lerp(strides[fading],strides[active],weight) : strides[active];
            phase = Mathf.Repeat(phase + distance / stride,1);
            node.SetTime(phase * durations[active]);
            if (changingGait && blend < 1)
                channels[fading].SetTime(phase * durations[fading]);
        }
        mixer.SetInputWeight(active,weight);
        mixer.SetInputWeight(fading,1-weight);
        remaining -= dt;
    }
}
