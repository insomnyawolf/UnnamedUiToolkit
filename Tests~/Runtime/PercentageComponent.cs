using System;
using UnityEngine;

namespace UnnamedUiToolkit.Tests
{
    // It has its own file because Unity can't save it in a prefab otherwise
    [UnnamedUiToolkit]
    [AddComponentMenu("")]
    public class PercentageComponent : MonoBehaviour
    {
        [Tooltip("tip")]
        [OnChange(nameof(Changed))]
        [Percentage(0.5f, 2)] public float Strength = 1;

        [Percentage(0, 1)] public int Whole;

        [OnChange(nameof(Changed))]
        [Percentage(0.5f, 2)] public float Runtime { get; set; } = 1;

        [Percentage(0, 1)] public float Computed => Strength / 2;
        [Percentage(0, 1)] public int RuntimeWhole { get; set; }

        [Percentage(0, 1)]
        [field: SerializeField] public float Auto { get; set; } = 1;

        [NonSerialized, Percentage(0, 1)] public float NotSerialized = 0.25f;

        [Percentage(0, 1)] public double Precise = 0.25;
        [Percentage(0, 1)] public double RuntimePrecise { get; set; } = 0.25;
        [Range(0.5f, 2)] public float Ranged = 1;
        [Percentage(0, 1)] public float[] Several = { 0.25f, 0.5f };
        [Show] public PercentageInner Nested { get; set; } = new();

        public int Last;

        [HideInInspector] public int ChangeCount;

        private void Changed() => ChangeCount++;
    }
}
