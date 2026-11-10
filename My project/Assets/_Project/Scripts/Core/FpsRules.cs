using System;
using UnityEngine;
namespace LowSignal.Core {
public interface IRandom { float Value(); }
public sealed class SeededRandom : IRandom { readonly System.Random rng; public SeededRandom(int seed){rng=new System.Random(seed);} public float Value()=>(float)rng.NextDouble(); }
public enum Stance { Stand, Crouch, Prone }
public sealed class StaminaModel {
 readonly GameBalance b; float rest; public float Value {get;private set;}=1;
 public StaminaModel(GameBalance balance){b=balance;}
 public void Tick(float dt,bool sprint){ if(sprint){Value=Mathf.Max(0,Value-dt/b.sprintDuration);rest=0;}else{float before=rest;rest+=dt;Value=Mathf.Min(1,Value+(Mathf.Max(0,rest-b.regenDelay)-Mathf.Max(0,before-b.regenDelay))/b.regenDuration);} }
 public bool Dive(){if(Value<b.diveCost)return false;Value-=b.diveCost;rest=0;return true;}
}
public sealed class AimEnduranceModel {
 readonly GameBalance b; public float Seconds {get;private set;}
 public AimEnduranceModel(GameBalance balance){b=balance;}
 public float Sway=>Mathf.Clamp01((Seconds-b.aimDuration)/b.aimRamp);
 public void Tick(float dt,bool ads){Seconds=Mathf.Clamp(Seconds+dt*(ads?1:-b.aimRecovery),0,b.aimDuration+b.aimRamp);}
}
public static class StanceRules {
 public static bool CanSprint(Stance s,Vector2 move,bool ads,float stamina)=>s==Stance.Stand&&move.y>0&&Mathf.Abs(move.x)<.01f&&!ads&&stamina>0;
 public static float Speed(GameBalance b,Stance s,bool ads,bool sprint)=>s==Stance.Prone?b.proneWalk:s==Stance.Crouch?b.crouchWalk:sprint?b.sprint:ads?b.adsWalk:b.walk;
 public static float Transition(GameBalance b,Stance a,Stance z)=>a==z?0:a==Stance.Prone||z==Stance.Prone?(a==Stance.Stand||z==Stance.Stand?b.standProneTransition:b.proneTransition):b.crouchTransition;
}
public sealed class FireModel {
 readonly WeaponDef d; public int Rounds {get;private set;} public float Cooldown {get;private set;} public float ReloadLeft {get;private set;} public bool Auto {get;set;}=true;
 public FireModel(WeaponDef def){d=def;Rounds=d.capacity;}
 public void Tick(float dt){Cooldown=Mathf.Max(0,Cooldown-dt);if(ReloadLeft>0){ReloadLeft=Mathf.Max(0,ReloadLeft-dt);if(ReloadLeft==0)Rounds=d.capacity;}}
 public bool Fire(){if(ReloadLeft>0||Cooldown>0||Rounds==0)return false;Rounds--;Cooldown=60/d.rpm;return true;}
 public void Reload(){if(ReloadLeft==0&&Rounds<d.capacity)ReloadLeft=Rounds==0?d.emptyReload:d.reload;}
 public string Check()=>Rounds==0?"Empty":Rounds==d.capacity?"Full":Rounds>d.capacity*.65f?"Most":Rounds>d.capacity*.3f?"About half":"Almost empty";
 public float Damage(float distance)=>d.damage*Mathf.Lerp(1,d.farDamage,Mathf.InverseLerp(d.range,d.maxRange,distance));
}
}
