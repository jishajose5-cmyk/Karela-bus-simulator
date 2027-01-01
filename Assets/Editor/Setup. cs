#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Setup {
  public static void Prepare() {
    Directory.CreateDirectory("Assets/Resources");
    AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), "Assets/Resources/Base.mat");
    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    EditorSceneManager.SaveScene(scene, "Assets/Main.unity");
    EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Main.unity", true) };
    PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
    PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.keralabus.simulator");
    PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
    PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
    AssetDatabase.SaveAssets();
  }
}
#endif
