using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Newtonsoft.Json;
using test4sql.Services;
using Xamarin.Essentials;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;
using ZXing;
using ZXing.Mobile;
using ZXing.Net.Mobile.Forms;

namespace test4sql
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class aadeform : ContentPage
    {
        public string AAdeUserID;
        public string AAdePassword;
        public string base_url2; // = "https://mydataapidev.aade.gr/";
        public string Carrier_AFM;

       // private Entry AadeUrlEntryControl => this.FindByName<Entry>("AadeUrlEntry");
        private Entry AadeMarkEntryControl => this.FindByName<Entry>("AadeMarkEntry");
        //private Entry AadeUserIdEntryControl => this.FindByName<Entry>("AadeUserIdEntry");
       // private Entry AadeKeyEntryControl => this.FindByName<Entry>("AadeKeyEntry");
        //private Entry AadeVehicleNumberEntryControl => this.FindByName<Entry>("AadeVehicleNumberEntry");

        private readonly ApiService _apiService = new ApiService();

        public aadeform()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadAadeSettings();
            if (CarrierAFM != null) CarrierAFM.Text =Carrier_AFM;

        }

        private async void CallApiLogin(object sender, EventArgs e)
        {
            try
            {
                var result = await _apiService.LoginToSubscriptionAsync(
                    "glagakis@gmail.com",
                    "Lagakis123!@#$",
                    "32657FD7929B483AABBD1C633401E945");

                await DisplayAlert("API Response", result, "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("API Error", ex.Message, "OK");
            }
        }

        private async void CallAadeParadosi(object sender, EventArgs e)
        {
            try
            {
                await LoadAadeSettings();

                var baseUrl = base_url2 + "ConfirmDeliveryOutcome"; //https://mydataapidev.aade.gr/ConfirmDeliveryOutcome";
                if (string.IsNullOrWhiteSpace(baseUrl))
                {
                    await DisplayAlert("Error", "Συμπληρώστε URL.", "OK");
                    return;
                }
                var Mark = AadeMarkEntryControl?.Text ;
                var userId = AAdeUserID;
                var key = AAdePassword;

                var xmlBody = "<?xml version=\"1.0\" encoding=\"utf-8\"?>"
                            + "<ConfirmDeliveryOutcomeRequest>"
                            + "<qrUrl>"+Mark // https://mydataapidev.aade.gr/TimologioQR/QRInfo?q=NziZ2b5egY41ooVijo%2fjtUszlmCIKIT5uKKzsGQfuYkFVVtdPVKo7wW6YuHjt6wza5xc7%2bLNt7Cs1QEbmzJhzZ2DdUQiWQfiIqEYvj38pLg%3d"
                           + "</qrUrl>"
                            + "<outcome>FULL</outcome>"
                            + "</ConfirmDeliveryOutcomeRequest>";

                var result = await _apiService.SendPutXmlAsync(baseUrl, userId, key, xmlBody);
                await DisplayAlert("AADE PARADOSI Response", FormatAadeResponseFields(result), "OK");
                if  (result != null && result.Contains("Mark"))
                    {
                    await DisplayAlert("AADE PARADOSI Response", "Η παράδοση επιβεβαιώθηκε επιτυχώς.", "OK");
                }
                else
                {
                    await DisplayAlert("AADE PARADOSI Response", "Η επιβεβαίωση της παράδοσης απέτυχε.", "OK");
                }

            }
            catch (Exception ex)
            {
                await DisplayAlert("AADE PARADOSI Error", ex.Message, "OK");
            }
        }

        private async void CallAadeApi(object sender, EventArgs e)
        {
            try
            {
                await LoadAadeSettings();

                await DisplayAlert("Key", AAdePassword, "OK");

                var baseUrl = base_url2;// (AadeUrlEntryControl?.Text ?? string.Empty).Trim();
                var mark = await ResolveMarkFromInputAsync();

                if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(mark))
                {
                    await DisplayAlert("Error", "Συμπληρώστε URL και Mark.", "OK");
                    return;
                }

                var separator = baseUrl.Contains("?") ? "&" : "?";
                var url = base_url2  + "GetDeliveryNoteStatus?" + "mark=" + Uri.EscapeDataString(mark);
                // url = "https://mydataapidev.aade.gr/GetDeliveryNoteStatus?mark=400001978039538";  //'   ' "https://mydataapidev.aade.gr/";

                var userId = AAdeUserID;
                var key = AAdePassword;

                var txml = " ";

                var result = await _apiService.SendInvoiceXmlAsync(url, userId, key, txml);
                await DisplayAlert("AADE Response", FormatAadeResponseFields(result), "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("AADE Error", ex.Message, "OK");
            }
        }

        private async System.Threading.Tasks.Task<string> ResolveMarkFromInputAsync()
        {
            var input = (AadeMarkEntryControl?.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            if (!input.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return input;
            }

            var qrInfoResult = await _apiService.GetQrInfoAsync(input, AAdeUserID, AAdePassword);
            var parts = qrInfoResult.Split(new[] { " - " }, 2, StringSplitOptions.None);
            var code = parts.Length > 0 ? parts[0] : "";
            var body = parts.Length > 1 ? parts[1] : qrInfoResult;

            if (code != "200")
            {
                await DisplayAlert("QRInfo", "Αποτυχία ανάγνωσης QR URL.\nStatus: " + code + "\n" + body, "OK");
                return string.Empty;
            }

            var mark = ExtractMarkFromBody(body);
            if (string.IsNullOrWhiteSpace(mark))
            {
                await DisplayAlert("QRInfo", "Δεν βρέθηκε mark στην απάντηση.", "OK");
                return string.Empty;
            }

            if (AadeMarkEntryControl != null)
            {
                AadeMarkEntryControl.Text = mark;
            }

            return mark;
        }

        private string ExtractMarkFromBody(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return string.Empty;
            }

            try
            {
                if (body.TrimStart().StartsWith("<"))
                {
                    var doc = XDocument.Parse(body);
                    var node = doc.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("mark", StringComparison.OrdinalIgnoreCase));
                    if (node != null && !string.IsNullOrWhiteSpace(node.Value))
                    {
                        return node.Value.Trim();
                    }
                }
            }
            catch
            {
            }

            var xmlMatch = Regex.Match(body, "<mark>(.*?)</mark>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (xmlMatch.Success)
            {
                return xmlMatch.Groups[1].Value.Trim();
            }

            var jsonMatch = Regex.Match(body, "\"mark\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase);
            if (jsonMatch.Success)
            {
                return jsonMatch.Groups[1].Value.Trim();
            }

            // HTML-like response case: readonly="" value="400001978609490"
            var readonlyValueMatch = Regex.Match(body,
                "readonly\\s*=\\s*\"\"\\s+value\\s*=\\s*\"(\\d{10,20})\"",
                RegexOptions.IgnoreCase);
            if (readonlyValueMatch.Success)
            {
                return readonlyValueMatch.Groups[1].Value.Trim();
            }

            // Generic fallback: first long numeric token that looks like MARK
            var numericMarkMatch = Regex.Match(body, "(?<!\\d)(\\d{10,20})(?!\\d)");
            if (numericMarkMatch.Success)
            {
                return numericMarkMatch.Groups[1].Value.Trim();
            }

            return string.Empty;
        }

        private async void ScanAadeMarkClicked(object sender, EventArgs e)
        {
            var scanPage = new ZXingScannerPage(new MobileBarcodeScanningOptions
            {
                AutoRotate = true,
                TryHarder = true,
                PossibleFormats = new List<BarcodeFormat>
                {
                    BarcodeFormat.CODE_128,
                    BarcodeFormat.CODE_39,
                    BarcodeFormat.EAN_13,
                    BarcodeFormat.EAN_8,
                    BarcodeFormat.QR_CODE
                }
            });

            scanPage.OnScanResult += result =>
            {
                scanPage.IsScanning = false;

                Device.BeginInvokeOnMainThread(async () =>
                {
                    if (AadeMarkEntryControl != null)
                    {
                        AadeMarkEntryControl.Text = result?.Text ?? string.Empty;
                    }
                    await Navigation.PopModalAsync();
                });
            };

            await Navigation.PushModalAsync(scanPage);
        }

        private class AadeSettings
        {
            public string Url { get; set; }
            public string Mark { get; set; }
            public string UserId { get; set; }
        }

        private string AadeSettingsFilePath
        {
            get { return Path.Combine(FileSystem.AppDataDirectory, "aade-settings.json"); }
        }

        private async void SaveAadeSettingsClicked(object sender, EventArgs e)
        {
            //try
            //{
            //    var settings = new AadeSettings
            //    {
            //        Url = AadeUrlEntryControl?.Text ?? "",
            //        Mark = AadeMarkEntryControl?.Text ?? "",
            //        UserId = AadeUserIdEntryControl?.Text ?? ""
            //    };

            //    var json = JsonConvert.SerializeObject(settings, Formatting.Indented);
            //    File.WriteAllText(AadeSettingsFilePath, json);

            //    await SecureStorage.SetAsync("AADE_SUBSCRIPTION_KEY", AadeKeyEntryControl?.Text ?? "");

            //    await DisplayAlert("OK", "Αποθηκεύτηκαν.", "OK");
            //}
            //catch (Exception ex)
            //{
            //    await DisplayAlert("Error", ex.Message, "OK");
            //}
        }

        private async void LoadAadeSettingsClicked(object sender, EventArgs e)
        {
            await LoadAadeSettings();
            await DisplayAlert("OK", "Φορτώθηκαν.", "OK");
        }

        private async System.Threading.Tasks.Task LoadAadeSettings() // χωρις να ενημερωνει τα controls
        {
            try
            {
                if (File.Exists(AadeSettingsFilePath))
                {
                    var json = File.ReadAllText(AadeSettingsFilePath);
                    var settings = JsonConvert.DeserializeObject<AadeSettings>(json);

                    if (settings != null)
                    {
                       // if (AadeUrlEntryControl != null) AadeUrlEntryControl.Text = settings.Url;
                        base_url2 = settings.Url;
                       // if (AadeMarkEntryControl != null) AadeMarkEntryControl.Text = settings.Mark;
                        Carrier_AFM = settings.Mark;
                        // if (AadeUserIdEntryControl != null) AadeUserIdEntryControl.Text = settings.UserId;
                        AAdeUserID = settings.UserId;
                    }
                }

                var key = await SecureStorage.GetAsync("AADE_SUBSCRIPTION_KEY");
               // if (AadeKeyEntryControl != null) AadeKeyEntryControl.Text = key ?? "";
                AAdePassword = key;// ?? "";
                return;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
                return;
            }
        }

        private string FormatAadeResponseFields(string result)
        {
            if (string.IsNullOrWhiteSpace(result))
            {
                return "Κενή απάντηση.";
            }

            var parts = result.Split(new[] { " - " }, 2, StringSplitOptions.None);
            var statusCode = parts.Length > 0 ? parts[0] : "";
            var body = parts.Length > 1 ? parts[1] : result;

            if (string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith("<"))
            {
                return "Status: " + statusCode + "\n" + body;
            }

            try
            {
                var doc = XDocument.Parse(body);
                var sb = new StringBuilder();
                sb.AppendLine("Status: " + statusCode);
                sb.AppendLine("XML πεδία:");

                if (doc.Root == null)
                {
                    sb.AppendLine("(χωρίς root)");
                    return sb.ToString();
                }

                var elements = doc.Root.DescendantsAndSelf().Where(e => !e.HasElements).ToList();
                if (elements.Count == 0)
                {
                    sb.AppendLine("(δεν βρέθηκαν πεδία)");
                    return sb.ToString();
                }

                foreach (var e in elements)
                {
                    var path = string.Join("/", e.AncestorsAndSelf().Reverse().Select(a => a.Name.LocalName));
                    sb.AppendLine(path + " = " + (e.Value ?? string.Empty));
                }

                return sb.ToString();
            }
            catch
            {
                return "Status: " + statusCode + "\n" + body;
            }
        }

        private async void CallAadefORTOSI(object sender, EventArgs e)
        {

            try
            {
                await LoadAadeSettings();

                var baseUrl = "https://mydataapidev.aade.gr/RegisterTransfer";
                if (string.IsNullOrWhiteSpace(baseUrl))
                {
                    await DisplayAlert("Error", "Συμπληρώστε URL.", "OK");
                    return;
                }
                var Mark = AadeMarkEntryControl?.Text;
                var userId = AAdeUserID;
                var vehNum = "PMT4231"; 
                var key = AAdePassword;
                string ctyp = "7", carrafm = "028783755";
                var xmlBody = "<?xml version=\"1.0\" encoding=\"utf-8\"?>"
                            + "<Transport>"
                            + "<qrUrl>" + Mark + "</qrUrl>"
                           + "<transportDetail>"
                            + "<vehicleNumber>"+vehNum+"</vehicleNumber>"
                               + "<transportType>"+ctyp+"</transportType>"
                               + "<carrierVatNumber>"+carrafm+"</carrierVatNumber>"
                            + "</transportDetail>"
                            + "</Transport>";

//                TXML = "<?xml version=""1.0"" encoding=""utf-8""?>"   'qrUrl,outcome"
//TXML = TXML + "<Transport>"
//TXML = TXML + "<qrUrl>" + qrl + "</qrUrl>"

//TXML = TXML + "<transportDetail>"
//'                                                                      Dim ark As String: ark = "PMT4231"

//TXML = TXML + "<vehicleNumber>" + AYTOK + "</vehicleNumber>"

//Dim TYPOS As String: TYPOS = "7"
//TXML = TXML + "<transportType>" + TYPOS + "</transportType>"

//TXML = TXML + "<carrierVatNumber>" + AFMEPIX + "</carrierVatNumber>"

//Dim LoN, LAT As String
//LoN = "24.12468"
//LAT = "41.136"

//'txml = txml + "<longitude>" + LoN + "</longitude>"
//'txml = txml + "<latitude>" + LAT + "</latitude>"

//' 1 FORT.DHMOSIAS XRHSHS 2 FORT IDIOT XRHSHS
//'3PLOIO 4TRENO 5AEROPLANO 6LOIPA METAFORIKA MESA P.X. DIKYKLA K.L.P. 7 ANEY


//TXML = TXML + "</transportDetail>"

//TXML = TXML + "</Transport>"




                var result = await _apiService.SendPutXmlAsync(baseUrl, userId, key, xmlBody);
                await DisplayAlert("AADE PARADOSI Response", FormatAadeResponseFields(result), "OK");

                if (result != null && result.Contains("Mark"))
                {
                    await DisplayAlert("AADE PARADOSI Response", "Η εναρξη μεταφοράς επιβεβαιώθηκε επιτυχώς.", "OK");
                }
                else
                {
                    await DisplayAlert("AADE PARADOSI Response", "Η εναρξη μεταφοράς  απέτυχε.", "OK");
                }



            }
            catch (Exception ex)
            {
                await DisplayAlert("AADE PARADOSI Error", ex.Message, "OK");
            }

        }
    }
}
