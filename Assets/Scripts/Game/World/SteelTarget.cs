using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Atış poligonu çelik hedefi: çerçeveye asılı silüet plaka (gövde + kafa). Vurulunca sallanır, turuncu
/// parlar ve "çın" sesi mesafeye göre gecikmeli gelir (ses ~343 m/s). İsabet noktası olayla bildirilir.
/// </summary>
public class SteelTarget : MonoBehaviour, IImpactReceiver
{
    /// <summary>(hedef, isabet, kafa mı, bölge merkezine uzaklık cm, merminin kat ettiği yol)</summary>
    public static event Action<SteelTarget, RaycastHit, bool, float, float> Hit;

    public float distance;
    Transform hinge;
    Renderer[] plateRenderers;
    MaterialPropertyBlock block;
    float swingAngle, swingVelocity, flash;
    static readonly Color PlateColor = new Color(0.86f, 0.86f, 0.84f);
    static readonly Color FlashColor = new Color(1f, 0.55f, 0.15f);

    /// <summary>
    /// Hedefi kurar. basePos: zemin noktası, awayFromShooter: atıcıdan hedefe yön (plaka atıcıya döner),
    /// scale: plaka büyüklüğü (uzak hedefler büyür), distance: tabelada yazan mesafe.
    /// </summary>
    public static SteelTarget Build(Transform parent, Vector3 basePos, Vector3 awayFromShooter, float scale, float distance, bool sign = true)
    {
        var root = new GameObject($"SteelTarget_{Mathf.RoundToInt(distance)}m");
        root.transform.SetParent(parent, false);
        awayFromShooter.y = 0f;
        root.transform.SetPositionAndRotation(basePos, Quaternion.LookRotation(awayFromShooter.normalized, Vector3.up));
        var target = root.AddComponent<SteelTarget>();
        target.distance = distance;

        Color frame = new Color(0.18f, 0.18f, 0.19f);
        float top = 2.3f * scale;
        float halfW = 0.42f * scale;
        foreach (float side in new[] { -1f, 1f })
            Part(root.transform, PrimitiveType.Cube, new Vector3(side * halfW, top * 0.5f, 0.05f), new Vector3(0.08f * scale, top, 0.08f * scale), frame, true);
        Part(root.transform, PrimitiveType.Cube, new Vector3(0f, top, 0.05f), new Vector3(halfW * 2f + 0.1f * scale, 0.07f * scale, 0.07f * scale), frame, true);

        target.hinge = new GameObject("Hinge").transform;
        target.hinge.SetParent(root.transform, false);
        target.hinge.localPosition = new Vector3(0f, top - 0.04f * scale, 0f);
        // zincir
        Part(target.hinge, PrimitiveType.Cube, new Vector3(0f, -0.08f * scale, 0f), new Vector3(0.015f * scale, 0.16f * scale, 0.015f * scale), frame, false);
        // kafa ve gövde (silüet)
        GameObject head = Part(target.hinge, PrimitiveType.Cube, new Vector3(0f, -0.29f * scale, 0f), new Vector3(0.24f * scale, 0.26f * scale, 0.025f), PlateColor, true);
        head.name = "Head";
        GameObject torso = Part(target.hinge, PrimitiveType.Cube, new Vector3(0f, -0.76f * scale, 0f), new Vector3(0.48f * scale, 0.66f * scale, 0.025f), PlateColor, true);
        torso.name = "Torso";
        target.plateRenderers = new[] { head.GetComponent<Renderer>(), torso.GetComponent<Renderer>() };

        // arkada toprak set (mermiyi durdurur, hedefi zeminden ayırır)
        Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 1f * scale, 3f * scale), new Vector3(5f * scale, 2f * scale, 1.6f * scale), new Color(0.45f, 0.36f, 0.26f), true);

        if (sign)
        {
            GameObject board = Part(root.transform, PrimitiveType.Cube, new Vector3(-halfW - 1.6f * scale, 0.9f * scale, -0.5f), new Vector3(2.2f * scale, 1f * scale, 0.05f), new Color(0.95f, 0.93f, 0.85f), false);
            var textGo = new GameObject("Distance");
            textGo.transform.SetParent(root.transform, false);
            textGo.transform.localPosition = board.transform.localPosition + new Vector3(0f, 0f, -0.04f);
            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.text = $"{Mathf.RoundToInt(distance)}";
            tmp.color = new Color(0.1f, 0.1f, 0.1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.1f;
            tmp.fontSizeMax = 200f;
            tmp.rectTransform.sizeDelta = new Vector2(2f * scale, 0.85f * scale);
        }
        return target;
    }

    static GameObject Part(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 size, Color color, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(color, 0.35f, color == PlateColor ? 0.6f : 0.2f);
        if (!collider) UnityEngine.Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    public void OnBulletHit(RaycastHit hit, Vector3 direction, float traveled)
    {
        string zone = hit.collider ? hit.collider.name : "";
        if (zone != "Head" && zone != "Torso") return;   // çerçeve / set

        bool head = zone == "Head";
        float offset = Vector3.Distance(Vector3.ProjectOnPlane(hit.point - hit.collider.bounds.center, transform.forward), Vector3.zero) * 100f;
        swingVelocity += (head ? 160f : 240f) * Mathf.Sign(Vector3.Dot(direction, transform.forward) + 0.001f);
        flash = 1f;

        // Ses ışıktan yavaş: uzaktaki çeliğin "çın"ı geç gelir
        float soundDelay = Mathf.Max(0f, distance) / 343f;
        Sfx.Play3DDelayed(Sfx.SteelDing, hit.point, soundDelay, 1f, 60f, 2500f);
        Hit?.Invoke(this, hit, head, offset, traveled);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        // Sönümlü sarkaç
        float accel = -90f * swingAngle * 0.35f - 3.2f * swingVelocity;
        swingVelocity += accel * dt;
        swingAngle += swingVelocity * dt;
        if (hinge) hinge.localRotation = Quaternion.Euler(swingAngle, 0f, 0f);

        if (flash > 0f)
        {
            flash = Mathf.Max(0f, flash - dt * 2.5f);
            if (block == null) block = new MaterialPropertyBlock();
            Color c = Color.Lerp(PlateColor, FlashColor, flash);
            foreach (Renderer r in plateRenderers)
            {
                if (!r) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", c);
                r.SetPropertyBlock(block);
            }
        }
    }
}
