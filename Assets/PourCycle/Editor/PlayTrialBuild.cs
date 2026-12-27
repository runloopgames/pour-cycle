using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace PourCycle.Editor {
 public sealed class PlayTrialBuild : IPreprocessBuildWithReport {
  const string UnityActivityName="com.unity3d.player.UnityPlayerActivity";
  const string MainActionName="android.intent.action.MAIN";
  const string LauncherCategoryName="android.intent.category.LAUNCHER";
  const string UnityActivityMetaDataName="unityplayer.UnityActivity";
  const string TrialPropertyName="com.google.android.play.trials.PROGRESSION_TRIAL_ENABLED";
  static readonly XNamespace AndroidNamespace="http://schemas.android.com/apk/res/android";
  public int callbackOrder=>-1000;
  public void OnPreprocessBuild(BuildReport report){
   if(report.summary.platform!=BuildTarget.Android)return;
   if((int)PlayerSettings.Android.minSdkVersion<24)throw new BuildFailedException("Play Trials AAR requires Android API 24 or newer.");
   if(!File.Exists("Assets/Plugins/Android/playcore_trials_proguarded.aar"))throw new BuildFailedException("Google Play Trials AAR is missing.");
   if(!File.Exists("Assets/Plugins/Android/proguard-user.txt"))throw new BuildFailedException("Play Trials JNI keep rules are missing.");
   const string manifest="Assets/Plugins/Android/AndroidManifest.xml";
   ValidateManifest(manifest);
  }
  internal static void ValidateManifest(string manifestPath){
   if(!File.Exists(manifestPath))throw new BuildFailedException("Android launcher validation failed: missing "+manifestPath);
   XDocument document;
   try{document=XDocument.Load(manifestPath);}
   catch(Exception exception){throw new BuildFailedException("Android launcher validation failed: invalid AndroidManifest.xml. "+exception.Message);}
   XElement application=document.Root?.Element("application");
   if(application==null)throw new BuildFailedException("Android launcher validation failed: <application> is missing.");
   XElement unityActivity=application.Elements("activity").FirstOrDefault(activity=>AttributeValue(activity,"name")==UnityActivityName);
   if(unityActivity==null)throw new BuildFailedException("Android launcher validation failed: UnityPlayerActivity is missing. A custom manifest containing only the Play Trials property is not launchable.");
   if(!string.Equals(AttributeValue(unityActivity,"exported"),"true",StringComparison.OrdinalIgnoreCase))throw new BuildFailedException("Android launcher validation failed: UnityPlayerActivity must set android:exported=\"true\".");
   bool hasLauncherFilter=unityActivity.Elements("intent-filter").Any(filter=>filter.Elements("action").Any(action=>AttributeValue(action,"name")==MainActionName)&&filter.Elements("category").Any(category=>AttributeValue(category,"name")==LauncherCategoryName));
   if(!hasLauncherFilter)throw new BuildFailedException("Android launcher validation failed: UnityPlayerActivity requires one intent-filter containing both MAIN and LAUNCHER.");
   XElement unityActivityMetaData=unityActivity.Elements("meta-data").FirstOrDefault(metaData=>AttributeValue(metaData,"name")==UnityActivityMetaDataName);
   if(unityActivityMetaData==null||!string.Equals(AttributeValue(unityActivityMetaData,"value"),"true",StringComparison.OrdinalIgnoreCase))throw new BuildFailedException("Android launcher validation failed: unityplayer.UnityActivity metadata must remain enabled.");
   XElement trialProperty=application.Elements("property").FirstOrDefault(property=>AttributeValue(property,"name")==TrialPropertyName);
   if(trialProperty==null||!string.Equals(AttributeValue(trialProperty,"value"),"true",StringComparison.OrdinalIgnoreCase))throw new BuildFailedException("Android launcher validation failed: the Play Trials progression property must remain enabled.");
   Debug.Log("[PlayTrialBuild] Android launcher and Play Trials manifest entries are valid.");
  }
  static string AttributeValue(XElement element,string localName)=> (string)element.Attribute(AndroidNamespace+localName);
  [MenuItem("POUR CYCLE/Build Google Play AAB")]
  public static void BuildAab(){
   bool previous=EditorUserBuildSettings.buildAppBundle;
   try{
    EditorUserBuildSettings.buildAppBundle=true;Directory.CreateDirectory("Builds/Android");
    var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/PourCycle/Scenes/PourCycle.unity"},target=BuildTarget.Android,locationPathName="Builds/Android/PourCycle.aab",options=BuildOptions.None});
    if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("AAB build failed: "+report.summary.result);
   }finally{EditorUserBuildSettings.buildAppBundle=previous;}
  }
 }
}
