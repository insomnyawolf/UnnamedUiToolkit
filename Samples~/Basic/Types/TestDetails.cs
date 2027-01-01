using System;
using UnityEngine;
using UnnamedUiToolkit;

/// <summary>
/// Conditions look for the other member in their own class, so they work the same in nested objects.
/// </summary>
[Serializable]
internal class TestDetails
{
    [HowToTest("Change Shape: only the values of that shape are visible.")]
    public TestShape Shape;

    [ShowIf(nameof(Shape), TestShape.Circle)]
    public float Radius = 1;

    [ShowIf(nameof(Shape), TestShape.Rectangle)]
    public Vector2 Size = Vector2.one;

    [HowToTest("Turn it on: Color is replaced by Texture.")]
    public bool UseTexture;

    [ShowIf(nameof(UseTexture), false)]
    public Color Color = Color.white;

    [ShowIf(nameof(UseTexture))]
    public Texture2D Texture;
}
