using System.IO;
using UnityEditor;
using UnityEngine;

namespace CircleRoyale.EditorTools
{
    [CustomEditor(typeof(AudioOverrideBank))]
    public class AudioOverrideEditor : UnityEditor.Editor
    {
        [MenuItem("Simple Royale/Audio/Open Audio Override Bank")]
        public static void OpenOrCreateBank()
        {
            const string dir = "Assets/Resources";
            const string path = "Assets/Resources/AudioOverrideBank.asset";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var bank = AssetDatabase.LoadAssetAtPath<AudioOverrideBank>(path);
            if (bank == null)
            {
                bank = CreateInstance<AudioOverrideBank>();
                bank.SyncAllKeys();
                AssetDatabase.CreateAsset(bank, path);
                AssetDatabase.SaveAssets();
            }
            else
            {
                bank.SyncAllKeys();
                EditorUtility.SetDirty(bank);
            }

            Selection.activeObject = bank;
            EditorGUIUtility.PingObject(bank);
        }

        public override void OnInspectorGUI()
        {
            var bank = (AudioOverrideBank)target;
            if (bank.entries == null || bank.entries.Count != AudioOverrideBank.AllUsedKeys.Length)
            {
                bank.SyncAllKeys();
                EditorUtility.SetDirty(bank);
            }

            EditorGUILayout.HelpBox(
                "Alle verwendeten Sound-Keys in Simple Royale.\n" +
                "Ziehe eigene AudioClips in die gewünschten Slots — alle leeren Slots nutzen automatisch weiter die prozeduralen Sounds.",
                MessageType.Info);

            if (GUILayout.Button("Keys aktualisieren / synchronisieren"))
            {
                Undo.RecordObject(bank, "Sync Audio Keys");
                bank.SyncAllKeys();
                EditorUtility.SetDirty(bank);
            }

            EditorGUILayout.Space(6);
            serializedObject.Update();

            for (int i = 0; i < bank.entries.Count; i++)
            {
                var entry = bank.entries[i];
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(new GUIContent($"{entry.key}", entry.description), GUILayout.Width(135));
                EditorGUILayout.LabelField(entry.description, EditorStyles.miniLabel, GUILayout.Width(175));

                EditorGUI.BeginChangeCheck();
                var newClip = (AudioClip)EditorGUILayout.ObjectField(entry.overrideClip, typeof(AudioClip), false);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(bank, "Change Audio Override");
                    entry.overrideClip = newClip;
                    bank.RebuildLookup();
                    SoundLibrary.ClearCache();
                    EditorUtility.SetDirty(bank);
                }

                GUI.color = entry.overrideClip != null ? new Color(0.45f, 0.95f, 0.55f) : new Color(0.75f, 0.78f, 0.85f);
                EditorGUILayout.LabelField(entry.overrideClip != null ? "Custom" : "Prozedural", EditorStyles.miniBoldLabel, GUILayout.Width(72));
                GUI.color = Color.white;
                EditorGUILayout.EndHorizontal();
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
