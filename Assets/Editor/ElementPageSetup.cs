using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu 山海秘闻 → 角色创建 → 把主元素页面放进场景:
// builds the main-element page (background, five tokens around the sun, 占卜) inside the open CharacterCreation
// scene's setup screen and links it to GameSetup, so it can be moved and resized in the Scene window.
// (Without this the game builds the same page by itself when the step starts.)
public static class ElementPageSetup
{
    const string ScenePath = "Assets/Scenes/CharacterCreation.unity";

    [MenuItem("山海秘闻/角色创建/把主元素页面放进场景")]
    static void AddToScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var setup = Object.FindAnyObjectByType<GameSetup>(FindObjectsInactive.Include);
        if (!setup || !setup.screen) { Debug.LogWarning("主元素页面：场景里没有找到 GameSetup / screen"); return; }
        if (setup.elementPage)
        {
            Selection.activeGameObject = setup.elementPage.gameObject;
            Debug.Log("主元素页面：场景里已经有了（已选中）。要重做的话先删掉它再点一次。");
            return;
        }
        Font font = setup.speciesPage && setup.speciesPage.title ? setup.speciesPage.title.font : null;
        var page = ElementPage.Build(setup.screen.transform, font);
        Undo.RegisterCreatedObjectUndo(page.gameObject, "主元素页面");
        Undo.RecordObject(setup, "主元素页面");
        setup.elementPage = page;
        EditorUtility.SetDirty(setup);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = page.gameObject;
        Debug.Log("主元素页面：已放进 CharacterCreation 场景（默认隐藏，勾选 ElementPage 就能看到并调整，调完记得取消勾选再保存）");
    }

    // Menu 山海秘闻 → 角色创建 → 把占卜页面放进场景: the same for the 占卜 paper.
    [MenuItem("山海秘闻/角色创建/把占卜页面放进场景")]
    static void AddDivinationToScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var setup = Object.FindAnyObjectByType<GameSetup>(FindObjectsInactive.Include);
        if (!setup || !setup.screen) { Debug.LogWarning("占卜页面：场景里没有找到 GameSetup / screen"); return; }
        if (setup.divinationPage)
        {
            Selection.activeGameObject = setup.divinationPage.gameObject;
            Debug.Log("占卜页面：场景里已经有了（已选中）。要重做的话先删掉它再点一次。");
            return;
        }
        var page = DivinationPage.Build(setup.screen.transform);
        Undo.RegisterCreatedObjectUndo(page.gameObject, "占卜页面");
        Undo.RecordObject(setup, "占卜页面");
        setup.divinationPage = page;
        EditorUtility.SetDirty(setup);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = page.gameObject;
        Debug.Log("占卜页面：已放进 CharacterCreation 场景（默认隐藏，勾选 DivinationPage 就能看到并调整，调完记得取消勾选再保存）");
    }
}
