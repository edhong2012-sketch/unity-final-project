using UnityEngine;
namespace LowSignal.Core {
[CreateAssetMenu(menuName="LOW SIGNAL/Prototype Weapon")]
public sealed class WeaponDef:ScriptableObject {
 public string id="wpn.halden_k7", displayName="Halden K7"; public int capacity=30;
 public float damage=24,rpm=800,reload=2.2f,emptyReload=2.8f,range=30,maxRange=100,farDamage=.5f,hipSpread=2.5f,adsSpread=.08f,recoil=1.1f,recoilSide=.3f,recovery=9;
 public float targetDurability=80,flashDuration=.035f;
 public float loudness=45,sway=1,penetration=15,bleedMultiplier=1,adsTime=.22f; public int pellets=1; public bool automatic=true, shellByShell;
 public WeaponClass weaponClass=WeaponClass.Smg; public string calibre="9mm";
 // Builds a runtime definition from an item def, its parts and the loaded ammo.
 public static WeaponDef From(FirearmDef gun, System.Collections.Generic.IEnumerable<PartDef> parts){
  var s=WeaponStatsCalculator.Compose(gun,parts); var d=CreateInstance<WeaponDef>();
  d.name=gun.id; d.id=gun.id; d.displayName=gun.displayName; d.capacity=Mathf.Max(1,Mathf.RoundToInt(s.capacity)); d.damage=s.damage; d.rpm=s.rpm;
  d.reload=s.reload; d.emptyReload=s.emptyReload; d.range=s.range; d.maxRange=s.maxRange; d.farDamage=s.farDamage; d.hipSpread=s.hipSpread;
  d.adsSpread=s.adsSpread; d.recoil=s.recoil; d.recoilSide=s.recoilSide; d.recovery=s.recovery; d.loudness=s.loudness; d.sway=s.sway;
  d.adsTime=s.adsTime; d.pellets=Mathf.Max(1,s.pellets); d.automatic=s.automatic; d.shellByShell=s.shellByShell; d.weaponClass=gun.weaponClass; d.calibre=gun.calibre;
  return d; }
}
}
