using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The round-the-player minimap of the game scene. Its camera is a child of the player, so the picture used to turn with the
/// body, and the only "player symbol" was the weapon model seen from above: gone in a scope, in a vehicle and under any roof.
/// Here the picture is held north up and a real marker lies above it.
/// </summary>
[DefaultExecutionOrder(900)]      // after the player, recoil and vehicle cameras have their final pose
public sealed class MiniMap : MonoBehaviour
{
    Camera eye;
    FixedControllerPro player;
    RawImage picture;
    GameObject plate;
    MapMarker marker;
    float height;
    bool shown=true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Watch(){SceneManager.sceneLoaded-=Attach;SceneManager.sceneLoaded+=Attach;}
    static void Attach(Scene scene,LoadSceneMode mode)
    {
        foreach(var user in FindObjectsByType<FixedControllerPro>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        foreach(var camera in user.GetComponentsInChildren<Camera>(true))
        {
            if(camera.name!="MiniMapCamera"||!camera.targetTexture||camera.GetComponent<MiniMap>())continue;
            foreach(var image in FindObjectsByType<RawImage>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(image.texture!=camera.targetTexture)continue;
                var map=camera.gameObject.AddComponent<MiniMap>();
                map.eye=camera;map.player=user;map.picture=image;map.height=camera.transform.position.y-user.transform.position.y;
                var back=image.transform.parent?image.transform.parent.Find("MiniMapBG"):null;
                map.plate=back?back.gameObject:null;
                MapMarker.North(image.rectTransform,26);
                map.marker=new MapMarker(image.rectTransform,30);
                break;
            }
        }
    }
    void LateUpdate()
    {
        if(!player||!picture)return;
        // A vehicle brings its own map to the same corner; drawing both would cost a second view of the world for nothing.
        bool show=!DriveSession.MapShown;
        if(show!=shown)
        {
            shown=show;eye.enabled=show;picture.gameObject.SetActive(show);if(plate)plate.SetActive(show);
        }
        if(!show)return;
        transform.SetPositionAndRotation(player.transform.position+Vector3.up*height,Quaternion.Euler(90,0,0));
        var look=player.playerCamera;if(!look)return;
        var car=DriveSession.Car;
        marker.Turn(MapMarker.Heading(car?car.transform:look.transform),look);
    }
}
