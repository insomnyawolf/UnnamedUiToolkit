using System;

/// <summary>
/// Adds a button below a string, which opens a search to choose a bone.
/// It is defined by BonePickerDrawer, in the Editor folder.
/// </summary>
[AttributeUsage(AttributeTargets.Field, Inherited = true)]
internal class BonePickerAttribute : Attribute { }
