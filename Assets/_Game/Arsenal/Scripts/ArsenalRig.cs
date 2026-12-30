using UnityEngine;
using TMPro;
using System;
using System.Collections.Generic;

// Only the new model animates here. SniperGunNew owns ADS translation and game timing.
public sealed class ArsenalRig : MonoBehaviour
{
    [Serializable] public struct Pose
    {
        public float t, mag, bolt, trigger;
        public Vector3 p, r;
        public static Pose Mix(Pose a, Pose b, float t) => new Pose {
            p = Vector3.Lerp(a.p,b.p,t), r = Vector3.Lerp(a.r,b.r,t),
            mag = Mathf.Lerp(a.mag,b.mag,t), bolt = Mathf.Lerp(a.bolt,b.bolt,t),
            trigger = Mathf.Lerp(a.trigger,b.trigger,t)
        };
    }
    [Serializable] public class Track
    {
        public string name;
        public float length;
        public Pose[] keys;
        public Pose At(float t)
        {
            for (int i = 1; i < keys.Length; i++)
            {
                Pose a = keys[i-1], b = keys[i];
                if (t <= b.t) return Pose.Mix(a,b,Mathf.SmoothStep(0,1,Mathf.InverseLerp(a.t,b.t,t)));
            }
            return keys[keys.Length-1];
        }
    }
    [Serializable] public class Library { public Track[] tracks; }
    public TextAsset actions;
    public Transform motion, eye, exit, display;
    public Transform[] magazines, bolts, triggers;
    public AudioClip fire, quiet, reload, seat, cycle, equip;
    public Material brass, smoke, spark;
    public LODGroup levels;

    readonly Dictionary<string,Track> clips = new Dictionary<string,Track>();
    Vector3[] magHome, boltHome;
    Quaternion[] triggerHome;
    float startTime, fireTime = -20, inspectTime = -20, prevAim, run, endTime = -1;
    int previousAmmo = -1;
    bool empty, wasAiming;
    TextMeshPro digits;
    ArmoryItem spec;
    ParticleSystem vapour, flare;
    Transform shell;
    Renderer shellRenderer;
    bool concealed;

    public static ArsenalRig Load(ArmoryItem item)
    {
        if (item == null || string.IsNullOrEmpty(item.model)) return null;
        var asset = Resources.Load<GameObject>("Arsenal/" + item.model);
        if (!asset) { Debug.LogError("Silah prefabı eksik. Tools > Arsenal > Kurulum menüsünü çalıştırın."); return null; }
        return Instantiate(asset).GetComponent<ArsenalRig>();
    }

    public void Mount(SniperGunNew gun, ArmoryItem item, Camera view, int layer)
    {
        spec = item;
        startTime = Time.time;
        foreach (var c in JsonUtility.FromJson<Library>(actions.text).tracks) clips.Add(c.name,c);
        magHome = Array.ConvertAll(magazines,m=>m.localPosition);
        boltHome = Array.ConvertAll(bolts,m=>m.localPosition);
        triggerHome = Array.ConvertAll(triggers,m=>m.localRotation);
        transform.rotation = view.transform.rotation;
        transform.position += view.transform.TransformPoint(.115f,-.074f,.33f) - eye.position;
        transform.SetParent(gun.transform,true);
        levels.ForceLOD(0);
        if (item.legendary)
        {
            digits = new GameObject("Counter").AddComponent<TextMeshPro>();
            digits.transform.SetParent(motion,false);
            digits.transform.SetPositionAndRotation(display.position-transform.forward*.0007f,transform.rotation);
            digits.rectTransform.sizeDelta = new Vector2(40,22);
            digits.transform.localScale = Vector3.one * .001f;
            digits.enableAutoSizing = true;
            digits.fontSizeMin = 55;
            digits.fontSizeMax = 192;
            digits.alignment = TextAlignmentOptions.Center;
            digits.color = new Color(1,.75f,.26f);
            digits.text = "--";
        }
        vapour = Effect("Haze",smoke,.42f,.038f);
        flare = Effect("Flash",spark,.045f,.058f * item.recoil);
        shell = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
        shell.name = "Casing";
        shell.SetParent(transform,false);
        Destroy(shell.GetComponent<Collider>());
        shell.localScale = new Vector3(.009f,.019f,.009f);
        shellRenderer = shell.GetComponent<Renderer>();
        shellRenderer.sharedMaterial = brass;
        shellRenderer.enabled = false;
        foreach (Transform t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        Sfx.Play2D(equip,.65f);
    }

    ParticleSystem Effect(string label,Material mat,float life,float size)
    {
        var ps = new GameObject(label).AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.transform.SetParent(transform,false);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.maxParticles = 16;
        main.startLifetime = life;
        main.startSize = size;
        main.startSpeed = life > .1f ? .36f : 2.7f;
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.radius = .006f; shape.angle = 22;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
        fade.color = g;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return ps;
    }

    public void OnShot(bool damped, Vector3 at)
    {
        inspectTime = -20;
        fireTime = Time.time;
        Sfx.Play2D(damped ? quiet : fire, damped || spec.model == "Phantom" ? .49f : .92f);
        vapour.transform.SetPositionAndRotation(at,Quaternion.LookRotation(transform.up+transform.forward));
        flare.transform.position = at;
        if (!damped && spec.model != "Phantom") flare.Emit(spec.legendary ? 7 : Mathf.CeilToInt(spec.recoil*2));
        vapour.Emit(damped ? 1 : Mathf.CeilToInt(2*spec.recoil));
    }

    public void OnReload(bool fromEmpty)
    {
        empty = fromEmpty;
        inspectTime = -20;
        Sfx.Play2D(reload,.72f);
    }

    public void Tick(SniperGunNew gun,float aim,bool sprint,bool hidden)
    {
        if (hidden != concealed)
        {
            concealed = hidden;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hidden;
        }
        float age = Time.time - startTime, shot = Time.time - fireTime;
        if (MissionManager.Instance && !MissionManager.Instance.IsPlaying && endTime < 0) endTime = Time.unscaledTime;
        if (Input.GetKeyDown(KeyCode.I) && aim == 0 && !sprint && !gun.IsReloading && !hidden && shot > .35f)
            inspectTime = Time.time;
        if (aim > 0 || sprint) inspectTime = -20;
        if (aim != prevAim) wasAiming = aim > prevAim;
        prevAim = aim;
        run = Mathf.MoveTowards(run,sprint && aim == 0 ? 1 : 0,Time.deltaTime/clips["Sprint"].length);
        Pose pose;
        if (endTime >= 0) pose = clips["Unequip"].At((Time.unscaledTime-endTime)/clips["Unequip"].length);
        else if (gun.IsReloading) pose = clips[empty?"EmptyReload":"Reload"].At(gun.ReloadProgress);
        else if (shot < clips["Fire"].length) pose = clips["Fire"].At(shot/clips["Fire"].length);
        else if (aim > 0) pose = clips[wasAiming?"AimDownSight":"AimExit"].At(wasAiming?aim:1-aim);
        else if (age < clips["Equip"].length) pose = clips["Equip"].At(age/clips["Equip"].length);
        else if (Time.time-inspectTime < clips["Inspect"].length) pose = clips["Inspect"].At((Time.time-inspectTime)/clips["Inspect"].length);
        else pose = run > 0 ? clips["Sprint"].At(run) : clips["Idle"].At(age/clips["Idle"].length%1);
        motion.localPosition = pose.p;
        motion.localRotation = Quaternion.Euler(pose.r);
        for (int i=0;i<magazines.Length;i++)
        {
            Transform m = magazines[i], b = bolts[i];
            m.localPosition = magHome[i]+m.parent.InverseTransformVector(-motion.up*(.23f*pose.mag));
            b.localPosition = boltHome[i]+b.parent.InverseTransformVector(-motion.forward*(.045f*pose.bolt));
            triggers[i].localRotation = triggerHome[i]*Quaternion.Euler(14*pose.trigger,0,0);
        }
        float dt = shot - (spec.boltAction ? .31f : .045f);
        shellRenderer.enabled = dt >= 0 && dt < .4f;
        if (shellRenderer.enabled)
        {
            shell.localPosition = new Vector3(.035f+dt*1.7f,-.035f+dt*(.85f-4.9f*dt),-.09f-dt*.4f);
            shell.localRotation = Quaternion.Euler(35+dt*720,0,75+dt*500);
        }
        if (digits)
        {
            float boot = Mathf.Clamp01(age/.6f);
            digits.transform.localScale = new Vector3(1,Mathf.SmoothStep(.02f,1,boot),1)*.001f;
            if (boot >= 1 && gun.AmmoInMagazine != previousAmmo)
            {
                previousAmmo = gun.AmmoInMagazine;
                digits.text = previousAmmo.ToString("D2");
                digits.color = previousAmmo <= 1 ? new Color(1,.22f,.08f) : new Color(1,.76f,.29f);
            }
        }
    }
}
