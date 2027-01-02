using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Inherit from it to design the banner of your own attribute. It is found automatically.
    /// </summary>
    public abstract class BannerDrawer<TBanner> : AttributeDrawer<TBanner>
        where TBanner : BannerAttribute
    {
        // Smaller differences are only rounding
        private const float FillWidthTolerance = 0.5f;

        /// <summary>
        /// Return any element, or change the one of the base method. Its parts are called
        /// "icon", "texts", "title", "description" and "tag". The result is made as wide as the inspector.
        /// </summary>
        protected virtual VisualElement Create(TBanner banner, DrawContext context) => new BannerView(banner);

        public sealed override VisualElement Before(TBanner banner, DrawContext context)
        {
            // Separate, so the margins of the design are left alone
            var area = new VisualElement();

            area.Add(Create(banner, context));
            area.RegisterCallback<GeometryChangedEvent>(_ => FillWidth(area));

            return area;
        }

        /// <summary>The inspector keeps space free at its sides, and the banner has to cover it.</summary>
        private static void FillWidth(VisualElement area)
        {
            var inspector = area.GetFirstAncestorOfType<InspectorElement>();

            if (inspector == null) return;

            var leftGap = area.worldBound.xMin - inspector.worldBound.xMin;
            var rightGap = inspector.worldBound.xMax - area.worldBound.xMax;

            // Changing a margin leads back here, so stop once it fits
            if (Mathf.Abs(leftGap) > FillWidthTolerance)
            {
                area.style.marginLeft = area.resolvedStyle.marginLeft - leftGap;
            }

            if (Mathf.Abs(rightGap) > FillWidthTolerance)
            {
                area.style.marginRight = area.resolvedStyle.marginRight - rightGap;
            }
        }
    }

    internal sealed class DefaultBannerDrawer : BannerDrawer<BannerAttribute> { }
}
