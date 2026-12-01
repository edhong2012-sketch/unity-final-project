using System;
using UnityEngine;
namespace LowSignal.Core {
public interface IRandom { float Value(); }
public sealed class SeededRandom : IRandom { readonly System.Random rng; public SeededRandom(int seed){rng=new System.Random(seed);} public float Value()=>(float)rng.NextDouble(); }
public sealed class FireModel {
 readonly WeaponDef d; public int Rounds {get;private set;} public float Cooldown {get;private set;} public float ReloadLeft {get;private set;} public bool Auto {get;set;}=true;
 public FireModel(WeaponDef def){d=def;Rounds=d.capacity;Auto=d.automatic;}
 public WeaponDef Def=>d;
 public void Tick(float dt){Cooldown=Mathf.Max(0,Cooldown-dt);if(ReloadLeft>0){ReloadLeft=Mathf.Max(0,ReloadLeft-dt);if(ReloadLeft==0)Rounds=d.capacity;}}
 public bool Fire(){if(ReloadLeft>0||Cooldown>0||Rounds==0)return false;Rounds--;Cooldown=60/d.rpm;return true;}
 public void Reload(float multiplier=1){if(ReloadLeft==0&&Rounds<d.capacity)ReloadLeft=(d.shellByShell?d.reload*(d.capacity-Rounds):Rounds==0?d.emptyReload:d.reload)*multiplier;}
 public string Check()=>Rounds==0?"Empty":Rounds==d.capacity?"Full":Rounds>d.capacity*.65f?"Most":Rounds>d.capacity*.3f?"About half":"Almost empty";
 public float Damage(float distance)=>d.damage*Mathf.Lerp(1,d.farDamage,Mathf.InverseLerp(d.range,d.maxRange,distance));
}
}
