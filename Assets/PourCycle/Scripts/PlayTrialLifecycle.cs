#if UNITY_ANDROID || UNITY_EDITOR
using UnityEngine;
namespace PourCycle {
 // Google Play owns expiration and the purchase paywall. A status is not a license verdict.
 // UNKNOWN cannot clear a previously saved completion.
 public sealed class PlayTrialLifecycle : MonoBehaviour {
  public PlayTrialStatus Status {get;private set;}=PlayTrialStatus.Unknown;
  public IPlayTrialService Service {private get;set;}=new PlayTrialService();
  public event System.Action<PlayTrialStatus> Refreshed;
  void Awake(){RefreshStatus();}
  public void RefreshStatus(){
   try{Status=Service!=null?Service.CheckStatus():PlayTrialStatus.Unknown;}
   catch(System.Exception e){Status=PlayTrialStatus.Unknown;PlayTrialService.Log("[PlayTrial] Status check failed: "+e.Message);}
   Refreshed?.Invoke(Status);
  }
  void OnApplicationPause(bool paused){if(paused)PlayerPrefs.Save();else RefreshStatus();}
  void OnApplicationFocus(bool focused){if(focused)RefreshStatus();}
 }
}
#endif
