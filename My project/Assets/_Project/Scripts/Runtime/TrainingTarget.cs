using UnityEngine;
using LowSignal.Core;
namespace LowSignal {
public sealed class TrainingTarget:MonoBehaviour {
 public GameBalance balance; public WeaponDef weapon; public float DamageTaken {get;private set;} float resetAt; Quaternion original;
 void Awake(){original=transform.rotation;}
 public void Hit(float damage){DamageTaken+=damage;resetAt=Time.time+balance.targetReset;transform.rotation=original*Quaternion.Euler(DamageTaken>=weapon.targetDurability?75: -12,0,0);}
 void Update(){if(DamageTaken>0&&Time.time>=resetAt){DamageTaken=0;transform.rotation=original;}}
}
}
