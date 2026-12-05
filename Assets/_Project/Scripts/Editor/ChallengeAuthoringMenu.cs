using System.IO;
using CanYouHitThat.Data;
using UnityEditor;
using UnityEngine;

namespace CanYouHitThat.EditorTools
{
    public static class ChallengeAuthoringMenu
    {
        const string Folder = "Assets/_Project/Resources/" + ChallengeLibrary.ResourcesFolder;

        /// <summary>
        /// Writes the built-in placeholder challenges as editable assets. Once assets exist the game
        /// loads them instead of the code defaults, so tuning happens in the Inspector.
        /// </summary>
        [MenuItem("Can You Hit That/Export Default Challenges To Assets")]
        static void ExportDefaults()
        {
            Directory.CreateDirectory(Folder);
            int created = 0;
            foreach (var c in ChallengeLibrary.CreateDefaults())
            {
                string path = $"{Folder}/{c.name}.asset";
                if (File.Exists(path)) { Object.DestroyImmediate(c); continue; }
                AssetDatabase.CreateAsset(c, path);
                created++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[CanYouHitThat] Created {created} challenge asset(s) in {Folder}");
        }
    }
}
