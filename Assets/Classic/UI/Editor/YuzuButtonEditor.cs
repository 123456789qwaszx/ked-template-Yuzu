using Ked.Samples.UI;
using UnityEditor;
using UnityEditor.UI;
using UnityEngine;

// 기본 ButtonEditor는 Transition이 None인 버튼의 색상 필드를 숨긴다.
[CustomEditor(typeof(YuzuButton)), CanEditMultipleObjects]
internal sealed class YuzuButtonEditor : ButtonEditor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        serializedObject.Update();
        var dock = serializedObject.FindProperty("dock");
        if (dock.hasMultipleDifferentValues || !dock.boolValue) return;

        EditorGUILayout.LabelField("하단 메뉴 · 빠른 창", EditorStyles.boldLabel);
        var palette = serializedObject.FindProperty("m_Colors");
        void ColorField(string field, string label) =>
            EditorGUILayout.PropertyField(palette.FindPropertyRelative(field), new GUIContent(label));
        ColorField("m_NormalColor", "기본 글자와 아이콘");
        ColorField("m_HighlightedColor", "가리킴 · 포커스");
        ColorField("m_DisabledColor", "비활성");
        ColorField("m_SelectedColor", "실행 중 배경");
        ColorField("m_PressedColor", "누름 배경");
        EditorGUILayout.PropertyField(serializedObject.FindProperty("ink"), new GUIContent("강조 배경 위 글자와 아이콘"));
        ColorField("m_FadeDuration", "배경 전환 시간");
        serializedObject.ApplyModifiedProperties();
    }
}
