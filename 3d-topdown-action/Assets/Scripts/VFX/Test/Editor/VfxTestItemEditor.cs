using UnityEditor;

/// <summary>Test durağı seçilince efektin asset ayarlarını da aynı Inspector'da gösterir.</summary>
[CustomEditor(typeof(VfxTestItem))]
public class VfxTestItemEditor : Editor
{
    private Editor vfxEditor;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        FlipbookVfxSO vfx = ((VfxTestItem)target).vfx;
        if (vfx == null) return;

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField($"Efekt ayarları: {vfx.name}.asset (oyunu da değiştirir)", EditorStyles.boldLabel);
        CreateCachedEditor(vfx, null, ref vfxEditor);
        vfxEditor.OnInspectorGUI();
    }

    private void OnDisable()
    {
        if (vfxEditor != null) DestroyImmediate(vfxEditor);
    }
}
