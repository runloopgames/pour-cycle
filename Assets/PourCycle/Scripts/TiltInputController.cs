using UnityEngine;
namespace PourCycle {
#if UNITY_EDITOR_WIN && UNITY_EDITOR
 // Capture the modifier before the Simulator converts the mouse press to a touch.
 public sealed class PourSimulatorInput : UnityEditor.DeviceSimulation.DeviceSimulatorPlugin {
  public override string title=>"Pour Cycle Input";
  static bool shifted;
  static double pressedAt;
  static Vector2 position;
  public override void OnCreate(){deviceSimulator.touchScreenInput+=Capture;}
  public override void OnDestroy(){deviceSimulator.touchScreenInput-=Capture;shifted=false;}
  void Capture(UnityEditor.DeviceSimulation.TouchEvent touch){
   if(touch.phase==UnityEditor.DeviceSimulation.TouchPhase.Canceled)shifted=false;
   if(touch.phase!=UnityEditor.DeviceSimulation.TouchPhase.Began)return;
   shifted=Application.isPlaying&&((Event.current!=null&&Event.current.shift)||TiltInputController.PhysicalShift);
   pressedAt=UnityEditor.EditorApplication.timeSinceStartup;
   position=touch.position;
  }
  public static bool Consume(RectTransform button){
   bool match=shifted&&UnityEditor.EditorApplication.timeSinceStartup-pressedAt<.6&&
    RectTransformUtility.RectangleContainsScreenPoint(button,position);
   shifted=false;
   return match;
  }
 }
#endif
 public sealed class TiltInputController : MonoBehaviour {
  [Range(.05f,.8f)] public float TiltThreshold=.25f;
  [Range(.01f,.3f)] public float Hysteresis=.08f;
  [Range(.1f,.8f)] public float PourThreshold=.38f;
  public float FilterSpeed=10; public int Direction=1; public bool LeftHand;
  float neutral, filtered, sum, elapsed; int samples; bool active;
  bool pourActive;
  public bool Calibrating => elapsed<.6f;
  public bool Modifier => ReadTilt(active);
  public bool PourModifier => ReadTilt(pourActive);
#if UNITY_EDITOR_WIN && UNITY_EDITOR
  // Simulator pointer events can arrive before the play view gains keyboard focus.
  [System.Runtime.InteropServices.DllImport("user32.dll")]
  static extern short GetAsyncKeyState(int virtualKey);
  static bool Down(int key)=>(GetAsyncKeyState(key)&0x8000)!=0;
  internal static bool PhysicalShift=>Down(0x10);
  // The simulator can dispatch a mouse-generated touch after the Shift key-up.
  // Remember only an unused Shift press, never the previous button's modifier.
  bool simulatorShiftDown;
  double pendingUntil;
  public bool ShiftPending=>UnityEditor.EditorApplication.timeSinceStartup<pendingUntil;
  public void ClearPendingShift(){pendingUntil=0;}
  public bool SampleSimulatorShift(bool down,bool consume){
   var window=UnityEditor.EditorWindow.focusedWindow;
   if(window==null||window.GetType().Name!="SimulatorWindow"||
      !UnityEditorInternal.InternalEditorUtility.isApplicationActive){
    simulatorShiftDown=false;
    ClearPendingShift();
    return false;
   }
   if(down&&!simulatorShiftDown)pendingUntil=double.PositiveInfinity;
   if(!down&&simulatorShiftDown&&ShiftPending)
    pendingUntil=UnityEditor.EditorApplication.timeSinceStartup+1.0;
   simulatorShiftDown=down;
   bool matched=down||ShiftPending;
   if(consume)ClearPendingShift();
   return matched;
  }
  int sampledFrame=-1;
  bool select,space;
  static bool SimulatorUnderPointer(){
   var window=UnityEditor.EditorWindow.mouseOverWindow;
   return window!=null&&window.GetType().Name=="SimulatorWindow";
  }
  public bool SelectPressed {get;private set;}
  public bool SpacePressed {get;private set;}
  public bool SpaceReleased {get;private set;}
  public void SampleKeys(){
   if(sampledFrame==Time.frameCount)return;
   sampledFrame=Time.frameCount;
   var window=UnityEditor.EditorWindow.focusedWindow;
   string view=window!=null?window.GetType().Name:"";
   bool focused=UnityEditorInternal.InternalEditorUtility.isApplicationActive&&
    (view=="SimulatorWindow"||view=="GameView"||SimulatorUnderPointer())&&!UnityEditor.EditorGUIUtility.editingTextField;
   bool a=Input.GetKey(KeyCode.A)||Input.GetKeyDown(KeyCode.A)||(focused&&Down(0x41));
   bool bar=Input.GetKey(KeyCode.Space)||Input.GetKeyDown(KeyCode.Space)||(focused&&Down(0x20));
   SelectPressed=a&&!select;
   SpacePressed=bar&&!space;
   SpaceReleased=!bar&&space;
   select=a;space=bar;
  }
#endif
  bool ReadTilt(bool sensor){
#if UNITY_EDITOR_WIN && UNITY_EDITOR
   // Read Shift at the actual SELECT/POUR event, independent of the A/Space edge cache.
   if(UnityEditorInternal.InternalEditorUtility.isApplicationActive&&PhysicalShift)return true;
#endif
#if UNITY_EDITOR
   // Device Simulator can report a mobile platform while running in the Editor.
   if(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift))return true;
#endif
   return Application.isMobilePlatform ? sensor : Input.GetKey(KeyCode.LeftShift);
  }
  public void Calibrate() {elapsed=0;sum=0;samples=0;active=false;filtered=0;
#if UNITY_EDITOR_WIN && UNITY_EDITOR
   ClearPendingShift();
#endif
   pourActive=false;
  }
  void OnEnable(){Calibrate();}
  void OnApplicationFocus(bool focus){if(focus) Calibrate();}
#if UNITY_EDITOR
  bool lastTilt;
#endif
  void Update() {
#if UNITY_EDITOR
   bool tilted=Modifier;
#if UNITY_EDITOR_WIN && UNITY_EDITOR
   SampleSimulatorShift(tilted,false);
#endif
   if(tilted!=lastTilt){
    lastTilt=tilted;
    var window=UnityEditor.EditorWindow.focusedWindow;
    Debug.Log("[PourCycle] TILT "+(tilted?"ON":"OFF")+" focus="+(window==null?"none":window.GetType().Name));
   }
#endif
   float rawTiltX=Input.acceleration.x;
   if(Calibrating) {elapsed+=Time.unscaledDeltaTime;sum+=rawTiltX;samples++;neutral=sum/samples;return;}
   float tiltDelta=rawTiltX-neutral;
   float effectiveTilt=LeftHand?-tiltDelta:tiltDelta;
   filtered=Mathf.Lerp(filtered,effectiveTilt,1-Mathf.Exp(-FilterSpeed*Time.unscaledDeltaTime));
   float amount=filtered*Mathf.Sign(Direction==0?1:Direction);
   active=amount>(active ? Mathf.Max(.01f,TiltThreshold-Hysteresis) : TiltThreshold);
   pourActive=amount>(pourActive ? Mathf.Max(.01f,PourThreshold-Hysteresis) : PourThreshold);
  }
 }
}
