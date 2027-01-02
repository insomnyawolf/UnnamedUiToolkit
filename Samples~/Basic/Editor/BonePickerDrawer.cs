using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using UnnamedUiToolkit;

/// <summary>
/// Opens a SearchPopup from our own button, with a text at the right and suggested options.
/// </summary>
internal class BonePickerDrawer : AttributeDrawer<BonePickerAttribute>
{
    private static readonly string[] SuggestedBones = { "Hips", "Head" };

    public override VisualElement After(BonePickerAttribute bonePicker, DrawContext context)
    {
        // The popup doesn't move the suggested ones, so they are put first here
        var bones = SuggestedBones.Union(Enum.GetNames(typeof(HumanBodyBones))).ToList();
        var options = bones
            .Select(bone => new SearchOption(bone, FindSide(bone), isSuggested: SuggestedBones.Contains(bone)))
            .ToList();

        var button = new Button { text = "Choose a bone" };

        button.clicked += () => new SearchPopup(options, index => Save(bones[index], context)).Show(button);

        return button;
    }

    private static string FindSide(string bone)
    {
        if (bone.StartsWith("Left")) return "Left";
        if (bone.StartsWith("Right")) return "Right";

        return "Center";
    }

    private static void Save(string bone, DrawContext context)
    {
        // Through the property, so undo, prefabs and several selected objects work
        context.SerializedObject.FindProperty(context.Path).stringValue = bone;
        context.SerializedObject.ApplyModifiedProperties();
    }
}
