using Xamarin.Essentials;

namespace test4sql
{
    internal class ShareFileRequest : ShareTextRequest
    {
        public string Title { get; set; }
        public object File { get; set; }
    }
}