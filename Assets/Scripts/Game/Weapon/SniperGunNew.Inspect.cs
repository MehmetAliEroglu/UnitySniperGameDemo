using UnityEngine;

/// <summary>I tuşu (kolda yön yukarı): tüfeği çevirip inceleme. Nişan, ateş, koşma, şarjör ve silah değiştirme incelemeyi keser.</summary>
public partial class SniperGunNew
{
    [SerializeField] KeyCode inspectKey = KeyCode.I;

    // Kameranın dikey ölçeği 2 olduğu için yatma açısı küçük tutulur: büyük açılarda model yamulur
    static readonly (float t, Vector3 pos, Vector3 rot)[] inspectKeys =
    {
        (0f, Vector3.zero, Vector3.zero),
        (0.24f, new Vector3(-0.10f, 0.03f, 0.14f), new Vector3(2f, -52f, 7f)),
        (0.44f, new Vector3(-0.09f, 0.03f, 0.15f), new Vector3(4f, -60f, 4f)),
        (0.66f, new Vector3(-0.12f, 0.02f, 0.04f), new Vector3(-2f, 14f, -8f)),
        (0.80f, new Vector3(-0.08f, 0.02f, 0.05f), new Vector3(0f, 18f, -5f)),
        (1f, Vector3.zero, Vector3.zero),
    };

    float inspect = -1f;    // 0-1; eksi: incelenmiyor

    void HandleInspect(bool cinematic)
    {
        bool busy = cinematic || !RifleReady || reloading || aimInput || Input.GetMouseButton(0) || Pad.FireHeld || (bolt && bolt.IsCycling)
                    || !boltSoundPlayed || (fpsController && fpsController.IsSprinting);
        if (busy) inspect = -1f;
        else if (inspect >= 0f)
        {
            inspect += Time.deltaTime / (1.9f + 0.12f * (weaponItem != null ? weaponItem.weight : Armory.ReferenceWeight));   // ağır silah ağır döner
            if (inspect >= 1f) inspect = -1f;
        }
        else if (Input.GetKeyDown(inspectKey) || Pad.Up) inspect = 0f;
    }

    void InspectPose(out Vector3 pos, out Vector3 rot)
    {
        pos = rot = Vector3.zero;
        if (inspect < 0f) return;
        for (int i = 1; i < inspectKeys.Length; i++)
        {
            if (inspect > inspectKeys[i].t) continue;
            var a = inspectKeys[i - 1];
            var b = inspectKeys[i];
            float t = Smooth(Mathf.InverseLerp(a.t, b.t, inspect));
            pos = Vector3.Lerp(a.pos, b.pos, t);
            rot = Vector3.Lerp(a.rot, b.rot, t);
            return;
        }
    }
}
