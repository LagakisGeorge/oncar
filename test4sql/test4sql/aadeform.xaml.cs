using System;
using System.Collections.Generic;
using System.IO;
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

        private Entry AadeUrlEntryControl => this.FindByName<Entry>("AadeUrlEntry");
        private Entry AadeMarkEntryControl => this.FindByName<Entry>("AadeMarkEntry");
        private Entry AadeUserIdEntryControl => this.FindByName<Entry>("AadeUserIdEntry");
        private Entry AadeKeyEntryControl => this.FindByName<Entry>("AadeKeyEntry");

        private readonly ApiService _apiService = new ApiService();

        public aadeform()
        {
            InitializeComponent();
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

                var baseUrl = "https://mydataapidev.aade.gr/ConfirmDeliveryOutcome";
                if (string.IsNullOrWhiteSpace(baseUrl))
                {
                    await DisplayAlert("Error", "Συμπληρώστε URL.", "OK");
                    return;
                }

                var userId = AAdeUserID;
                var key = AAdePassword;

                var xmlBody = "<?xml version=\"1.0\" encoding=\"utf-8\"?>"
                            + "<ConfirmDeliveryOutcomeRequest>"
                            + "<qrUrl>https://mydataapidev.aade.gr/TimologioQR/QRInfo?q=NziZ2b5egY41ooVijo%2fjtUszlmCIKIT5uKKzsGQfuYkFVVtdPVKo7wW6YuHjt6wza5xc7%2bLNt7Cs1QEbmzJhzZ2DdUQiWQfiIqEYvj38pLg%3d"
                           + "</qrUrl>"
                            + "<outcome>FULL</outcome>"
                            + "</ConfirmDeliveryOutcomeRequest>";

                var result = await _apiService.SendPutXmlAsync(baseUrl, userId, key, xmlBody);
                await DisplayAlert("AADE PARADOSI Response", result, "OK");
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

                var baseUrl = (AadeUrlEntryControl?.Text ?? string.Empty).Trim();
                var mark = (AadeMarkEntryControl?.Text ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(mark))
                {
                    await DisplayAlert("Error", "Συμπληρώστε URL και Mark.", "OK");
                    return;
                }

                var separator = baseUrl.Contains("?") ? "&" : "?";
                var url = baseUrl + separator + "mark=" + Uri.EscapeDataString(mark);
                var userId = AAdeUserID;
                var key = AAdePassword;

                var txml = " ";

                var result = await _apiService.SendInvoiceXmlAsync(url, userId, key, txml);
                await DisplayAlert("AADE Response", result, "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("AADE Error", ex.Message, "OK");
            }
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
            try
            {
                var settings = new AadeSettings
                {
                    Url = AadeUrlEntryControl?.Text ?? "",
                    Mark = AadeMarkEntryControl?.Text ?? "",
                    UserId = AadeUserIdEntryControl?.Text ?? ""
                };

                var json = JsonConvert.SerializeObject(settings, Formatting.Indented);
                File.WriteAllText(AadeSettingsFilePath, json);

                await SecureStorage.SetAsync("AADE_SUBSCRIPTION_KEY", AadeKeyEntryControl?.Text ?? "");

                await DisplayAlert("OK", "Αποθηκεύτηκαν.", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }

        private async void LoadAadeSettingsClicked(object sender, EventArgs e)
        {
            await LoadAadeSettings();
            await DisplayAlert("OK", "Φορτώθηκαν.", "OK");
        }

        private async System.Threading.Tasks.Task LoadAadeSettings()
        {
            try
            {
                if (File.Exists(AadeSettingsFilePath))
                {
                    var json = File.ReadAllText(AadeSettingsFilePath);
                    var settings = JsonConvert.DeserializeObject<AadeSettings>(json);

                    if (settings != null)
                    {
                        if (AadeUrlEntryControl != null) AadeUrlEntryControl.Text = settings.Url;
                        if (AadeMarkEntryControl != null) AadeMarkEntryControl.Text = settings.Mark;
                        if (AadeUserIdEntryControl != null) AadeUserIdEntryControl.Text = settings.UserId;
                        AAdeUserID = settings.UserId;
                    }
                }

                var key = await SecureStorage.GetAsync("AADE_SUBSCRIPTION_KEY");
                if (AadeKeyEntryControl != null) AadeKeyEntryControl.Text = key ?? "";
                AAdePassword = key;// ?? "";
                return;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
                return;
            }
        }
    }
}
