using UnityEngine;
namespace LowSignal.Core {
[CreateAssetMenu(menuName="LOW SIGNAL/Prototype Weapon")]
public sealed class WeaponDef:ScriptableObject {
 public string id="wpn.halden_k7", displayName="Halden K7"; public int capacity=30;
 public float damage=24,rpm=800,reload=2.2f,emptyReload=2.8f,range=30,maxRange=100,farDamage=.5f,hipSpread=2.5f,adsSpread=.08f,recoil=1.1f,recoilSide=.3f,recovery=9;
 public float targetDurability=80,flashDuration=.035f;
}
}
