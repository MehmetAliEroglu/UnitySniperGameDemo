using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The M map of the story missions: a live view from above, held north up, with the same arrow and view cone as every other map.
/// Operations draw their own map (OperationMap); there this class only switches the unused camera off.
/// </summary>
[DefaultExecutionOrder(900)]
public sealed class FullMapView : MonoBehaviour
{
    Camera eye;
    GameObject panel;
    FixedControllerPro player;
    MapMarker marker;
    float height;
    /// <summary>Extra camera height for worlds with tall mountains.</summary>
    public static float Lift;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Watch(){SceneManager.sceneLoaded-=Attach;SceneManager.sceneLoaded+=Attach;}
    static void Attach(Scene scene,LoadSceneMode mode)
    {
        foreach(var map in FindObjectsByType<FullMapController>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var camera=map.fullMapCamera;
            if(!camera||!map.fullMapPanel||!map.playerController||camera.GetComponent<FullMapView>())continue;
            if(OperationSession.Active){camera.enabled=false;continue;}
            foreach(var image in map.fullMapPanel.GetComponentsInChildren<RawImage>(true))
            {
                if(!camera.targetTexture||image.texture!=camera.targetTexture)continue;
                var view=camera.gameObject.AddComponent<FullMapView>();
                view.eye=camera;view.panel=map.fullMapPanel;view.player=map.playerController;
                view.height=camera.transform.position.y-view.player.transform.position.y;
                // The square picture fills a wide screen. Without this, east-west distances look longer and diagonals point wrong.
                var size=image.rectTransform.rect.size;
                if(size.y>0)camera.aspect=size.x/size.y;
                MapMarker.North(image.rectTransform,44);
                view.marker=new MapMarker(image.rectTransform,46);
                break;
            }
        }
    }
    void LateUpdate()
    {
        // The view from above is a second picture of the whole level: draw it only while somebody looks at it.
        bool open=panel&&player&&panel.activeInHierarchy;
        if(eye.enabled!=open)eye.enabled=open;
        if(!open)return;
        transform.SetPositionAndRotation(player.transform.position+Vector3.up*(height+Lift),Quaternion.Euler(90,0,0));
        var look=player.playerCamera;
        var car=DriveSession.Car;if(look)marker.Turn(MapMarker.Heading(car?car.transform:look.transform),look);
    }
}
