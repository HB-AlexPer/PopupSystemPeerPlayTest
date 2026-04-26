#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace PopupSystem.Editor
{
    [CustomPropertyDrawer(typeof(SortingLayerNameAttribute))]
    public sealed class SortingLayerNameDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            var layers = SortingLayer.layers;
            var names = new string[layers.Length];
            for (int i = 0; i < layers.Length; i++) names[i] = layers[i].name;

            int selected = Mathf.Max(0, System.Array.IndexOf(names, property.stringValue));

            EditorGUI.BeginChangeCheck();
            int next = EditorGUI.Popup(position, label.text, selected, names);
            if (EditorGUI.EndChangeCheck()) property.stringValue = names[next];
        }
    }
}
#endif