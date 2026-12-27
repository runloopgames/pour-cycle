using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace PourCycle {
 [System.Serializable]
 public sealed class CustomerCheers {
  [Header("CYCLE")]
  [Range(.3f,.8f)] public float cycleSize=.55f;
  [Min(.25f)] public float cycleSeconds=.8f;
  [Range(0,55)] public float cycleJump=17;
  [Tooltip("Offset from cup gaps. Positive Y moves up.")]
  public Vector2 cupOffset=Vector2.zero;
  [Header("LEVEL CLEAR")]
  [Range(1,5)] public int perSide=3;
  [Range(.5f,1.4f)] public float clearSize=1;
  [Min(0)] public float interval=.095f;
  [Min(.4f)] public float clearSeconds=2.35f;
  [Range(0,85)] public float clearJump=39;
  public Vector2 clearPosition=new Vector2(86,-85);
  [Range(0,18)] public float tilt=8;
  [Header("Customer colors")]
  public Color[] shirts={new Color32(0,163,229,255),new Color32(255,92,108,255),
   new Color32(255,185,32,255),new Color32(140,102,240,255),new Color32(0,187,146,255),new Color32(255,122,38,255)};
  public Color[] drinks={new Color32(0,169,231,255),new Color32(177,235,17,255),
   new Color32(236,40,85,255),new Color32(255,151,44,255),new Color32(255,128,185,255),new Color32(0,207,176,255)};

  readonly List<Guest> pool=new List<Guest>();
  RectTransform layer,board;
#if UNITY_ANDROID && !UNITY_EDITOR
  RectTransform lowerCover;
  bool loggedCycle,loggedClear;
#endif
  bool crowd,right;
  int count,flavor;
  float started;

  public void Stop(){
   if(layer!=null)layer.gameObject.SetActive(false);
   count=0;
  }
  // The board is rebuilt after every pour. Keep the pooled guests alive across redraws.
  public void Detach(RectTransform safe){
   if(layer!=null&&layer.parent==board)layer.SetParent(safe,false);
  }
  public void SetBoard(RectTransform next){
   board=next;
   if(count>0&&!crowd)PlaceBehindCups();
  }
  void PlaceBehindCups(){
   layer.SetParent(board,false);
   layer.SetSiblingIndex(1); // After the paper background, before all three cups.
   layer.sizeDelta=new Vector2(1080,360);
   layer.anchoredPosition=new Vector2(540,-610);
  }
  public void Play(RectTransform safe,bool clear,int guests=1){
   Stop();
   if(layer==null){
    pool.Clear();
    layer=UiFactory.Rect(safe,"Customer cheers",540,960,1080,1920);
    layer.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
#if UNITY_ANDROID && !UNITY_EDITOR
    // Keep guests on the same unmasked UI path as the cups on Android.
    lowerCover=UiFactory.Box(layer,"Customer lower edge",540,0,1080,800,UiFactory.Paper).rectTransform;
#else
    layer.gameObject.AddComponent<RectMask2D>();
#endif
   }
   crowd=clear;
   count=clear?2*Mathf.Clamp(perSide,1,5):Mathf.Clamp(guests,1,6);
   while(pool.Count<count)pool.Add(new Guest(layer));
   for(int i=0;i<pool.Count;i++){
    pool[i].root.gameObject.SetActive(false);
    if(i>=count)continue;
    int index=flavor+i;
    var shirt=shirts!=null&&shirts.Length>0?shirts[index%shirts.Length]:Color.blue;
    pool[i].Dress(shirt,drinks!=null&&drinks.Length>0?drinks[(index+2)%drinks.Length]:Color.cyan,index%3);
   }
   if(!clear){right=(flavor%2)==1;flavor=(flavor+1)%600;}
   started=Time.unscaledTime;
   layer.gameObject.SetActive(true);
   if(clear){
    layer.SetParent(safe,false);
    layer.sizeDelta=new Vector2(1080,1920);
    layer.anchoredPosition=new Vector2(540,-960);
    layer.SetAsLastSibling();
   }else PlaceBehindCups();
#if UNITY_ANDROID && !UNITY_EDITOR
   // Cover only the area below the guest layer. Gameplay UI draws above it.
   lowerCover.anchoredPosition=new Vector2(540,-layer.rect.height-400);
   lowerCover.SetAsLastSibling();
#endif
   Tick();
  }

  public void Tick(){
   if(count==0||layer==null)return;
   float elapsed=Time.unscaledTime-started;
   float duration=Mathf.Max(.2f,crowd?clearSeconds:cycleSeconds);
   float delay=crowd?Mathf.Max(0,interval):duration*.04f;
   if(elapsed>=duration+delay*(count-1)){Stop();return;}
   for(int i=0;i<count;i++){
    var guest=pool[i];
    float t=(elapsed-i*delay)/duration;
    bool visible=t>=0&&t<1;
    if(guest.root.gameObject.activeSelf!=visible)guest.root.gameObject.SetActive(visible);
    if(!visible)continue;
    float side=((i%2==1)^(!crowd&&right))?-1:1;
    float size=crowd?clearSize*Mathf.Min(1,6f/count)*(1-.04f*(i%3)):cycleSize;
    Vector2 pos=clearPosition;
    if(crowd)pos.x+=(i/2)*(540-pos.x)/(count/2-.5f);
    else{
     // Fill each gap from back to front, keeping up to three faces visible per side.
     int row=(count-1-i)/2;
     size=Mathf.Min(cycleSize*.8f,count>4?.36f:.44f);
     pos.x=(CupView.Mouth(0).x+CupView.Mouth(1).x)*.5f+cupOffset.x;
     pos.y=cupOffset.y-14+row*91;
    }
    float u=Mathf.Clamp01(t/(crowd?.19f:.32f))-1;
    float enter=(1+2.45f*u*u*u+1.45f*u*u)*Mathf.SmoothStep(1,0,Mathf.InverseLerp(.76f,1,t));
    float wave=Mathf.Sin(t*Mathf.PI*(crowd?6:2)+i*.37f);
    float lift=(wave+1)*.5f;
    float y=pos.y+(crowd?i%3*9:0)+lift*(crowd?clearJump:cycleJump);
    guest.root.anchoredPosition=new Vector2(540+side*(pos.x-540-(1-enter)*(crowd?65:12)),
     -layer.rect.height+Mathf.LerpUnclamped(-340*size,y,enter));
    guest.root.localScale=new Vector3(side*size,size,1);
    guest.Pose(tilt*(wave*.55f+(crowd?(i%3-1)*.34f:0)),lift,enter);
#if UNITY_ANDROID && !UNITY_EDITOR
    if(i==0&&t>=.32f&&!(crowd?loggedClear:loggedCycle)){
     if(crowd)loggedClear=true;else loggedCycle=true;
     Debug.Log($"[PourCycle] Customers clear={crowd} count={count} active={guest.root.gameObject.activeInHierarchy} position={guest.root.position} scale={guest.root.lossyScale}");
    }
#endif
   }
  }

  sealed class Guest {
   static readonly Color Skin=new Color32(242,230,178,255);
   static readonly Color Blue=new Color32(0,163,229,255);
   public readonly RectTransform root;
   readonly RectTransform body,head,arm,glass;
   readonly Image liquid,shirt;
   readonly RectTransform[] tops=new RectTransform[3];

   static RectTransform Joint(Transform parent,string name,float x,float y){
    return UiFactory.Rect(parent,name,x,-y,0,0);
   }
   static void Edge(Transform parent,Vector2 a,Vector2 b){
    Vector2 mid=(a+b)*.5f;
    var edge=UiFactory.Box(parent,"Smile",mid.x,-mid.y,(b-a).magnitude+2,3,Color.black);
    edge.rectTransform.localRotation=Rot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
   }
   static Quaternion Rot(float angle){return Quaternion.Euler(0,0,angle);}

   public Guest(Transform parent){
    root=Joint(parent,"Customer",0,0);
    body=Joint(root,"Lean",-30,0);
    UiFactory.RoundBox(body,"Outline",0,-60,93,218,Color.black);
    shirt=UiFactory.RoundBox(body,"Shirt",0,-60,87,212,Blue);
    head=Joint(body,"Head",0,209);
    UiFactory.Box(head,"Outline",0,0,116,116,Color.black,true);
    UiFactory.Box(head,"Face",0,0,110,110,Skin,true);
    Vector2 a=new Vector2(-8,-21),b=new Vector2(26,-21),c=new Vector2(9,-52);
    Edge(head,a,b);Edge(head,b,c);Edge(head,c,a);

    arm=Joint(body,"Toast",-32,127);
    UiFactory.Box(arm,"Outline",0,-51,26,112,Color.black);
    UiFactory.Box(arm,"Arm",0,-51,20,106,Skin);
    glass=Joint(arm,"Glass",0,102);
    UiFactory.Box(glass,"Rim",0,-27,36,64,Color.black);
    liquid=UiFactory.Box(glass,"Drink",0,-27,30,58,Blue);
    UiFactory.Box(glass,"Reflection",-10,-30,3,39,Color.white);
    for(int j=0;j<3;j++)tops[j]=Joint(glass,"Garnish",0,59);
    UiFactory.FoamIcon(tops[0],0,-5,45);
    UiFactory.LimeSliceIcon(tops[1],8,-3,32);
    UiFactory.CherryIcon(tops[2],5,-8,38);
   }
   public void Dress(Color shirtColor,Color color,int topping){
    shirt.color=shirtColor;
    liquid.color=color;
    for(int j=0;j<tops.Length;j++)tops[j].gameObject.SetActive(j==topping);
   }
   public void Pose(float sway,float lift,float enter){
    float lean=-16+sway;
    body.localRotation=Rot(lean);
    head.localRotation=Rot(-lean*.65f+sway*.4f);
    float raise=12+(1-lift)*19+(1-enter)*32;
    arm.localRotation=Rot(raise-lean);
    glass.localRotation=Rot(-raise*.83f);
   }
  }
 }
}
