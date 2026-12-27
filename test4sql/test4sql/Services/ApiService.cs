using Newtonsoft.Json;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security;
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

        public async Task<string> GetQrInfoAsync(string qrUrl, string userId, string subscriptionKey)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            using (var request = new HttpRequestMessage(HttpMethod.Get, qrUrl))
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60)))
            {
                if (!string.IsNullOrWhiteSpace(userId))
                {
                    request.Headers.Add("aade-user-id", userId);
                }

                if (!string.IsNullOrWhiteSpace(subscriptionKey))
                {
                    request.Headers.Add("Ocp-Apim-Subscription-Key", subscriptionKey);
                }

                request.Headers.Accept.Clear();
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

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

        public async Task<string> LookupAfmPublicAsync(string afm, string username, string password, string afmCalledBy = null)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            afm = (afm ?? string.Empty).Trim();
            afmCalledBy = string.IsNullOrWhiteSpace(afmCalledBy) ? afm : afmCalledBy.Trim();
            username = (username ?? string.Empty).Trim();
            password = (password ?? string.Empty).Trim();

            if (afm.Length != 9)
            {
                return "400 - Invalid AFM. Πρέπει να είναι 9 ψηφία.";
            }

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return "400 - Missing credentials. Απαιτούνται Username/Password για RgWsPublic2.";
            }

            var url = "https://www1.gsis.gr:443/wsaade/RgWsPublic2/RgWsPublic2";
            var soapAction = "rgWsPublic2AfmMethod";

            var xmlBody = "<?xml version=\"1.0\" encoding=\"utf-8\"?>"
                        + "<env:Envelope xmlns:env=\"http://www.w3.org/2003/05/soap-envelope\" "
                        + "xmlns:ns1=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd\" "
                        + "xmlns:ns2=\"http://rgwspublic2/RgWsPublic2Service\" "
                        + "xmlns:ns3=\"http://rgwspublic2/RgWsPublic2\">"
                        + "<env:Header><ns1:Security><ns1:UsernameToken><ns1:Username>" + SecurityElement.Escape(username) + "</ns1:Username><ns1:Password>" + SecurityElement.Escape(password) + "</ns1:Password></ns1:UsernameToken></ns1:Security></env:Header>"
                        + "<env:Body><ns2:rgWsPublic2AfmMethod><ns2:INPUT_REC><ns3:afm_called_by>" + SecurityElement.Escape(afmCalledBy) + "</ns3:afm_called_by><ns3:afm_called_for>" + SecurityElement.Escape(afm) + "</ns3:afm_called_for></ns2:INPUT_REC></ns2:rgWsPublic2AfmMethod></env:Body>"
                        + "</env:Envelope>";

            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60)))
            {
                // SOAP 1.2 (as in working VB6 payload)
                using (var request12 = new HttpRequestMessage(HttpMethod.Post, url))
                using (var content12 = new StringContent(xmlBody, Encoding.UTF8, "application/soap+xml"))
                {
                    request12.Content = content12;
                    request12.Headers.Accept.Clear();
                    request12.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/soap+xml"));
                    request12.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml"));

                    var response12 = await Client.SendAsync(request12, cts.Token).ConfigureAwait(false);
                    var responseText12 = await response12.Content.ReadAsStringAsync().ConfigureAwait(false);

                    if ((int)response12.StatusCode != 415)
                    {
                        return ((int)response12.StatusCode) + " - " + responseText12;
                    }
                }

                // Fallback SOAP 1.1 (text/xml + SOAPAction)
                using (var request11 = new HttpRequestMessage(HttpMethod.Post, url))
                using (var content11 = new StringContent(xmlBody, Encoding.UTF8, "text/xml"))
                {
                    request11.Content = content11;
                    request11.Headers.Add("SOAPAction", soapAction);
                    request11.Headers.Accept.Clear();
                    request11.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml"));

                    var response11 = await Client.SendAsync(request11, cts.Token).ConfigureAwait(false);
                    var responseText11 = await response11.Content.ReadAsStringAsync().ConfigureAwait(false);

                    return ((int)response11.StatusCode) + " - " + responseText11;
                }
            }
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