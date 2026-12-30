using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Ölüm anında kapanmaması gereken bileşenler (EnemyHealth bunları devre dışı bırakmaz, haber verir).</summary>
public interface IKeepAliveOnDeath
{
    void OnOwnerDied();
}

/// <summary>
/// Hazır karakter modelinin animasyonlarını Playables API ile oynatır (Animator Controller gerekmez).
/// Kuzgun askerlerinde hareketleri KuzgunMixer seçer (yürüme, koşu, siper, nişan...); aşağıdaki beş klipli düzen eski modeller içindir.
/// Idle / Walk (koşuda hızlandırılmış) / Shoot / Hit / Sit (siperde çömelme) arasında yumuşak geçiş yapar.
/// Ölünce vurulma pozunda donar; gövde fizikle devrilir.
/// </summary>
public class SoldierAnimator : MonoBehaviour, IKeepAliveOnDeath
{
    enum Clip { Idle, Walk, Shoot, Hit, Sit, Count }

    PlayableGraph graph;
    KuzgunMixer kuzgun;

    /// <summary>Kuzgun iskeleti için animasyon sürücüsü kurar.</summary>
    public static SoldierAnimator CreateKuzgun(SoldierBrain owner, KuzgunVisual look)
    {
        var controller = owner.gameObject.AddComponent<SoldierAnimator>();
        controller.graph = PlayableGraph.Create(owner.name + "_Kuzgun");
        controller.kuzgun = new KuzgunMixer(controller.graph, owner, look);
        controller.graph.Play();
        controller.graph.Evaluate(0);
        controller.ready = true;
        return controller;
    }

    /// <summary>Kuzgun askerine adıyla özel bir hareket oynatır (ör. "Reload"). Eski modellerde etkisizdir.</summary>
    public bool PlayVisual(string clipName) => !dead && kuzgun != null && kuzgun.Play(clipName);

    AnimationMixerPlayable mixer;
    readonly AnimationClipPlayable[] playables = new AnimationClipPlayable[(int)Clip.Count];
    readonly AnimationClip[] clips = new AnimationClip[(int)Clip.Count];
    readonly float[] weights = new float[(int)Clip.Count];

    float moveSpeed;
    bool crouched, dead;
    float shootTimer, hitTimer, deathTimer;
    bool ready;

    /// <summary>Yürüme animasyonunun doğal hızı (m/s).</summary>
    const float WalkAnimSpeed = 1.5f;

    public static bool TryCreate(GameObject owner, Animator animator, AnimationClip idle, AnimationClip walk,
                                 AnimationClip shoot, AnimationClip hit, AnimationClip sit, out SoldierAnimator result)
    {
        result = null;
        if (!animator || !idle || !walk) return false;
        result = owner.AddComponent<SoldierAnimator>();
        result.Init(animator, idle, walk, shoot ? shoot : idle, hit ? hit : idle, sit ? sit : idle);
        return true;
    }

    void Init(Animator animator, AnimationClip idle, AnimationClip walk, AnimationClip shoot, AnimationClip hit, AnimationClip sit)
    {
        clips[(int)Clip.Idle] = idle;
        clips[(int)Clip.Walk] = walk;
        clips[(int)Clip.Shoot] = shoot;
        clips[(int)Clip.Hit] = hit;
        clips[(int)Clip.Sit] = sit;

        animator.applyRootMotion = false;
        // Ekranda olmasa da kemikler güncellensin: kemikler isabet kutusu ve göz noktasıdır, siperde
        // eğilen asker kameradan çıkınca ayakta kalmış gibi davranıyordu
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        graph = PlayableGraph.Create(name + "_Anim");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var output = AnimationPlayableOutput.Create(graph, "Animation", animator);
        mixer = AnimationMixerPlayable.Create(graph, (int)Clip.Count);
        output.SetSourcePlayable(mixer);

        for (int i = 0; i < (int)Clip.Count; i++)
        {
            playables[i] = AnimationClipPlayable.Create(graph, clips[i]);
            playables[i].SetApplyFootIK(false);
            graph.Connect(playables[i], 0, mixer, i);
            mixer.SetInputWeight(i, 0f);
        }
        weights[(int)Clip.Idle] = 1f;
        mixer.SetInputWeight((int)Clip.Idle, 1f);
        // Herkes aynı karede adım atmasın
        playables[(int)Clip.Idle].SetTime(Random.value * idle.length);
        playables[(int)Clip.Walk].SetTime(Random.value * walk.length);

        graph.Play();
        ready = true;
    }

    void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }

    // =====================================================================
    public void SetLocomotion(float speed, bool isCrouched)
    {
        moveSpeed = speed;
        crouched = isCrouched;
    }

    public void TriggerShoot()
    {
        if (!ready || dead) return;
        if (kuzgun != null) { kuzgun.Play("RifleFire"); return; }
        shootTimer = Mathf.Min(0.6f, clips[(int)Clip.Shoot].length);
        playables[(int)Clip.Shoot].SetTime(0.0);
    }

    public void TriggerHit()
    {
        if (!ready || dead) return;
        if (kuzgun != null) { kuzgun.Play("HitReaction"); return; }
        hitTimer = Mathf.Min(0.5f, clips[(int)Clip.Hit].length);
        playables[(int)Clip.Hit].SetTime(0.0);
    }

    /// <summary>Ragdoll devreye girerken: animasyonu anında durdur ki kemikleri fizik sürsün.</summary>
    public void StopForRagdoll()
    {
        dead = true;
        deathTimer = 0f;
        if (graph.IsValid() && graph.IsPlaying()) graph.Stop();
    }

    public void OnOwnerDied()
    {
        if (kuzgun != null || GetComponent<Ragdoll>()) { StopForRagdoll(); return; }
        if (!ready || dead) return;
        dead = true;
        deathTimer = 0.18f;
        playables[(int)Clip.Hit].SetTime(0.05);
        for (int i = 0; i < weights.Length; i++) weights[i] = i == (int)Clip.Hit ? 1f : 0f;
        ApplyWeights();
    }

    // İki hareket arasında geçerken taban kısa süre yere girebilir: grafik kemikleri yazdıktan sonra düzeltilir
    void LateUpdate()
    {
        if (ready && !dead) kuzgun?.AfterPose();
    }

    void Update()
    {
        if (!ready || !graph.IsValid()) return;
        float dt = Time.deltaTime;

        if (dead)
        {
            // Vurulma pozunda dondur: grafik durunca kemikler son pozda kalır
            deathTimer -= dt;
            if (deathTimer <= 0f && graph.IsPlaying()) graph.Stop();
            return;
        }

        if (kuzgun != null) { kuzgun.Tick(moveSpeed, crouched, dt); return; }

        // Hedef klip (eski modeller)
        Clip target;
        if (hitTimer > 0f) { hitTimer -= dt; target = Clip.Hit; }
        else if (shootTimer > 0f) { shootTimer -= dt; target = Clip.Shoot; }
        else if (crouched) target = Clip.Sit;
        else if (moveSpeed > 0.1f) target = Clip.Walk;
        else target = Clip.Idle;

        // Yürüme hızı hareket hızına uyar (koşu = hızlandırılmış yürüyüş)
        playables[(int)Clip.Walk].SetSpeed(Mathf.Clamp(moveSpeed / WalkAnimSpeed, 0.6f, 2.2f));

        // Döngü ve tutma
        Loop(Clip.Idle);
        Loop(Clip.Walk);
        Hold(Clip.Sit);
        Hold(Clip.Shoot);
        Hold(Clip.Hit);

        float blend = 1f - Mathf.Exp(-(target == Clip.Shoot || target == Clip.Hit ? 18f : 8f) * dt);
        float sum = 0f;
        for (int i = 0; i < weights.Length; i++)
        {
            weights[i] = Mathf.Lerp(weights[i], i == (int)target ? 1f : 0f, blend);
            sum += weights[i];
        }
        if (sum > 0.0001f) for (int i = 0; i < weights.Length; i++) weights[i] /= sum;

        if (target == Clip.Sit && weights[(int)Clip.Sit] < 0.05f) playables[(int)Clip.Sit].SetTime(0.0);
        ApplyWeights();
    }

    void ApplyWeights()
    {
        for (int i = 0; i < weights.Length; i++) mixer.SetInputWeight(i, weights[i]);
    }

    void Loop(Clip c)
    {
        AnimationClip clip = clips[(int)c];
        double t = playables[(int)c].GetTime();
        if (clip.length > 0f && t > clip.length) playables[(int)c].SetTime(t % clip.length);
    }

    void Hold(Clip c)
    {
        AnimationClip clip = clips[(int)c];
        if (clip.length > 0f && playables[(int)c].GetTime() > clip.length - 0.02f)
            playables[(int)c].SetTime(clip.length - 0.02f);
    }
}
