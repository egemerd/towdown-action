using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

/// <summary>Sadece seçili şeklin kullandığı alanları gösterir.</summary>
[CustomPropertyDrawer(typeof(AttackArea))]
public class AttackAreaDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        var root = new Foldout { text = property.displayName, value = true };

        SerializedProperty shape = property.FindPropertyRelative(nameof(AttackArea.shape));
        var size = new PropertyField(property.FindPropertyRelative(nameof(AttackArea.size)));
        var inner = new PropertyField(property.FindPropertyRelative(nameof(AttackArea.innerSize)), "Güvenli iç yarıçap");
        var angle = new PropertyField(property.FindPropertyRelative(nameof(AttackArea.angle)), "Açıklık (derece)");
        var width = new PropertyField(property.FindPropertyRelative(nameof(AttackArea.width)), "Genişlik");

        root.Add(new PropertyField(shape, "Şekil"));
        root.Add(size);
        root.Add(inner);
        root.Add(angle);
        root.Add(width);

        void Refresh()
        {
            var current = (AttackShape)shape.enumValueIndex;
            size.label = current == AttackShape.Strip ? "Uzunluk" : "Yarıçap";
            Show(inner, current == AttackShape.Ring);
            Show(angle, current == AttackShape.Cone);
            Show(width, current == AttackShape.Strip);
        }

        root.TrackPropertyValue(shape, _ => Refresh());
        Refresh();
        return root;
    }

    private static void Show(VisualElement element, bool visible) =>
        element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
}
