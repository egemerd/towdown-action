using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

/// <summary>
/// Unity uzun listeleri küçük bir kutuya sıkıştırıp içinde kaydırır. Bu inspector'da listeler tam boy açılır,
/// böylece bir fazın bütün ayarları tek bakışta görünür.
/// </summary>
public abstract class FullHeightListEditor : Editor
{
    public override VisualElement CreateInspectorGUI()
    {
        var root = new VisualElement();
        InspectorElement.FillDefaultInspector(root, serializedObject, this);

        // Listeler ancak faz veya saldırı açılınca oluşur, o yüzden ara ara bakılır
        root.schedule.Execute(() => root.Query<ListView>().ForEach(list => list.style.maxHeight = StyleKeyword.None)).Every(200);
        return root;
    }
}

[CustomEditor(typeof(BossLevelSO))]
public class BossLevelSOEditor : FullHeightListEditor { }

[CustomEditor(typeof(BossAttackSO), editorForChildClasses: true)]
public class BossAttackSOEditor : FullHeightListEditor { }

[CustomEditor(typeof(WallUpgradeSO))]
public class WallUpgradeSOEditor : FullHeightListEditor { }

[CustomEditor(typeof(WaveSO))]
public class WaveSOEditor : FullHeightListEditor { }
