using UnityEditor;
using UnityEditor.UI;
using UnityEngine.UI;

// ButtonEditor는 Button의 프로퍼티까지만 그린다. 선택지의 참조와 상태별 색도 노출한다.
[CustomEditor(typeof(CustomOptionItem)), CanEditMultipleObjects]
internal sealed class CustomOptionItemEditor : ButtonEditor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        serializedObject.Update();
        if (((CustomOptionItem)target).transition == Selectable.Transition.None)
        {
            var sprites = serializedObject.FindProperty("m_SpriteState");
            EditorGUILayout.PropertyField(sprites.FindPropertyRelative("m_SelectedSprite"));
            EditorGUILayout.PropertyField(sprites.FindPropertyRelative("m_DisabledSprite"));
        }

        var property = serializedObject.FindProperty("_label");
        do EditorGUILayout.PropertyField(property, true);
        while (property.NextVisible(false));
        serializedObject.ApplyModifiedProperties();
    }
}
