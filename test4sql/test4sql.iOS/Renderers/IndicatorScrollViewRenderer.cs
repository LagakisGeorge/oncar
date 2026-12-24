using test4sql.Controls;
using test4sql.iOS.Renderers;
using UIKit;
using Xamarin.Forms;
using Xamarin.Forms.Platform.iOS;

[assembly: ExportRenderer(typeof(IndicatorScrollView), typeof(IndicatorScrollViewRenderer))]
namespace test4sql.iOS.Renderers
{
    public class IndicatorScrollViewRenderer : ScrollViewRenderer
    {
        protected override void OnElementChanged(VisualElementChangedEventArgs e)
        {
            base.OnElementChanged(e);

            if (NativeView is UIScrollView scrollView)
            {
                scrollView.ShowsVerticalScrollIndicator = true;
                scrollView.ShowsHorizontalScrollIndicator = true;
                scrollView.FlashScrollIndicators();
            }
        }
    }
}