#if UNITY_EDITOR_WIN && UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace PourCycle.Editor {
 [InitializeOnLoad]
 static class SimulatorShiftInput {
  static SimulatorShiftInput(){
   EditorApplication.update+=Refresh;
   AssemblyReloadEvents.beforeAssemblyReload+=()=>BindSimulator(null);
  }
  static void Refresh(){
   var window=EditorWindow.focusedWindow;
   BindSimulator(EditorApplication.isPlaying&&!EditorApplication.isPaused&&window!=null&&
    window.GetType().Name=="SimulatorWindow"?window.rootVisualElement:null);
  }
  static VisualElement simulatorRoot;
  static void BindSimulator(VisualElement root){
   if(root==simulatorRoot)return;
   if(simulatorRoot!=null){
    simulatorRoot.UnregisterCallback<MouseDownEvent>(ForwardShiftMouse,TrickleDown.TrickleDown);
    simulatorRoot.UnregisterCallback<MouseMoveEvent>(ForwardShiftMouse,TrickleDown.TrickleDown);
    simulatorRoot.UnregisterCallback<MouseUpEvent>(ForwardShiftMouse,TrickleDown.TrickleDown);
   }
   simulatorRoot=root;
   if(root==null)return;
   root.RegisterCallback<MouseDownEvent>(ForwardShiftMouse,TrickleDown.TrickleDown);
   root.RegisterCallback<MouseMoveEvent>(ForwardShiftMouse,TrickleDown.TrickleDown);
   root.RegisterCallback<MouseUpEvent>(ForwardShiftMouse,TrickleDown.TrickleDown);
  }
  // Unity 2022.3's TouchEventManipulator only accepts unmodified left clicks.
  // Keep physical Shift for gameplay, but forward a plain mouse event to DeviceView.
  static void ForwardShiftMouse<T>(T evt) where T:MouseEventBase<T>,new(){
   if(!Application.isPlaying||!evt.shiftKey||evt.altKey||evt.ctrlKey||evt.commandKey)return;
   bool move=evt is MouseMoveEvent;
   if(move?(evt.pressedButtons&1)==0:evt.button!=0)return;
   var target=evt.target as VisualElement;
   while(target!=null&&target.GetType().FullName!="UnityEditor.DeviceSimulation.DeviceView")target=target.parent;
   if(target==null)return;
   var mouse=new Event{
    type=move?EventType.MouseDrag:evt is MouseDownEvent?EventType.MouseDown:EventType.MouseUp,
    button=0,mousePosition=evt.mousePosition,delta=evt.mouseDelta,clickCount=evt.clickCount,
    modifiers=evt.modifiers&~EventModifiers.Shift
   };
   using(var plain=MouseEventBase<T>.GetPooled(mouse)){
    plain.target=target;
    evt.StopImmediatePropagation();
    target.SendEvent(plain);
   }
  }
 }
}
#endif
