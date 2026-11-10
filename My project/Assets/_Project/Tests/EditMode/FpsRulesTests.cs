using NUnit.Framework;
using UnityEngine;
using LowSignal.Core;
namespace LowSignal.Tests {
public class FpsRulesTests {
 GameBalance b;WeaponDef w;
 [SetUp]public void Setup(){b=ScriptableObject.CreateInstance<GameBalance>();w=ScriptableObject.CreateInstance<WeaponDef>();}
 [TearDown]public void Cleanup(){Object.DestroyImmediate(b);Object.DestroyImmediate(w);}
 [Test]public void FullSprintCovers100Metres(){var s=new StaminaModel(b);s.Tick(20,true);Assert.That(s.Value,Is.EqualTo(0).Within(.0001));Assert.That(b.sprint*20,Is.EqualTo(100));}
 [Test]public void RegenWaitsThenTakes30Seconds(){var s=new StaminaModel(b);s.Tick(20,true);s.Tick(1.5f,false);Assert.That(s.Value,Is.Zero);s.Tick(15,false);Assert.That(s.Value,Is.EqualTo(.5f).Within(.001));s.Tick(15,false);Assert.That(s.Value,Is.EqualTo(1));}
 [Test]public void AimIsSteadyFor120SecondsAndRecoversTwiceAsFast(){var a=new AimEnduranceModel(b);a.Tick(120,true);Assert.That(a.Sway,Is.Zero);a.Tick(5,true);Assert.That(a.Sway,Is.EqualTo(1));a.Tick(2.5f,false);Assert.That(a.Sway,Is.Zero);}
 [TestCase(1,0,false)][TestCase(0,-1,false)][TestCase(1,1,false)][TestCase(0,1,true)]public void SprintIsForwardOnly(float x,float y,bool expected){Assert.That(StanceRules.CanSprint(Stance.Stand,new Vector2(x,y),false,1),Is.EqualTo(expected));}
 [Test]public void AdsAndProneBlockSprint(){Assert.False(StanceRules.CanSprint(Stance.Prone,Vector2.up,false,1));Assert.False(StanceRules.CanSprint(Stance.Stand,Vector2.up,true,1));}
 [Test]public void DiveCostsTwentyPercentAndCannotOverdraw(){var s=new StaminaModel(b);Assert.True(s.Dive());Assert.That(s.Value,Is.EqualTo(.8f).Within(.001));s.Tick(16,true);Assert.False(s.Dive());}
 [Test]public void CadenceEmptyAndReload(){var f=new FireModel(w);Assert.True(f.Fire());Assert.False(f.Fire());for(int i=1;i<30;i++){f.Tick(60/w.rpm);Assert.True(f.Fire());}f.Tick(1);Assert.False(f.Fire());Assert.That(f.Check(),Is.EqualTo("Empty"));f.Reload();Assert.That(f.ReloadLeft,Is.EqualTo(w.emptyReload));Assert.False(f.Fire());f.Tick(w.emptyReload);Assert.That(f.Rounds,Is.EqualTo(30));}
 [Test]public void TacticalReloadAndFalloff(){var f=new FireModel(w);f.Fire();f.Reload();Assert.That(f.ReloadLeft,Is.EqualTo(w.reload));Assert.That(f.Damage(0),Is.EqualTo(24));Assert.That(f.Damage(w.maxRange),Is.EqualTo(12));}
}
}
