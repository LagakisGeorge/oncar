using Newtonsoft.Json;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace test4sql.Services
{
    public class ApiService
    {
        private static readonly HttpClient Client = new HttpClient();
        private const string LoginUrl = "https://beta-account.parochos.gr/api/account/loginToSubscription";

        public async Task<string> LoginToSubscriptionAsync(string userEmail, string userPassword, string key)
        {
            var payload = new
            {
                Email = userEmail,
                Password = userPassword,
                SubscriptionKey = key
            };

            var jsonBody = JsonConvert.SerializeObject(payload);

            var request = new HttpRequestMessage(HttpMethod.Post, LoginUrl);
            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/hal+json"));

            var response = await Client.SendAsync(request).ConfigureAwait(false);
            var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return "ERROR: " + response.StatusCode + " - " + responseText;
            }

            return responseText;
        }

        public async Task<string> SendInvoiceXmlAsync(string url, string userId, string subscriptionKey, string xmlBody)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
          //  using (var content = new StringContent(xmlBody, Encoding.UTF8, "application/xml"))
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60)))
            {
               // request.Content = content;
                request.Headers.Add("aade-user-id", userId);
                request.Headers.Add("Ocp-Apim-Subscription-Key", subscriptionKey);
               // request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
               // request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = await Client.SendAsync(request, cts.Token).ConfigureAwait(false);
                var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                return ((int)response.StatusCode) + " - " + responseText;
            }
        }

        public async Task<string> GetDeliveryNoteStatusAsync(string userId, string subscriptionKey, string mark)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            var url = "https://mydataapidev.aade.gr/myDATA/GetDeliveryNoteStatus?mark=" + Uri.EscapeDataString(mark);

            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60)))
            {
                request.Headers.Add("aade-user-id", userId);
                request.Headers.Add("Ocp-Apim-Subscription-Key", subscriptionKey);
                request.Headers.Accept.Clear();
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = await Client.SendAsync(request, cts.Token).ConfigureAwait(false);
                var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                return ((int)response.StatusCode) + " - " + responseText;
            }
        }
    }
}