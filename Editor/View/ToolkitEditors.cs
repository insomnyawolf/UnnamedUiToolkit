using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Only used when nothing more specific exists.
    /// Tools that embed it through OnInspectorGUI get Unity's default inspector.
    /// </summary>
    public abstract class ToolkitEditor : Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            // Missing scripts
            if (target == null) return base.CreateInspectorGUI();

            if (TypeModel.IsRootTarget(target.GetType())) return new ToolkitView(serializedObject);

            var root = new VisualElement();

            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            return root;
        }
    }

    [CanEditMultipleObjects]
    [CustomEditor(typeof(MonoBehaviour), editorForChildClasses: true, isFallback = true)]
    internal sealed class ToolkitMonoBehaviourEditor : ToolkitEditor { }

    [CanEditMultipleObjects]
    [CustomEditor(typeof(ScriptableObject), editorForChildClasses: true, isFallback = true)]
    internal sealed class ToolkitScriptableObjectEditor : ToolkitEditor { }
}
