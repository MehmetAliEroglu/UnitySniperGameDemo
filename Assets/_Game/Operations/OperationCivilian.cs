using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class OperationCivilian : MonoBehaviour, IDamageable
{
    public static readonly List<OperationCivilian> All=new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()=>All.Clear();
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    float hp=100;
    public bool dead=>hp<=0;
    Transform escort;
    SoldierAnimator animationDriver;
    public void Animate(GameObject model)
    {
        var clips=Resources.LoadAll<AnimationClip>("Models/Characters/Suit_Male");
        AnimationClip Find(string id)=>clips.FirstOrDefault(c=>c.name==id||c.name.EndsWith("|"+id));
        var animator=model.GetComponentInChildren<Animator>();
        if(!animator)animator=model.AddComponent<Animator>();
        SoldierAnimator.TryCreate(gameObject,animator,Find("Idle"),Find("Walk"),null,null,null,out animationDriver);
    }
    readonly Queue<Vector3> trail=new();
    Vector3 last;
    public void TakeDamage(float amount){hp-=amount;if(dead)gameObject.SetActive(false);}
    public void Follow(Transform player,Vector3 p){escort=player;last=p;}
    void Update()
    {
        if(!escort||GameTime.Paused)return;
        if((escort.position-last).sqrMagnitude>1 && trail.Count<512)
        {
            last=escort.position;
            if(Physics.Raycast(last+Vector3.up*.15f,Vector3.down,out var hit,6,~(1<<7),QueryTriggerInteraction.Ignore))
                trail.Enqueue(hit.point);
        }
        if(animationDriver)animationDriver.SetLocomotion(trail.Count>=2?3.5f:0,false);
        if(trail.Count<2)return;
        var p=trail.Peek();
        Vector3 dir=p-transform.position;dir.y=0;
        if(dir.sqrMagnitude>.005f)transform.rotation=Quaternion.LookRotation(dir);
        transform.position=Vector3.MoveTowards(transform.position,p,Time.deltaTime*4);
        if((p-transform.position).sqrMagnitude<.04f)trail.Dequeue();
    }
}
