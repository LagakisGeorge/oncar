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

        public async Task<string> SendPutXmlAsync(string url, string userId, string subscriptionKey, string xmlBody)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            var putResult = await SendXmlAsync(HttpMethod.Put, url, userId, subscriptionKey, xmlBody).ConfigureAwait(false);

            // Some AADE gateway routes may reject PUT in DEV and proxy-fail with 502.
            // Fallback to POST once so user can continue testing.
            if (putResult.StartsWith("502 -") || putResult.StartsWith("405 -") || putResult.StartsWith("404 -"))
            {
                var postResult = await SendXmlAsync(HttpMethod.Post, url, userId, subscriptionKey, xmlBody).ConfigureAwait(false);

                // If fallback succeeds, return ONLY the successful response
                // so caller can parse XML without mixed payloads.
                if (IsSuccessStatus(postResult))
                {
                    return postResult;
                }

                return "PUT failed => " + putResult + " | POST fallback => " + postResult;
            }

            return putResult;
        }

        private bool IsSuccessStatus(string result)
        {
            if (string.IsNullOrWhiteSpace(result))
            {
                return false;
            }

            var idx = result.IndexOf(" - ", StringComparison.Ordinal);
            var codeText = idx > -1 ? result.Substring(0, idx) : result;

            int statusCode;
            if (!int.TryParse(codeText, out statusCode))
            {
                return false;
            }

            return statusCode >= 200 && statusCode <= 299;
        }

        private async Task<string> SendXmlAsync(HttpMethod method, string url, string userId, string subscriptionKey, string xmlBody)
        {
            using (var request = new HttpRequestMessage(method, url))
            using (var content = new StringContent(xmlBody ?? string.Empty, Encoding.UTF8, "application/xml"))
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60)))
            {
                request.Content = content;
                request.Headers.Add("aade-user-id", userId ?? string.Empty);
                request.Headers.Add("Ocp-Apim-Subscription-Key", subscriptionKey ?? string.Empty);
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