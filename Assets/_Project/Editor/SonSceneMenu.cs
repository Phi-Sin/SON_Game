using UnityEditor;
using UnityEditor.SceneManagement;

namespace SON.EditorTools
{
    /// <summary>Lối tắt mở các scene nền móng.</summary>
    public static class SonSceneMenu
    {
        const string PersistentCore = "Assets/_Project/Scenes/PersistentCore.unity";
        const string SandboxGreybox = "Assets/_Project/Scenes/Sandbox_Greybox.unity";

        [MenuItem("SON/Scenes/Open Sandbox (Core + Greybox)")]
        static void OpenSandbox()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(PersistentCore, OpenSceneMode.Single);
            EditorSceneManager.OpenScene(SandboxGreybox, OpenSceneMode.Additive);
        }
    }
}
