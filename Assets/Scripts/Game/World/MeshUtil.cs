using System.Collections.Generic;
using UnityEngine;

/// <summary>Unity'de hazır olmayan basit şekiller (koni, prizma çatı) için mesh üretir. Mesh'ler önbelleklenir.</summary>
public static class MeshUtil
{
    static Mesh cone, prism;

    /// <summary>Tabanı y=0'da, tepesi y=1'de, yarıçapı 0.5 olan koni (çam ağacı, çadır).</summary>
    public static Mesh Cone
    {
        get
        {
            if (cone) return cone;
            const int segments = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments;
                float a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);
                Vector3 top = Vector3.up;

                // yan yüz (düz gölgeli low-poly görünüm için köşeler paylaşılmaz)
                int b = verts.Count;
                verts.Add(p0); verts.Add(top); verts.Add(p1);
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);

                // taban
                b = verts.Count;
                verts.Add(Vector3.zero); verts.Add(p0); verts.Add(p1);
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            }
            cone = Build("Cone", verts, tris);
            return cone;
        }
    }

    /// <summary>1x1x1 kutu içine sığan üçgen prizma (çatı). Sırt X ekseni boyunca, y=1'de.</summary>
    public static Mesh Prism
    {
        get
        {
            if (prism) return prism;
            Vector3 a = new Vector3(-0.5f, 0f, -0.5f), b = new Vector3(0.5f, 0f, -0.5f);
            Vector3 c = new Vector3(-0.5f, 0f, 0.5f), d = new Vector3(0.5f, 0f, 0.5f);
            Vector3 e = new Vector3(-0.5f, 1f, 0f), f = new Vector3(0.5f, 1f, 0f);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Tri(Vector3 p, Vector3 q, Vector3 r)
            {
                int i = verts.Count;
                verts.Add(p); verts.Add(q); verts.Add(r);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            }
            void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s) { Tri(p, q, r); Tri(p, r, s); }

            Quad(a, e, f, b);   // ön eğim
            Quad(d, f, e, c);   // arka eğim
            Tri(a, c, e);       // sol üçgen
            Tri(b, f, d);       // sağ üçgen
            Quad(a, b, d, c);   // taban
            prism = Build("Prism", verts, tris);
            return prism;
        }
    }

    static Mesh Build(string name, List<Vector3> verts, List<int> tris)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
