using Newtonsoft.Json;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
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
    }
}