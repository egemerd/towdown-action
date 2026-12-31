using UnityEditor;
using UnityEngine;

/// <summary>
/// Oyun çalışırken her faz için bir buton gösterir: Level asset'inde bir ayarı değiştirip fazı baştan denemek için.
/// </summary>
[CustomEditor(typeof(BossLevelDirector))]
public class BossLevelDirectorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var director = (BossLevelDirector)target;
        if (director.Level == null) return;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Fazı baştan başlat", EditorStyles.boldLabel);
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Oyun çalışırken buradan istediğin faza geçebilirsin.", MessageType.Info);
            return;
        }

        for (int i = 0; i < director.Level.phases.Count; i++)
        {
            if (GUILayout.Button($"{i + 1}. {director.Level.phases[i].name}")) director.RestartFromPhase(i);
        }
    }
}
