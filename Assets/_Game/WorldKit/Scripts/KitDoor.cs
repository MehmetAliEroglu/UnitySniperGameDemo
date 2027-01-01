using UnityEngine;

/// <summary>K ile açılıp kapanan kapı.</summary>
public sealed class KitDoor : MonoBehaviour
{
    public float genislik=1.88f;
    bool open;
    Quaternion shut;
    void Awake()=>shut=transform.localRotation;
    void Update()
    {
        var cam=Camera.main;if(!cam||GameTime.Paused)return;
        float d=(transform.position+transform.right*genislik*.5f-cam.transform.position).sqrMagnitude;
        if(d<7.84f&&Input.GetKeyDown(KeyCode.K))open=!open;
        if(d<2500)transform.localRotation=Quaternion.RotateTowards(transform.localRotation,shut*Quaternion.Euler(0,open?-98:0,0),Time.deltaTime*148);
    }
}
