using Pecunia.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Pecunia.EditorTools
{
    public static class AddAudio
    {
        [MenuItem("Pecunia/Add audio to scene")]
        static void Create()
        {
            var audio = Object.FindAnyObjectByType<GameAudio>();
            if (audio == null)
            {
                var holder = new GameObject("Audio");
                audio = holder.AddComponent<GameAudio>();
                audio.sfxSource = Source(holder);
                audio.musicA = Source(holder);
                audio.musicB = Source(holder);
                Undo.RegisterCreatedObjectUndo(holder, "Pecunia audio");
                EditorSceneManager.MarkSceneDirty(holder.scene);
            }

            Selection.activeGameObject = audio.gameObject;
        }

        static AudioSource Source(GameObject holder)
        {
            var source = holder.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }
    }
}
