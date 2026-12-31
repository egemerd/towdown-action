using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

/// <summary>Fazın saldırı listesinde saldırıyı ve sıklığını açılır başlık olmadan, alt alta gösterir.</summary>
[CustomPropertyDrawer(typeof(BossAttackChoice))]
public class BossAttackChoiceDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        var root = new VisualElement();
        root.Add(new PropertyField(property.FindPropertyRelative(nameof(BossAttackChoice.attack))));
        root.Add(new PropertyField(property.FindPropertyRelative(nameof(BossAttackChoice.weight))));
        return root;
    }
}
