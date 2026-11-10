using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using LowSignal.Core;
namespace LowSignal {
[RequireComponent(typeof(CharacterController))]
public sealed class FpsPrototype:MonoBehaviour {
 public GameBalance balance; public WeaponDef weapon; public Transform eye, gun; public Camera worldCamera; public Light flashlight, muzzle;
 public TMP_Text rec, compass, objective, message, instructions; public GameObject pausePanel;
 public Stance CurrentStance {get;private set;}
 public StaminaModel Stamina {get;private set;} public FireModel Fire {get;private set;}
 public bool Paused {get;private set;}=true; public bool Aiming {get;private set;} public bool Sprinting {get;private set;}
 CharacterController motor; AimEnduranceModel aim; IRandom rng; float pitch,yaw,vertical,lean,transition,diveLeft,holdR,noticeUntil,elapsed,kick,flashUntil;
 float eyeFrom,eyeTo,transitionTotal; Vector3 diveDirection; bool checkedMag; string notice="";
 readonly Vector3 hip=new Vector3(.23f,-.24f,.45f), ads=new Vector3(0,-.095f,.36f);
 void Awake(){motor=GetComponent<CharacterController>();Stamina=new StaminaModel(balance);aim=new AimEnduranceModel(balance);Fire=new FireModel(weapon);rng=new SeededRandom(417);eyeTo=balance.standEye;eyeFrom=eyeTo;yaw=transform.eulerAngles.y;Application.runInBackground=true;SetPaused(true);}
 public void SetPaused(bool paused){Paused=paused;pausePanel.SetActive(paused);Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=paused;}
 void OnDisable(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 void OnApplicationFocus(bool focus){if(!focus&&pausePanel)SetPaused(true);}
 void Update(){
  var k=Keyboard.current;var m=Mouse.current;if(k==null||m==null)return;
  if(Paused){if(m.leftButton.wasPressedThisFrame)SetPaused(false);return;}
  if(k.escapeKey.wasPressedThisFrame||Cursor.lockState!=CursorLockMode.Locked){SetPaused(true);return;}
  float dt=Time.deltaTime;elapsed+=dt;Fire.Tick(dt);Aiming=m.rightButton.isPressed&&Fire.ReloadLeft==0&&diveLeft<=0;
  Vector2 move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)).normalized;
  Sprinting=k.leftShiftKey.isPressed&&transition<=0&&StanceRules.CanSprint(CurrentStance,move.x,move.y,Aiming,Stamina.Value);
  if(k.cKey.wasPressedThisFrame)ChangeStance(CurrentStance==Stance.Crouch?Stance.Stand:Stance.Crouch);
  if(k.zKey.wasPressedThisFrame){if(Sprinting&&Stamina.Dive()){diveLeft=balance.diveDuration;diveDirection=transform.forward;ChangeStance(Stance.Prone);}else ChangeStance(CurrentStance==Stance.Prone?Stance.Stand:Stance.Prone);}
  Stamina.Tick(dt,Sprinting&&diveLeft<=0);aim.Tick(dt,Aiming);
  Vector2 delta=m.delta.ReadValue()*balance.lookSensitivity;yaw+=delta.x;pitch=Mathf.Clamp(pitch-delta.y,-balance.pitchLimit,balance.pitchLimit);transform.rotation=Quaternion.Euler(0,yaw,0);
  transition=Mathf.Max(0,transition-dt);float t=transitionTotal<=0?1:1-transition/transitionTotal;float height=Mathf.Lerp(eyeFrom,eyeTo,Mathf.SmoothStep(0,1,t));
  motor.height=Mathf.Max(balance.proneHeight,height+balance.radius*.6f);motor.center=Vector3.up*motor.height*.5f;motor.stepOffset=Mathf.Min(balance.step,motor.height*.5f);
  vertical=motor.isGrounded?-balance.gravity*dt:vertical-balance.gravity*dt;
  Vector3 velocity=(transform.right*move.x+transform.forward*move.y)*StanceRules.Speed(balance,CurrentStance,Aiming,Sprinting);
  if(diveLeft>0){float step=Mathf.Min(dt,diveLeft);velocity=diveDirection*(balance.diveDistance/balance.diveDuration)*(step/dt);diveLeft=Mathf.Max(0,diveLeft-dt);}
  motor.Move((velocity+Vector3.up*vertical)*dt);
  float requested=(k.eKey.isPressed?1:0)-(k.qKey.isPressed?1:0);float offset=CurrentStance==Stance.Prone?0:requested*balance.leanOffset;
  Vector3 origin=transform.position+Vector3.up*height;
  if(Mathf.Abs(offset)>0&&Physics.SphereCast(origin,balance.leanProbe,transform.right*Mathf.Sign(offset),out var obstruction,Mathf.Abs(offset),~(1<<8),QueryTriggerInteraction.Ignore))requested*=Mathf.Clamp01((obstruction.distance-balance.leanProbe)/Mathf.Abs(offset));
  lean=Mathf.Lerp(lean,requested,dt*balance.motionResponse);
  float bob=balance.headBob&&move.sqrMagnitude>0&&!Aiming?Mathf.Sin(elapsed*balance.bobFrequency)*balance.bobAmount:0;
  eye.localPosition=new Vector3(CurrentStance==Stance.Prone?0:lean*balance.leanOffset,height+bob,0);
  kick=Mathf.MoveTowards(kick,0,dt*weapon.recovery);eye.localRotation=Quaternion.Euler(pitch-kick,0,-lean*(CurrentStance==Stance.Prone?balance.proneLeanAngle:balance.leanAngle));
  worldCamera.fieldOfView=Mathf.Lerp(worldCamera.fieldOfView,Aiming?balance.adsFov:balance.worldFov,dt/balance.adsTime);
  if(k.tKey.wasPressedThisFrame)flashlight.enabled=!flashlight.enabled;
  if(k.xKey.wasPressedThisFrame){Fire.Auto=!Fire.Auto;Notify(Fire.Auto?"Automatic":"Semi automatic");}
  if(k.rKey.wasPressedThisFrame){holdR=0;checkedMag=false;}
  if(k.rKey.isPressed){holdR+=dt;if(holdR>=balance.magHold&&!checkedMag){checkedMag=true;Notify(Fire.Check());}}
  if(k.rKey.wasReleasedThisFrame&&!checkedMag)Fire.Reload();
  if((Fire.Auto?m.leftButton.isPressed:m.leftButton.wasPressedThisFrame)&&transition<=0&&diveLeft<=0&&!k.rKey.isPressed)Shoot();
  Vector3 pose=Aiming?ads:hip;Quaternion rotation=Quaternion.identity;
  if(Fire.ReloadLeft>0){pose+=Vector3.down*.22f;rotation=Quaternion.Euler(15,0,-25);}
  else if(checkedMag&&k.rKey.isPressed){pose+=Vector3.up*.02f;rotation=Quaternion.Euler(0,0,40);}
  pose+=new Vector3(Mathf.Sin(elapsed)*aim.Sway*balance.tiredSway,0,-kick*.015f);
  gun.localPosition=Vector3.Lerp(gun.localPosition,pose,dt/balance.adsTime);gun.localRotation=Quaternion.Slerp(gun.localRotation,rotation,dt/balance.adsTime);muzzle.enabled=Time.time<flashUntil;
  rec.text="<color=#d05d4d>●</color> REC  "+System.TimeSpan.FromSeconds(elapsed).ToString(@"hh\:mm\:ss");
  compass.text=$"{Mathf.Repeat(yaw,360):000}°   /   ST. ALDRIC";
  objective.gameObject.SetActive(elapsed<balance.objectiveDuration);message.text=Time.time<noticeUntil?notice:"";
 }
 public void ChangeStance(Stance next){
  if(transition>0)return;
  float target=next==Stance.Stand?balance.standEye:next==Stance.Crouch?balance.crouchEye:balance.proneEye;
  if(target>eye.localPosition.y&&Physics.SphereCast(transform.position+Vector3.up*balance.radius,balance.radius,Vector3.up,out _,target-balance.radius,~(1<<8),QueryTriggerInteraction.Ignore))return;
  eyeFrom=eye.localPosition.y;eyeTo=target;transitionTotal=transition=StanceRules.Transition(balance,CurrentStance,next);CurrentStance=next;
 }
 public void Shoot(){if(!Fire.Fire())return;float spread=Aiming?weapon.adsSpread:weapon.hipSpread;
  var direction=worldCamera.transform.rotation*Quaternion.Euler((rng.Value()*2-1)*spread,(rng.Value()*2-1)*spread,0)*Vector3.forward;
  if(Physics.Raycast(worldCamera.transform.position,direction,out var hit,weapon.maxRange,~(1<<8),QueryTriggerInteraction.Ignore)){var target=hit.collider.GetComponentInParent<TrainingTarget>();if(target)target.Hit(Fire.Damage(hit.distance));}
  kick+=weapon.recoil;yaw+=(rng.Value()*2-1)*weapon.recoilSide;flashUntil=Time.time+weapon.flashDuration;
 }
 void Notify(string text){notice=text;noticeUntil=Time.time+balance.magTextDuration;}
}
}
