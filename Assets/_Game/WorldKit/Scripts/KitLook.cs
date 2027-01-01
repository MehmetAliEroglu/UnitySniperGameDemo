using System;
using System.Collections.Generic;
using UnityEngine;

// Materials, texture arrays and shader globals of the kit, identical in the Scene view and in the game.
// The surfaces of a whole world come from two texture arrays that every kit material finds as shader globals.
public static class KitLook
{
    public enum Cloth { Main, Fabric, Flora, Frost, Pane }
    const string Living="Living/",Home="Kit/Look/";
    public static readonly string[] Biomes={"Orman","Bozkır","Kar","Çöl","Kanyon"};
    // Sward, litter, soil, bank, track and highway slices; the same table as LivingRegion.
    static readonly int[,] Ground={{0,2,4,5,12,11},{1,2,4,5,12,11},{0,3,4,6,12,11},{7,1,6,7,12,11},{7,4,6,7,12,11}};
    static Texture2DArray skin,relief;
    static readonly Dictionary<Cloth,Material> cloths=new();
    static Material soil,water;
    static int biome=-1,tier=-1;

    public static bool Ready()
    {
        if(skin&&relief){Bind();return true;}
        foreach(var a in Resources.FindObjectsOfTypeAll<Texture2DArray>())
        {
            if(a.name=="KitSkin_C")skin=a;
            if(a.name=="KitSkin_N")relief=a;
        }
        if(!skin||!relief)
        {
            if((SystemInfo.copyTextureSupport&UnityEngine.Rendering.CopyTextureSupport.DifferentTypes)==0)return false;
            skin=Stack("_C",false);relief=Stack("_N",true);
            if(!skin||!relief)return false;
        }
        Bind();return true;
    }
    static void Bind()
    {
        Shader.SetGlobalTexture("_Skin",skin);Shader.SetGlobalTexture("_Relief",relief);
        var traits=new Vector4[64];Array.Copy(LivingPlans.Traits,traits,LivingPlans.Traits.Length);
        Shader.SetGlobalVectorArray("_LWTrait",traits);
    }
    static Texture2DArray Stack(string suffix,bool linear)
    {
        Texture2DArray array=null;int skip=Application.isPlaying&&LivingRegion.Quality==0?1:0;
        for(int k=0;k<LivingPlans.Skins.Length;k++)
        {
            var t=Resources.Load<Texture2D>(Living+"Skin/"+LivingPlans.Skins[k]+suffix);
            if(!t)return null;                       // not imported yet: try again later
            if(!array)
            {
                array=new Texture2DArray(t.width>>skip,t.height>>skip,LivingPlans.Skins.Length,t.format,t.mipmapCount-skip,linear)
                    {name="KitSkin"+suffix,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8,hideFlags=HideFlags.HideAndDontSave};
                array.Apply(false,true);
            }
            if(t.width>>skip!=array.width||t.format!=array.format||t.mipmapCount-skip!=array.mipmapCount)
            {
                UnityEngine.Object.DestroyImmediate(array);return null;
            }
            for(int mip=0;mip<array.mipmapCount;mip++)Graphics.CopyTexture(t,0,mip+skip,array,k,mip);
        }
        return array;
    }
    // Saved assets carry the prefabs; without them (first import) the same material lives in memory.
    public static Material Get(Cloth c)
    {
        if(cloths.TryGetValue(c,out var m)&&m)return m;
        m=Resources.Load<Material>(Home+c);
        if(!m){m=Make(c);if(!m)return null;m.hideFlags=HideFlags.HideAndDontSave;}
        cloths[c]=m;Dress(m);return m;
    }
    public static void Forget(){cloths.Clear();biome=tier=-1;}
    public static Material Make(Cloth c)
    {
        var shader=Resources.Load<Shader>(Living+(c==Cloth.Pane?"Pane":"Surface"));if(!shader)return null;
        var m=new Material(shader){name=c.ToString(),enableInstancing=true};
        if(c==Cloth.Pane)return m;
        bool flora=c==Cloth.Flora||c==Cloth.Frost;
        m.SetFloat("_Kind",flora?6:c==Cloth.Fabric?2:0);m.SetFloat("_Cull",c==Cloth.Main?2:0);
        if(flora)foreach(string tail in new[]{"","N"})
        {
            string end=tail==""?"_C":"_N";
            m.SetTexture("_Leaf"+tail,Resources.Load<Texture2D>(Living+"Leaf"+end));
            m.SetTexture("_Card"+tail,Resources.Load<Texture2D>(Living+(c==Cloth.Frost?"Frost":"Card")+end));
        }
        return m;
    }
    static void Dress(Material m)
    {
        // Frosted firs are painted white already; elsewhere the climate decides about snow and leaf colour.
        float b=Mathf.Max(0,biome);if(m.name=="Frost"&&biome!=2)b=1;
        int q=Application.isPlaying?LivingRegion.Quality:2;
        if(m.HasProperty("_Biome")&&m.GetFloat("_Biome")!=b)m.SetFloat("_Biome",b);
        if(m.HasProperty("_Tier")&&m.GetFloat("_Tier")!=q)m.SetFloat("_Tier",q);
    }
    public static void Climate(int value)
    {
        int q=Application.isPlaying?LivingRegion.Quality:2;if(value==biome&&q==tier)return;
        biome=value;tier=q;
        foreach(Cloth c in Enum.GetValues(typeof(Cloth))){var m=Get(c);if(m)Dress(m);}
        if(soil)Paint();if(water)Dress(water);
    }
    static void Paint()
    {
        int b=Mathf.Clamp(biome,0,Ground.GetLength(0)-1);Dress(soil);
        soil.SetVector("_Cast",new Vector4(Ground[b,0],Ground[b,1],Ground[b,2],Ground[b,3]));
        soil.SetVector("_Road",new Vector4(Ground[b,4],Ground[b,5],0,0));
    }
    public static Material Soil
    {
        get
        {
            if(soil)return soil;
            var s=Resources.Load<Shader>(Living+"Terrain");if(!s)return null;
            soil=new Material(s){name="KitSoil",hideFlags=HideFlags.HideAndDontSave};Paint();return soil;
        }
    }
    public static Material Water
    {
        get
        {
            if(water)return water;
            var s=Resources.Load<Shader>(Living+"Current");if(!s)return null;
            water=new Material(s){name="KitWater",hideFlags=HideFlags.HideAndDontSave};
            water.SetTexture("_Ripple",Resources.Load<Texture2D>(Living+"Ripple"));Dress(water);return water;
        }
    }
}
