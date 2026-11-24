using UnityEngine;
using UnityEditor;
using LowSignal.Core;
namespace LowSignal.Editor {
public static class PrototypeValidation {
 [MenuItem("Tools/Prototype/Validate FPS Sandbox")]
 public static void Validate(){
 var p=Object.FindAnyObjectByType<FpsPrototype>();
 if(!p||!p.balance||!p.weapon||!p.eye||!p.gun||!p.worldCamera||!p.flashlight||!p.muzzle||!p.pausePanel||!p.rec||!p.message||!p.headBobLabel)throw new System.InvalidOperationException("Prototype references missing.");
 if(!p.TryGetComponent<PlayerInputRouter>(out var input)||!input.Controls||!p.GetComponent<PlayerMotor>()||!p.GetComponent<PlayerLook>())throw new System.InvalidOperationException("Player controllers or GameControls missing.");
 if(string.IsNullOrWhiteSpace(p.weapon.id)||p.weapon.capacity<=0||p.weapon.rpm<=0||p.balance.sprintDuration<=0)throw new System.InvalidOperationException("Invalid prototype tuning.");
#if UNITY_6000_6_OR_NEWER
 if(Object.FindObjectsByType<TrainingTarget>().Length!=4)throw new System.InvalidOperationException("Expected four training targets.");
#else
 if(Object.FindObjectsByType<TrainingTarget>(FindObjectsSortMode.None).Length!=4)throw new System.InvalidOperationException("Expected four training targets.");
#endif
 if(p.worldCamera.GetComponent<AudioListener>()==null)throw new System.InvalidOperationException("Missing listener.");
 Debug.Log("FPS prototype validation passed. Full item/level validation is pending T08.");
 }
}
}
