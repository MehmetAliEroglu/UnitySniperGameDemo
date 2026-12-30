using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debrief;
using Operations;
using Object=UnityEngine.Object;

public class ReplayTests
{
    [UnityTest] public IEnumerator PauseSeekAndExitDoNotMutateGame()
    {
        var type=Type.GetType("ReplayStage, Assembly-CSharp",true);
        var pause=Type.GetType("GameTime, Assembly-CSharp",true);
        var career=Type.GetType("Career, Assembly-CSharp",true);
        var xp=career.GetProperty("Xp");
        var initial=xp.GetValue(null);
        var paused=pause.GetProperty("Paused");
        bool before=(bool)paused.GetValue(null);
        var set=pause.GetMethod("SetPaused");
        var go=new GameObject("Replay test");
        try
        {
            set.Invoke(null,new object[]{true});
            var stage=go.AddComponent(type);var f=new Flight();
            f.Start(new Report{id="test"},"Test",0,Vector3.zero);
            f.Advance(1,Vector3.forward*100,true);
            type.GetMethod("Open").Invoke(stage,new object[]{f});
            var clock=(Playback)type.GetField("transport").GetValue(stage);
            clock.speed=3;clock.Tick(.5f);
            Assert.AreEqual(.5f,clock.time,.001f);
            clock.Toggle();clock.Tick(.4f);Assert.AreEqual(.5f,clock.time);
            clock.Seek(-1);Assert.Zero(clock.time);
            var camera=go.GetComponentInChildren<Camera>();
            yield return null;
            Assert.IsEmpty(go.GetComponentsInChildren<Rigidbody>());
            Assert.IsEmpty(go.GetComponentsInChildren<Collider>());
            Assert.IsNull(go.GetComponentInChildren(Type.GetType("Bullet, Assembly-CSharp",true)));
            Object.Destroy(go);yield return null;
            Assert.IsTrue(camera==null);Assert.AreEqual(0,Time.timeScale);
            Assert.AreEqual(initial,xp.GetValue(null));
            Assert.IsTrue((bool)paused.GetValue(null));
        }
        finally {if(go)Object.Destroy(go);set.Invoke(null,new object[]{before});}
    }

    [UnityTest] public IEnumerator RuntimeTerrainResolvesSpawnOnCollider()
    {
        var w=Land.Build(new Config());
        var type=Type.GetType("OperationTerrain, Assembly-CSharp",true);
        var parent=new GameObject("Operation test");
        try
        {
            type.GetMethod("Create").Invoke(null,new object[]{parent.transform,w,false,null});
            yield return null;
            Physics.SyncTransforms();
            foreach(var i in new[]{w.spawn,w.exit,w.document-w.stride})
            {
                var p=(Vector3)type.GetMethod("Point").Invoke(null,new object[]{w,i});
                Assert.True(Physics.Raycast(p+Vector3.up*1.8f,Vector3.down,out var hit,2.2f));
                Assert.That(hit.point.y,Is.EqualTo(p.y).Within(.12f));
            }
        }
        finally {Object.Destroy(parent);}
    }
}
