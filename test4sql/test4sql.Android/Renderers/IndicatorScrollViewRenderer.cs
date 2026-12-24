using Android.Content;
using test4sql.Controls;
using test4sql.Droid.Renderers;
using Xamarin.Forms;
using Xamarin.Forms.Platform.Android;

[assembly: ExportRenderer(typeof(IndicatorScrollView), typeof(IndicatorScrollViewRenderer))]
namespace test4sql.Droid.Renderers
{
    public class IndicatorScrollViewRenderer : ScrollViewRenderer
    {
        public IndicatorScrollViewRenderer(Context context) : base(context)
        {
        }

        protected override void OnElementChanged(VisualElementChangedEventArgs e)
        {
            base.OnElementChanged(e);

            if (Element == null)
            {
                return;
            }

            VerticalScrollBarEnabled = true;
            HorizontalScrollBarEnabled = true;
            ScrollbarFadingEnabled = false;
            }
    }
}