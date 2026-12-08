using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
using LowSignal.Core;
namespace LowSignal.Editor {
public static class PrototypeBuilder {
 const string Root="Assets/_Project/";static Material wall,green,floor,metal,lightMat,target;static TMP_FontAsset font;
 [MenuItem("Tools/Prototype/Build FPS Sandbox")]
 public static void Build(){
  if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop play mode before rebuilding.");
  if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
  foreach(var p in new[]{"Scenes","Data","Art/Materials","Art/Fonts"})System.IO.Directory.CreateDirectory(Root+p);
  AssetDatabase.Refresh();
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  LoadSharedAssets(out var b,out var w,out var controls);
  RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.36f,.4f,.37f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.09f,.13f,.12f);RenderSettings.fogDensity=.018f;
  var env=new GameObject("SandboxArchitecture").transform;
  Box("Floor",new Vector3(0,-.15f,24),new Vector3(18,.3f,60),floor,env);
  foreach(float x in new[]{-9f,9f}){Box("Lower wall",new Vector3(x,.65f,24),new Vector3(.3f,1.3f,60),green,env);Box("Upper wall",new Vector3(x,2.15f,24),new Vector3(.3f,1.7f,60),wall,env);}
  Box("End wall",new Vector3(0,1.5f,54),new Vector3(18,3,.3f),wall,env);Box("Entry wall",new Vector3(0,1.5f,-6),new Vector3(18,3,.3f),green,env);
  Box("Ceiling",new Vector3(0,3.12f,24),new Vector3(18,.2f,60),wall,env);
  for(int z=0;z<54;z+=6){Box("Ceiling seam",new Vector3(0,3,z),new Vector3(18,.04f,.045f),metal,env);Box("Fluorescent",new Vector3(0,2.96f,z),new Vector3(1.4f,.04f,.3f),lightMat,env);var l=new GameObject("Baked style fill").AddComponent<Light>();l.transform.position=new Vector3(0,2.7f,z);l.type=LightType.Point;l.intensity=2;l.range=8;l.color=new Color(.65f,.83f,.76f);l.shadows=LightShadows.None;}
  for(int i=0;i<4;i++){Box("Low cover",new Vector3(i%2==0?-3:3,.48f,8+i*8),new Vector3(2.5f,.96f,1),green,env);Dummy(new Vector3(i%2==0?2.5f:-2.5f,0,12+i*10),env,b,w);}
  // Side course: standing/crouch clearance and small climbable steps.
  Box("Crouch passage",new Vector3(-6,2,12),new Vector3(3,1.2f,5),wall,env);
  Box("Prone passage",new Vector3(6,1.8f,22),new Vector3(3,2.1f,5),green,env);
  foreach(float side in new[]{-1.5f,1.5f}){
   Box("Crouch corridor wall",new Vector3(-6+side,.7f,12),new Vector3(.2f,1.4f,5),green,env);
   Box("Prone corridor wall",new Vector3(6+side,.375f,22),new Vector3(.2f,.75f,5),green,env);
  }
  for(int i=0;i<4;i++)Box("Step",new Vector3(-6,.1f*(i+1),28+i*.7f),new Vector3(2,.2f*(i+1),.7f),floor,env);
  Box("100m lane",new Vector3(15,-.15f,44),new Vector3(6,.3f,108),floor,env);
  Label("100 m SPRINT COURSE",new Vector3(15,.03f,-8),Quaternion.Euler(90,0,0),6);
  for(int z=0;z<=100;z+=10){
   var stripe=Box("Sprint lane "+z+" m",new Vector3(15,.012f,z-6),new Vector3(6,.015f,.06f),lightMat,env);
   Object.DestroyImmediate(stripe.GetComponent<Collider>());
   Label(z+" m",new Vector3(17,.03f,z-6),Quaternion.Euler(90,0,0),2);
  }
  // Access to the exterior sprint lane through the open rear apron.
  Box("Lane connector",new Vector3(8,-.15f,-8),new Vector3(26,.3f,4),floor,env);
  Object.DestroyImmediate(GameObject.Find("Entry wall"));
  Label("ST. ALDRIC  /  COMBAT EVALUATION",new Vector3(0,2.3f,53.8f),Quaternion.Euler(0,180,0),5);
  var sun=new GameObject("Moon fill").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=.55f;sun.color=new Color(.65f,.76f,.8f);sun.shadows=LightShadows.None;sun.transform.rotation=Quaternion.Euler(55,-30,0);
  var player=BuildPlayer(new Vector3(0,.05f,0),Quaternion.identity,b,w,controls);
  BuildUI(player);
  EditorSettings.serializationMode=SerializationMode.ForceText;PlayerSettings.runInBackground=true;
  EditorSceneManager.SaveScene(scene,Root+"Scenes/Sandbox_Combat.unity");Selection.activeGameObject=player.gameObject;
  Debug.Log("LOW SIGNAL FPS sandbox rebuilt. Click Game view to start.");
 }

 internal static Material Gunmetal => metal;
 internal static Material Fluorescent => lightMat;
 internal static Material TargetMaterial => target;

 internal static void LoadSharedAssets(out GameBalance b,out WeaponDef w,out InputActionAsset controls){
  b=Asset<GameBalance>("Data/GameBalance.asset");w=Asset<WeaponDef>("Data/HaldenK7.asset");
  controls=AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root+"Input/GameControls.inputactions");
  if(!controls)throw new System.InvalidOperationException("Run Bootstrap Foundation to create GameControls.");
  font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root+"Art/Fonts/Prototype.asset");
  if(!font){font=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>("Packages/com.unity.dt.app-ui/PackageResources/Fonts/RobotoMono-Regular.ttf"));font.name="Prototype";AssetDatabase.CreateAsset(font,Root+"Art/Fonts/Prototype.asset");AssetDatabase.AddObjectToAsset(font.material,font);foreach(var tex in font.atlasTextures)AssetDatabase.AddObjectToAsset(tex,font);AssetDatabase.SaveAssetIfDirty(font);}
  wall=Mat("Plaster",new Color(.58f,.59f,.52f));green=Mat("InstitutionalGreen",new Color(.15f,.26f,.23f));floor=Mat("Linoleum",new Color(.23f,.26f,.24f));metal=Mat("Gunmetal",new Color(.07f,.085f,.08f));lightMat=Mat("Fluorescent",new Color(.62f,.82f,.75f),true);target=Mat("Target",new Color(.42f,.29f,.19f));
 }

 internal static FpsPrototype BuildPlayer(Vector3 spawn,Quaternion facing,GameBalance b,WeaponDef w,InputActionAsset controls){
  var player=new GameObject("Player");player.layer=8;player.transform.rotation=facing;player.transform.position=spawn;var cc=player.AddComponent<CharacterController>();cc.radius=b.radius;cc.skinWidth=b.controllerSkinWidth;cc.minMoveDistance=0;cc.height=b.standHeight;cc.center=Vector3.up*b.standHeight*.5f;cc.stepOffset=b.step;
  var eye=new GameObject("LeanPivot").transform;eye.SetParent(player.transform,false);eye.localPosition=Vector3.up*b.standEye;
  var camera=new GameObject("WorldCamera").AddComponent<Camera>();camera.tag="MainCamera";camera.transform.SetParent(eye,false);camera.fieldOfView=b.worldFov;camera.nearClipPlane=.04f;camera.farClipPlane=180;camera.cullingMask=~(1<<8);camera.backgroundColor=RenderSettings.fogColor;camera.clearFlags=CameraClearFlags.SolidColor;camera.gameObject.AddComponent<AudioListener>();
  var view=new GameObject("ViewmodelCamera").AddComponent<Camera>();view.transform.SetParent(eye,false);view.fieldOfView=b.viewFov;view.nearClipPlane=.01f;view.farClipPlane=3;view.useOcclusionCulling=false;view.cullingMask=1<<8;view.GetUniversalAdditionalCameraData().renderType=CameraRenderType.Overlay;camera.GetUniversalAdditionalCameraData().cameraStack.Add(view);
  var gun=new GameObject("Halden K7").transform;gun.SetParent(eye,false);gun.localPosition=new Vector3(.23f,-.24f,.45f);
  GunBox("Receiver",new Vector3(0,-.025f,.12f),new Vector3(.08f,.11f,.32f),metal,gun);
  GunBox("Barrel",new Vector3(0,0,.36f),new Vector3(.03f,.03f,.19f),metal,gun);
  GunBox("Magazine",new Vector3(0,-.15f,.08f),new Vector3(.045f,.18f,.07f),metal,gun);
  GunBox("Stock",new Vector3(0,-.04f,-.14f),new Vector3(.06f,.09f,.22f),metal,gun);
  GunBox("Rear sight base",new Vector3(0,.045f,-.03f),new Vector3(.05f,.075f,.03f),metal,gun);
  GunBox("Front sight base",new Vector3(0,.045f,.31f),new Vector3(.028f,.075f,.03f),metal,gun);
  GunBox("Rear sight left",new Vector3(-.018f,.095f,-.03f),new Vector3(.012f,.03f,.025f),metal,gun);
  GunBox("Rear sight right",new Vector3(.018f,.095f,-.03f),new Vector3(.012f,.03f,.025f),metal,gun);
  GunBox("Front sight post",new Vector3(0,.09f,.31f),new Vector3(.008f,.025f,.012f),metal,gun);
  GunBox("Left glove",new Vector3(-.05f,-.1f,.22f),new Vector3(.1f,.09f,.15f),green,gun);
  GunBox("Right glove",new Vector3(.03f,-.1f,-.02f),new Vector3(.1f,.12f,.12f),green,gun);
  var torch=new GameObject("Flashlight").AddComponent<Light>();torch.transform.SetParent(eye,false);torch.transform.localPosition=new Vector3(.1f,-.1f,.1f);torch.type=LightType.Spot;torch.spotAngle=50;torch.innerSpotAngle=30;torch.range=35;torch.intensity=12;torch.shadows=LightShadows.Soft;
  var flash=new GameObject("Muzzle flash").AddComponent<Light>();flash.transform.SetParent(gun,false);flash.transform.localPosition=Vector3.forward*.47f;flash.range=4;flash.intensity=3;flash.color=new Color(1,.65f,.28f);flash.enabled=false;
  player.AddComponent<PlayerInputRouter>().Configure(controls);
  var runtime=player.AddComponent<FpsPrototype>();runtime.balance=b;runtime.weapon=w;runtime.eye=eye;runtime.gun=gun;runtime.worldCamera=camera;runtime.flashlight=torch;runtime.muzzle=flash;
  return runtime;
 }

 static T Asset<T>(string path) where T:ScriptableObject{var a=AssetDatabase.LoadAssetAtPath<T>(Root+path);if(!a){a=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(a,Root+path);}return a;}
 static Material Mat(string name,Color c,bool glow=false){string p=Root+"Art/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.color=c;if(glow){m.EnableKeyword("_EMISSION");m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;m.SetColor("_EmissionColor",c*2);}AssetDatabase.SaveAssetIfDirty(m);return m;}
 static GameObject Box(string name,Vector3 pos,Vector3 scale,Material m,Transform parent){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=m;return o;}
 static void GunBox(string n,Vector3 p,Vector3 s,Material m,Transform parent){var o=Box(n,p,s,m,parent);o.layer=8;Object.DestroyImmediate(o.GetComponent<Collider>());}
 static void Dummy(Vector3 p,Transform parent,GameBalance b,WeaponDef w){var root=new GameObject("Reactive training silhouette");root.transform.SetParent(parent);root.transform.position=p;var t=root.AddComponent<TrainingTarget>();t.balance=b;t.weapon=w;Box("Torso",new Vector3(0,1.15f,0),new Vector3(.5f,.65f,.18f),target,root.transform);Box("Head",new Vector3(0,1.65f,0),new Vector3(.24f,.28f,.2f),target,root.transform);foreach(float x in new[]{-.17f,.17f})Box("Leg",new Vector3(x,.45f,0),new Vector3(.18f,.8f,.18f),target,root.transform);}
 static void Label(string s,Vector3 p,Quaternion rotation,float width){var o=new GameObject(s);o.transform.position=p;o.transform.rotation=rotation;var t=o.AddComponent<TextMeshPro>();t.font=font;t.text=s;t.fontSize=2;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(width,1);t.color=new Color(.75f,.82f,.72f);}
 static TMP_Text Text(Transform parent,string name,string content,Vector2 anchor,Vector2 pivot,Vector2 pos,Vector2 size,int pts){var o=new GameObject(name,typeof(RectTransform));o.transform.SetParent(parent,false);var t=o.AddComponent<TextMeshProUGUI>();t.font=font;t.text=content;t.fontSize=pts;t.color=new Color(.81f,.85f,.76f);t.raycastTarget=false;var r=t.rectTransform;r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=pos;r.sizeDelta=size;return t;}
 internal static void BuildUI(FpsPrototype p,HospitalEncounter encounter=null,Transform parent=null){var o=new GameObject("Tape HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));if(parent)o.transform.SetParent(parent,false);o.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;var scaler=o.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);
 p.rec=Text(o.transform,"REC","● REC  00:00:00",new Vector2(0,1),new Vector2(0,1),new Vector2(36,-28),new Vector2(300,40),21);
 p.compass=Text(o.transform,"Bearing","000° / ST. ALDRIC",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-30),new Vector2(290,30),16);p.compass.alignment=TextAlignmentOptions.Center;
 p.objective=Text(o.transform,"Objective","Evaluate weapon handling. Targets reset automatically.",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-76),new Vector2(700,30),18);p.objective.alignment=TextAlignmentOptions.Center;
 p.message=Text(o.transform,"Magazine check","",new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,95),new Vector2(400,40),23);p.message.alignment=TextAlignmentOptions.Center;
 Text(o.transform,"Date",System.DateTime.Now.ToString("MMM dd yyyy").ToUpperInvariant(),new Vector2(1,0),new Vector2(1,0),new Vector2(-36,25),new Vector2(200,30),16).alignment=TextAlignmentOptions.Right;
 var panel=new GameObject("Start and pause",typeof(RectTransform),typeof(UnityEngine.UI.Image));panel.transform.SetParent(o.transform,false);var r=panel.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;panel.GetComponent<UnityEngine.UI.Image>().color=new Color(.025f,.045f,.04f,.94f);panel.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;p.pausePanel=panel;
 Text(panel.transform,"Title","LOW SIGNAL",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,175),new Vector2(620,80),60).alignment=TextAlignmentOptions.Center;
 p.instructions=Text(panel.transform,"Controls","ST. ALDRIC / FIREARMS EVALUATION\n\nWASD  Move     SHIFT  Sprint forward\nC  Crouch     Z  Prone / dive     Q / E  Lean\nLMB  Fire     RMB  Iron sights     X  Fire mode\nTap R  Reload     Hold R  Check magazine\nT  Flashlight     ESC  Pause",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-5),new Vector2(760,250),23);p.instructions.alignment=TextAlignmentOptions.Center;
  var resume=MenuButton(panel.transform,"Resume",encounter?"DEPLOY":"ENTER SANDBOX",-165,out var resumeLabel);
  if(encounter){
   p.instructions.text=p.instructions.text.Replace("ST. ALDRIC / FIREARMS EVALUATION","ST. ALDRIC / CLEAN ROOM")+"\nF  Interact / hold to extract";
   p.objective.text="Enter St. Aldric Regional Hospital";
   p.objective.GetComponent<RectTransform>().sizeDelta=new Vector2(760,60);
   var feedback=new GameObject("Damage flash",typeof(RectTransform),typeof(Image));
   feedback.transform.SetParent(o.transform,false);
   feedback.transform.SetAsFirstSibling();
   var feedbackRect=feedback.GetComponent<RectTransform>();
   feedbackRect.anchorMin=Vector2.zero;
   feedbackRect.anchorMax=Vector2.one;
   feedbackRect.offsetMin=feedbackRect.offsetMax=Vector2.zero;
   var damageFlash=feedback.GetComponent<Image>();
   damageFlash.color=Color.clear;
   damageFlash.raycastTarget=false;
   encounter.ConfigureMenu(resumeLabel,damageFlash);
   UnityEventTools.AddPersistentListener(resume.onClick,encounter.StartOrRestart);
  }else UnityEventTools.AddPersistentListener(resume.onClick,p.Resume);
  var bob=MenuButton(panel.transform,"Head bob","HEAD BOB",-225,out var bobLabel);
  p.headBobLabel=bobLabel;
  UnityEventTools.AddPersistentListener(bob.onClick,p.ToggleHeadBob);
  var menuInput=new GameObject("Menu input",typeof(EventSystem),typeof(InputSystemUIInputModule));
  if(parent)menuInput.transform.SetParent(parent,false);
 }
 static Button MenuButton(Transform parent,string name,string label,float y,out TMP_Text text){
  var obj=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));
  var rect=obj.GetComponent<RectTransform>();
  rect.SetParent(parent,false);
  rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
  rect.anchoredPosition=new Vector2(0,y);
  rect.sizeDelta=new Vector2(260,44);
  obj.GetComponent<Image>().color=new Color(.17f,.28f,.24f);
  var button=obj.GetComponent<Button>();
  button.navigation=new Navigation{mode=Navigation.Mode.None};
  text=Text(rect,name+" label",label,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,rect.sizeDelta,20);
  text.alignment=TextAlignmentOptions.Center;
  return button;
 }
}
}
