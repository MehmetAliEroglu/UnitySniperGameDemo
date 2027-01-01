using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

public class DeathIsolationTests
{
    [UnityTest]
    public IEnumerator KillingRangeSoldierDoesNotDisableWorld()
    {
        var world=new GameObject("World_Range");
        var owner=(Behaviour)world.AddComponent(Type.GetType("Spinner, Assembly-CSharp",true));
        var t=Type.GetType("HighlandsStream, Assembly-CSharp");
        var stream=t==null?null:(Behaviour)world.AddComponent(t);
        try
        {
            var unit=new GameObject("Soldier");
            unit.transform.SetParent(world.transform);
            var health=Type.GetType("EnemyHealth, Assembly-CSharp",true);
            var h=unit.AddComponent(health);
            health.GetField("physicsDeath").SetValue(h,true);
            health.GetMethod("TakeDamage",new[]{typeof(float)}).Invoke(h,new object[]{1000f});
            Assert.IsTrue((bool)health.GetProperty("IsDead").GetValue(h));
            Assert.IsTrue(owner.enabled);
            if(stream)Assert.IsTrue(stream.enabled);
        }
        finally { UnityEngine.Object.DestroyImmediate(world); }
        yield return null;
    }
}
