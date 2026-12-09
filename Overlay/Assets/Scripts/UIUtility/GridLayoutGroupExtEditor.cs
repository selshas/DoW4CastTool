#if UNITY_EDITOR

using UnityEngine.UI;

namespace UnityEditor.UI
{
    [CustomEditor(typeof(GridLayoutGroupExt), true)]
    [CanEditMultipleObjects]
    /// <summary>
    /// Custom Editor for the HorizontalOrVerticalLayoutGroupEditor Component.
    /// Extend this class to write a custom editor for a component derived from HorizontalOrVerticalLayoutGroupEditor.
    /// </summary>
    public class GridLayoutGroupExtEditor : Editor
    {
        private SerializedProperty m_cellSizeAutoDistribution;
        private SerializedProperty m_cellAspectRatioControl;
        private SerializedProperty m_cellAspectRatio;

        private SerializedProperty m_Padding;
        private SerializedProperty m_CellSize;
        private SerializedProperty m_Spacing;
        private SerializedProperty m_StartCorner;
        private SerializedProperty m_StartAxis;
        private SerializedProperty m_ChildAlignment;
        private SerializedProperty m_Constraint;
        private SerializedProperty m_ConstraintCount;

        protected virtual void OnEnable()
        {
            m_cellSizeAutoDistribution = serializedObject.FindProperty("m_cellSizeAutoDistribution");
            m_cellAspectRatioControl = serializedObject.FindProperty("m_cellAspectRatioControl");
            m_cellAspectRatio = serializedObject.FindProperty("m_cellAspectRatio");

            m_Padding = serializedObject.FindProperty("m_Padding");
            m_CellSize = serializedObject.FindProperty("m_CellSize");
            m_Spacing = serializedObject.FindProperty("m_Spacing");
            m_StartCorner = serializedObject.FindProperty("m_StartCorner");
            m_StartAxis = serializedObject.FindProperty("m_StartAxis");
            m_ChildAlignment = serializedObject.FindProperty("m_ChildAlignment");
            m_Constraint = serializedObject.FindProperty("m_Constraint");
            m_ConstraintCount = serializedObject.FindProperty("m_ConstraintCount");

            return;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(m_Padding, true);
            EditorGUILayout.PropertyField(m_cellSizeAutoDistribution, true);

            if (!m_cellSizeAutoDistribution.boolValue)
            { 
                EditorGUILayout.PropertyField(m_CellSize, true);
            }
            else
            {
                EditorGUILayout.PropertyField(m_cellAspectRatioControl, true);

                if (m_cellAspectRatioControl.intValue == (int)GridLayoutGroupExt.CellSizeControl.ConstraintAxisControlsOther)
                {
                    var value = m_CellSize.vector2Value;
                    var aspectRatio = (m_Constraint.intValue) switch
                    {
                        (int)GridLayoutGroup.Constraint.FixedColumnCount => (value.x == 0) ? 0 : (value.y / value.x),
                        (int)GridLayoutGroup.Constraint.FixedRowCount => (value.y == 0) ? 0 : (value.x / value.y),
                        _ => -1
                    };

                    if (m_Constraint.intValue != (int)GridLayoutGroup.Constraint.Flexible)
                    {
                        var rect = EditorGUILayout.GetControlRect();
                        var label = EditorGUI.BeginProperty(rect, EditorGUIUtility.TrTextContent("AspectRatio"), m_cellAspectRatio);
                        {
                            EditorGUI.indentLevel++;
                            EditorGUI.BeginChangeCheck();
                            aspectRatio = EditorGUI.FloatField(rect, label, aspectRatio);
                            if (EditorGUI.EndChangeCheck())
                                m_cellAspectRatio.floatValue = aspectRatio;
                            EditorGUI.indentLevel--;
                        }
                        EditorGUI.EndProperty();
                    }
                }
                else // Fixed CellSize
                {
                    var value = m_CellSize.vector2Value;
                    m_cellAspectRatio.floatValue = -1;

                    if (m_Constraint.intValue != (int)GridLayoutGroup.Constraint.Flexible)
                    {
                        var rect = EditorGUILayout.GetControlRect();
                        var label = EditorGUI.BeginProperty(
                            rect,
                            EditorGUIUtility.TrTextContent((m_Constraint.intValue) switch
                            {
                                (int)GridLayoutGroup.Constraint.FixedColumnCount => "Cell Height",
                                (int)GridLayoutGroup.Constraint.FixedRowCount => "Cell Width",
                                _ => ""
                            }),
                            m_CellSize
                        );
                        {
                            EditorGUI.indentLevel++;
                            EditorGUI.BeginChangeCheck();
                            switch (m_Constraint.intValue)
                            {
                                case (int)GridLayoutGroup.Constraint.FixedColumnCount:
                                    value.y = EditorGUI.FloatField(rect, label, value.y);
                                    break;

                                case (int)GridLayoutGroup.Constraint.FixedRowCount:
                                    value.x = EditorGUI.FloatField(rect, label, value.x);
                                    break;

                                default:
                                    break;
                            }
                            if (EditorGUI.EndChangeCheck())
                                m_CellSize.vector2Value = value;
                            EditorGUI.indentLevel--;
                        }
                        EditorGUI.EndProperty();
                    }
                }
            }

            EditorGUILayout.PropertyField(m_Spacing, true);
            EditorGUILayout.PropertyField(m_StartCorner, true);
            EditorGUILayout.PropertyField(m_StartAxis, true);
            EditorGUILayout.PropertyField(m_ChildAlignment, true);
            EditorGUILayout.PropertyField(m_Constraint, true);
            if (m_Constraint.enumValueIndex > 0)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(m_ConstraintCount, true);
                EditorGUI.indentLevel--;
            }

            if (m_cellSizeAutoDistribution.boolValue && m_Constraint.intValue == (int)GridLayoutGroup.Constraint.Flexible)
                EditorGUILayout.HelpBox("Auto distribution does not support 'Flexible' constraint.", MessageType.Error);

            serializedObject.ApplyModifiedProperties();

            return;
        }

    } // Class End

}

#endif