#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CircleRoyale.Editor
{
    public static class CircleRoyaleEditorSetup
    {
        [MenuItem("Circle Royale/Generate Editable Weapon & Heal Database Asset")]
        public static void GenerateDatabaseAsset()
        {
            string dir = "Assets/Resources/Data";
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string assetPath = $"{dir}/CircleRoyaleDatabase.asset";
            var existing = AssetDatabase.LoadAssetAtPath<WeaponDatabase>(assetPath);
            if (existing == null)
            {
                var db = ScriptableObject.CreateInstance<WeaponDatabase>();
                db.PopulateDefaults();
                AssetDatabase.CreateAsset(db, assetPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Selection.activeObject = db;
                Debug.Log($"[Circle Royale] WeaponDatabase created at {assetPath}. You can fine-tune all 30 weapons and 5 heal items in the Inspector!");
            }
            else
            {
                Selection.activeObject = existing;
                Debug.Log($"[Circle Royale] Selected existing WeaponDatabase at {assetPath}.");
            }
        }
    }
}
#endif
