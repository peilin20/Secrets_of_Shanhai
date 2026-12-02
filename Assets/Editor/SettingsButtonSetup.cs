using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The settings button (inkstone, bottom-left) is one prefab: Assets/Resources/UI/SettingsOverlay.prefab.
//   • It is made automatically the first time the editor loads this script (if it doesn't exist yet).
//   • Menu 山海秘闻 → 设置按钮 → 放进所有场景: puts an instance of it into every scene in Build Settings, so you can
//     see it in the Scene view. Changes made in Prefab Mode then show up in all scenes.
//   • Menu 山海秘闻 → 设置按钮 → 重新生成预制体: rebuilds the prefab from code (overwrites your edits to it).
[InitializeOnLoad]
public static class SettingsButtonSetup
{
    const string PrefabPath = "Assets/Resources/UI/SettingsOverlay.prefab";
    const string IconPath = "Assets/Resources/UI/Settings.png";

    static SettingsButtonSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(PrefabPath)) MakePrefab();
        };
    }

    [MenuItem("山海秘闻/设置按钮/重新生成预制体")]
    static void Rebuild()
    {
        if (File.Exists(PrefabPath) &&
            !EditorUtility.DisplayDialog("重新生成设置按钮", "会覆盖你对 SettingsOverlay 预制体的修改，确定吗？", "确定", "取消")) return;
        MakePrefab();
    }

    static void MakePrefab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);   // Make sure the inkstone is a sprite.
        var go = LanguageSetting.Build();
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        Debug.Log("设置按钮：已生成预制体 " + PrefabPath + "（双击打开就能调大小和位置）");
    }

    [MenuItem("山海秘闻/设置按钮/放进所有场景")]
    static void AddToAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!File.Exists(PrefabPath)) MakePrefab();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        string current = EditorSceneManager.GetActiveScene().path;
        int added = 0;
        foreach (var entry in EditorBuildSettings.scenes)
        {
            if (!entry.enabled || !File.Exists(entry.path)) continue;
            var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
            if (Object.FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include)) continue;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = "SettingsOverlay";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            added++;
            Debug.Log("设置按钮：已放进 " + entry.path);
        }
        if (!string.IsNullOrEmpty(current)) EditorSceneManager.OpenScene(current);
        Debug.Log("设置按钮：放进了 " + added + " 个场景");
    }
}
