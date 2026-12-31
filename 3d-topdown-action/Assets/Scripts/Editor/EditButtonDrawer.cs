using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[CustomPropertyDrawer(typeof(EditButtonAttribute))]
public class EditButtonDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        var field = new ObjectField(property.displayName) { objectType = AssetType, allowSceneObjects = false };
        field.AddToClassList(ObjectField.alignedFieldUssClassName);

        var edit = new Button { text = "Düzenle" };
        edit.clicked += () => EditorUtility.OpenPropertyEditor(field.value);
        edit.SetEnabled(property.objectReferenceValue != null);
        field.RegisterValueChangedCallback(change => edit.SetEnabled(change.newValue != null));
        field.Add(edit);

        field.BindProperty(property);
        return field;
    }

    // Listelerde fieldInfo listenin kendisidir
    private Type AssetType
    {
        get
        {
            Type type = fieldInfo.FieldType;
            if (type.IsArray) return type.GetElementType();
            return type.IsGenericType ? type.GetGenericArguments()[0] : type;
        }
    }
}
