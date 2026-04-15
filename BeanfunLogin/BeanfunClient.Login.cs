using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net;
using System.Text.RegularExpressions;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using Newtonsoft.Json.Linq;
using System.Threading;
using System.Web;
using Newtonsoft.Json;

namespace BeanfunLogin
{
    public partial class BeanfunClient : WebClient
    {

        private string RegularLogin(string id, string pass, string skey)
        {
            try
            {
                string response = this.DownloadString("https://tw.newlogin.beanfun.com/login/id-pass_form.aspx?skey=" + skey);
                Regex regex = new Regex("id=\"__VIEWSTATE\" value=\"(.*)\" />");
                if (!regex.IsMatch(response))
                    {this.errmsg = "LoginNoViewstate"; return null;}
                string viewstate = regex.Match(response).Groups[1].Value;

                regex = new Regex("id=\"__EVENTVALIDATION\" value=\"(.*)\" />");
                if (!regex.IsMatch(response))
                    { this.errmsg = "LoginNoEventvalidation"; return null; }
                string eventvalidation = regex.Match(response).Groups[1].Value;
                regex = new Regex("id=\"__VIEWSTATEGENERATOR\" value=\"(.*)\" />");
                if (!regex.IsMatch(response))
                { this.errmsg = "LoginNoViewstateGenerator"; return null; }
                string viewstateGenerator = regex.Match(response).Groups[1].Value;

                NameValueCollection payload = new NameValueCollection();
                payload.Add("__EVENTTARGET", "");
                payload.Add("__EVENTARGUMENT", "");
                payload.Add("__VIEWSTATE", viewstate);
                payload.Add("__VIEWSTATEGENERATOR", viewstateGenerator);
                payload.Add("__EVENTVALIDATION", eventvalidation);
                payload.Add("t_AccountID", id);
                payload.Add("t_Password", pass);
                payload.Add("btn_login", "登入");

                response = Encoding.UTF8.GetString(this.UploadValues("https://tw.newlogin.beanfun.com/login/id-pass_form.aspx?skey=" + skey, payload));

                regex = new Regex("akey=(.*)");
                if (!regex.IsMatch(this.ResponseUri.ToString()))
                { this.errmsg = "LoginNoAkey"; return null; }
                string akey = regex.Match(this.ResponseUri.ToString()).Groups[1].Value;

                return akey;
            }
            catch (Exception e)
            {
                this.errmsg = "LoginUnknown\n\n" + e.Message + "\n" + e.StackTrace;
                return null;
            }
        }

        public class QRCodeClass
        {
            public string skey;
            public string value;
            public string viewstate;
            public string eventvalidation;
            public Bitmap bitmap;
            public bool oldAppQRCode;
            public NameValueCollection loginReturnPayload;
            public string loginReturnUrl;
        }

        private string BuildEntryLoginUrl()
        {
            string dt = DateTime.Now.ToString("yyyyMMddHHmmss.fff");
            string url = Uri.EscapeDataString("https://tw.beanfun.com/#");
            return "https://tw.beanfun.com/beanfun_block/bflogin/default.aspx?service=999999_T0&dt=" + dt + "&url=" + url;
        }

        private static string TryGetQueryStringValue(string url, string key)
        {
            if (string.IsNullOrEmpty(url))
                return null;

            Match match = Regex.Match(url, "[\\?&]" + Regex.Escape(key) + "=([^&#]+)", RegexOptions.IgnoreCase);
            if (!match.Success)
                return null;

            return Uri.UnescapeDataString(match.Groups[1].Value);
        }

        private static bool IsHtmlLikeResponse(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return false;

            string text = content.TrimStart();
            return text.StartsWith("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) ||
                text.StartsWith("<html", StringComparison.OrdinalIgnoreCase);
        }

        private static string TryExtractRequestVerificationToken(string html)
        {
            if (string.IsNullOrEmpty(html))
                return null;

            Match match = Regex.Match(html, "<input[^>]*name=[\"']__RequestVerificationToken[\"'][^>]*value=[\"']([^\"']+)[\"'][^>]*>", RegexOptions.IgnoreCase);
            if (!match.Success)
                return null;

            return WebUtility.HtmlDecode(match.Groups[1].Value);
        }

        private string EnsureLoginExchangeKey()
        {
            Debug.WriteLine("[QR] Step 1: Request login entry (default.aspx) to generate exchange key.");
            string response = DownloadString(BuildEntryLoginUrl());
            string responseUrl = ResponseUri != null ? ResponseUri.ToString() : null;
            Debug.WriteLine("[QR] Step 1-1: Entry response uri = " + responseUrl);

            string skey = TryGetQueryStringValue(responseUrl, "pSKey");
            if (string.IsNullOrEmpty(skey))
                skey = TryGetQueryStringValue(responseUrl, "skey");
            if (string.IsNullOrEmpty(skey))
                skey = TryGetQueryStringValue(response, "pSKey");
            if (string.IsNullOrEmpty(skey))
                skey = TryGetQueryStringValue(response, "skey");
            if (string.IsNullOrEmpty(skey))
            {
                errmsg = "LoginNoSkey";
                Debug.WriteLine("[QR] Step 1-2: Failed to parse pSKey/skey from entry response.");
                return null;
            }

            Debug.WriteLine("[QR] Step 1-2: Parsed exchange key = " + skey);
            Headers.Set("Referer", "https://tw.newlogin.beanfun.com/checkin_step2.aspx?skey=" + skey + "&display_mode=2");
            Debug.WriteLine("[QR] Step 1-3: Visit Login/Index with pSKey to activate InitLogin.");
            string indexResponse = DownloadString("https://login.beanfun.com/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
            requestVerificationToken = TryExtractRequestVerificationToken(indexResponse);
            if (string.IsNullOrEmpty(requestVerificationToken))
                Debug.WriteLine("[QR] Step 1-4: __RequestVerificationToken not found on Login/Index.");
            else
                Debug.WriteLine("[QR] Step 1-4: __RequestVerificationToken captured, length = " + requestVerificationToken.Length);
            Debug.WriteLine("[QR] Step 1 done.");
            return skey;
        }

        private QRCodeClass GetLegacyQRCodeValue(string skey)
        {
            string response = DownloadString("https://tw.newlogin.beanfun.com/login/qr_form.aspx?skey=" + skey);
            Regex regex = new Regex("id=\"__VIEWSTATE\" value=\"(.*)\" />");
            if (!regex.IsMatch(response))
            {
                errmsg = "LoginNoViewstate";
                return null;
            }
            string viewstate = regex.Match(response).Groups[1].Value;

            regex = new Regex("id=\"__EVENTVALIDATION\" value=\"(.*)\" />");
            if (!regex.IsMatch(response))
            {
                errmsg = "LoginNoEventvalidation";
                return null;
            }
            string eventvalidation = regex.Match(response).Groups[1].Value;

            string qrdata = DownloadString("https://tw.newlogin.beanfun.com/generic_handlers/get_qrcodeData.ashx?skey=" + skey + "&startGame=");
            regex = new Regex("\"strEncryptData\": \"(.*)\"}");
            if (!regex.IsMatch(qrdata))
            {
                errmsg = "LoginNoQrcodedata";
                return null;
            }

            string value = regex.Match(qrdata).Groups[1].Value;
            string encryptedData = Uri.UnescapeDataString(value);
            using (Stream stream = OpenRead("http://tw.newlogin.beanfun.com/qrhandler.ashx?u=" + value))
            {
                QRCodeClass result = new QRCodeClass();
                result.skey = skey;
                result.viewstate = viewstate;
                result.eventvalidation = eventvalidation;
                result.value = encryptedData;
                result.bitmap = new Bitmap(stream);
                result.oldAppQRCode = true;
                return result;
            }
        }

        public QRCodeClass GetQRCodeValue(string skey, bool oldAppQRCode)
        {
            try
            {
                if (oldAppQRCode)
                    return GetLegacyQRCodeValue(skey);

                if (string.IsNullOrEmpty(skey))
                    skey = EnsureLoginExchangeKey();
                if (string.IsNullOrEmpty(skey))
                {
                    Debug.WriteLine("[QR] Step 2: Cannot continue because exchange key is empty.");
                    return null;
                }

                Headers.Set("Referer", "https://login.beanfun.com/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
                Debug.WriteLine("[QR] Step 2: Request InitLogin for QR image.");
                string response = DownloadString("https://login.beanfun.com/Login/InitLogin");
                Debug.WriteLine("[QR] Step 2-1: InitLogin raw length = " + response.Length);
                if (IsHtmlLikeResponse(response))
                {
                    errmsg = "LoginInitLoginInvalidHtml";
                    Debug.WriteLine("[QR] Step 2-1: InitLogin returned HTML (key invalid/expired or blocked).");
                    return null;
                }

                JObject jsonData;
                try
                {
                    jsonData = JObject.Parse(response);
                }
                catch
                {
                    errmsg = "LoginInitLoginJsonParseFailed";
                    Debug.WriteLine("[QR] Step 2-1: InitLogin JSON parse failed.");
                    return null;
                }

                string qrImage = (string)jsonData["ResultData"]?["QRImage"];
                if (string.IsNullOrEmpty(qrImage))
                {
                    errmsg = "LoginNoQrcodedata";
                    Debug.WriteLine("[QR] Step 2-2: QRImage is empty.");
                    return null;
                }

                string deepLink = (string)jsonData["ResultData"]?["DeepLink"] ?? string.Empty;
                byte[] imageBytes;
                try
                {
                    imageBytes = Convert.FromBase64String(qrImage);
                }
                catch
                {
                    errmsg = "QRCodeDecodeFailed";
                    Debug.WriteLine("[QR] Step 2-3: Base64 QR decode failed.");
                    return null;
                }

                Bitmap bitmap;
                using (MemoryStream stream = new MemoryStream(imageBytes))
                using (Bitmap source = new Bitmap(stream))
                    bitmap = new Bitmap(source);

                QRCodeClass result = new QRCodeClass();
                result.skey = skey;
                result.viewstate = string.Empty;
                result.eventvalidation = string.Empty;
                result.value = deepLink;
                result.bitmap = bitmap;
                result.oldAppQRCode = false;
                Debug.WriteLine("[QR] Step 2 done: QR image prepared.");
                return result;
            }
            catch (Exception e)
            {
                errmsg = "LoginUnknown\n\n" + e.Message + "\n" + e.StackTrace;
                Debug.WriteLine("[QR] Step 2 exception: " + e.Message);
                return null;
            }
        }

        private string LegacyQRCodeLogin(QRCodeClass qrcodeclass)
        {
            string skey = qrcodeclass.skey;
            Headers.Set("Referer", "https://tw.newlogin.beanfun.com/login/qr_form.aspx?skey=" + skey);
            redirect = false;
            byte[] data;
            try
            {
                data = DownloadData("https://tw.newlogin.beanfun.com/login/qr_step2.aspx?skey=" + skey);
            }
            finally
            {
                redirect = true;
            }

            string response = Encoding.UTF8.GetString(data);
            Debug.Write(response);
            Regex regex = new Regex("akey=(.*)&authkey");
            if (!regex.IsMatch(response))
            {
                errmsg = "AKeyParseFailed";
                return null;
            }
            string akey = regex.Match(response).Groups[1].Value;

            regex = new Regex("authkey=(.*)&");
            if (!regex.IsMatch(response))
            {
                errmsg = "authkeyParseFailed";
                return null;
            }
            string authkey = regex.Match(response).Groups[1].Value;
            Debug.WriteLine(authkey);
            DownloadString("https://tw.newlogin.beanfun.com/login/final_step.aspx?akey=" + akey + "&authkey=" + authkey + "&bfapp=1");
            return akey;
        }

        private string QRCodeLogin(QRCodeClass qrcodeclass)
        {
            try
            {
                if (qrcodeclass.oldAppQRCode)
                    return LegacyQRCodeLogin(qrcodeclass);

                string skey = qrcodeclass.skey;

                Debug.WriteLine("[QR] Step 4: Finalize QR login after CheckLoginStatus=Success.");
                Headers.Set("Referer", "https://login.beanfun.com/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
                Debug.WriteLine("[QR] Step 4-1: Request /QRLogin/QRLogin.");
                string response = DownloadString("https://login.beanfun.com/QRLogin/QRLogin");
                Debug.WriteLine("[QR] Step 4-1 response: " + response);
                if (IsHtmlLikeResponse(response))
                {
                    errmsg = "QRCodeLoginStepInvalidHtml";
                    Debug.WriteLine("[QR] Step 4-1 failed: response is HTML.");
                    return null;
                }

                Debug.WriteLine("[QR] Step 4-2: Request /Login/SendLogin.");
                response = DownloadString("https://login.beanfun.com/Login/SendLogin");
                Debug.WriteLine("[QR] Step 4-2 response length: " + response.Length);
                if (IsHtmlLikeResponse(response) && !Regex.IsMatch(response, "<form", RegexOptions.IgnoreCase))
                {
                    errmsg = "SendLoginHtmlNotForm";
                    Debug.WriteLine("[QR] Step 4-2 failed: SendLogin is not form page.");
                    return null;
                }

                Regex formRegex = new Regex("<form[^>]*id=[\"']form1[\"'][^>]*action=[\"']([^\"']+)[\"'][^>]*>", RegexOptions.IgnoreCase);
                Match formMatch = formRegex.Match(response);
                if (!formMatch.Success)
                {
                    formRegex = new Regex("<form[^>]*action=[\"']([^\"']+)[\"'][^>]*>", RegexOptions.IgnoreCase);
                    formMatch = formRegex.Match(response);
                }

                string returnUrl = formMatch.Success ? formMatch.Groups[1].Value : "https://tw.beanfun.com/beanfun_block/bflogin/return.aspx";
                if (returnUrl.StartsWith("/"))
                    returnUrl = "https://tw.beanfun.com" + returnUrl;
                Debug.WriteLine("[QR] Step 4-3: Parsed form action = " + returnUrl);

                NameValueCollection payload = new NameValueCollection();
                Regex inputRegex = new Regex("<input[^>]*name=[\"']([^\"']+)[\"'][^>]*value=[\"']([^\"']*)[\"'][^>]*>", RegexOptions.IgnoreCase);
                foreach (Match input in inputRegex.Matches(response))
                {
                    if (!payload.AllKeys.Contains(input.Groups[1].Value))
                        payload.Add(input.Groups[1].Value, WebUtility.HtmlDecode(input.Groups[2].Value));
                }

                payload["SessionKey"] = skey;
                if (payload["ServiceAccountSN"] == null)
                    payload["ServiceAccountSN"] = "0";
                if (payload["ServiceCode"] == null)
                    payload["ServiceCode"] = string.Empty;
                if (payload["ServiceRegion"] == null)
                    payload["ServiceRegion"] = string.Empty;

                string authkey = payload["AuthKey"];
                if (string.IsNullOrEmpty(authkey))
                {
                    errmsg = "SendLoginNoAuthKey";
                    Debug.WriteLine("[QR] Step 4-4 failed: AuthKey not found in SendLogin form.");
                    return null;
                }

                qrcodeclass.loginReturnPayload = payload;
                qrcodeclass.loginReturnUrl = returnUrl;
                Debug.WriteLine("[QR] Step 4 done: AuthKey parsed and return payload prepared.");
                return authkey;
            }
            catch (Exception e)
            {
                this.errmsg = "LoginUnknown\n\n" + e.Message + "\n" + e.StackTrace;
                Debug.WriteLine("[QR] Step 4 exception: " + e.Message);
                return null;
            }
        }

        private int LegacyQRCodeCheckLoginStatus(QRCodeClass qrcodeclass)
        {
            Headers.Set("Referer", "https://tw.newlogin.beanfun.com/login/qr_form.aspx?skey=" + qrcodeclass.skey);
            NameValueCollection payload = new NameValueCollection();
            payload.Add("data", qrcodeclass.value);
            string response = Encoding.UTF8.GetString(UploadValues("https://tw.bfapp.beanfun.com/api/Check/CheckLoginStatus", payload));

            JObject jsonData;
            try
            {
                jsonData = JObject.Parse(response);
            }
            catch
            {
                errmsg = "LoginJsonParseFailed";
                return -1;
            }

            string result = (string)jsonData["ResultMessage"];
            Debug.WriteLine(result);
            if (result == "Failed")
                return 0;
            if (result == "Token Expired")
                return -2;
            if (result == "Success")
                return 1;

            errmsg = response;
            return -1;
        }

        public int QRCodeCheckLoginStatus(QRCodeClass qrcodeclass)
        {
            try
            {
                if (qrcodeclass.oldAppQRCode)
                    return LegacyQRCodeCheckLoginStatus(qrcodeclass);

                string skey = qrcodeclass.skey;
                Headers.Set("Referer", "https://login.beanfun.com/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
                Debug.WriteLine("[QR] Step 3: CheckLoginStatus polling...");
                Headers.Remove("requestverificationtoken");
                if (!string.IsNullOrEmpty(requestVerificationToken))
                {
                    Headers.Set("requestverificationtoken", requestVerificationToken);
                    Debug.WriteLine("[QR] Step 3 header: requestverificationtoken attached.");
                }
                else
                {
                    Debug.WriteLine("[QR] Step 3 header: requestverificationtoken is empty.");
                }
                // string response = DownloadString("https://login.beanfun.com/QRLogin/CheckLoginStatus");
                string response = Encoding.UTF8.GetString(UploadValues("https://login.beanfun.com/QRLogin/CheckLoginStatus", new NameValueCollection()));
                // Headers.Remove("requestverificationtoken");
                Debug.WriteLine("[QR] Step 3 response: " + response);
                if (IsHtmlLikeResponse(response))
                {
                    Debug.WriteLine("[QR] Step 3 result: HTML response => treat as key expired/invalid.");
                    return -2;
                }

                JObject jsonData;
                try { jsonData = JObject.Parse(response); }
                catch
                {
                    errmsg = "LoginJsonParseFailed";
                    Debug.WriteLine("[QR] Step 3 failed: JSON parse error.");
                    return -1;
                }

                string result = (string)jsonData["ResultMessage"];
                Debug.WriteLine("[QR] Step 3 parsed ResultMessage = " + result);
                switch (result)
                {
                    case "Failed":
                    case "Wait Login":
                        Debug.WriteLine("[QR] Step 3 result: waiting for scan.");
                        return 0;
                    case "Success":
                        Debug.WriteLine("[QR] Step 3 result: login confirmed by app.");
                        return 1;
                    default:
                        if (string.Equals(result, "Token Expired", StringComparison.OrdinalIgnoreCase))
                        {
                            Debug.WriteLine("[QR] Step 3 result: token expired.");
                            return -2;
                        }
                        errmsg = response;
                        Debug.WriteLine("[QR] Step 3 result: unexpected payload.");
                        return -1;
                }
            }
            catch (Exception e)
            {
                this.errmsg = "Network Error on QRCode checking login status\n\n" + e.Message + "\n" + e.StackTrace;
                Debug.WriteLine("[QR] Step 3 exception: " + e.Message);
            }

            return -1;
        }

        public string GetSessionkey()
        {
            return EnsureLoginExchangeKey();
        }

        public void Login(string id, string pass, int loginMethod, QRCodeClass qrcodeClass = null, string service_code = "610074", string service_region = "T9")
        {
            this.webtoken = null;
            try
            {
                string response = null;
                string skey = null;
                string akey = null;
                if (loginMethod == (int)LoginMethod.QRCode)
                {
                    skey = qrcodeClass.skey;
                }
                else
                {
                    skey = GetSessionkey();
                }

                switch (loginMethod)
                {
                    case (int)LoginMethod.Regular:
                        akey = RegularLogin(id, pass, skey);
                        break;
                    case (int)LoginMethod.QRCode:
                        akey = QRCodeLogin(qrcodeClass);
                        break;
                    default:
                        this.errmsg = "LoginNoMethod";
                        return;
                }
                if (akey == null)
                    return;

                NameValueCollection payload;
                string returnUrl = "https://tw.beanfun.com/beanfun_block/bflogin/return.aspx";
                if (loginMethod == (int)LoginMethod.QRCode && qrcodeClass != null && qrcodeClass.loginReturnPayload != null)
                {
                    payload = qrcodeClass.loginReturnPayload;
                    if (!string.IsNullOrEmpty(qrcodeClass.loginReturnUrl))
                        returnUrl = qrcodeClass.loginReturnUrl;
                }
                else
                {
                    payload = new NameValueCollection();
                    payload.Add("SessionKey", skey);
                    payload.Add("AuthKey", akey);
                }
                Debug.WriteLine(skey);
                Debug.WriteLine(akey);
                response = Encoding.UTF8.GetString(this.UploadValues(returnUrl, payload));
                Debug.WriteLine(response);
                if (ResponseHeaders["Location"] != null)
                {
                    response = DownloadString("https://tw.beanfun.com/" + ResponseHeaders["Location"]);
                    Debug.WriteLine(response);
                }
                Debug.WriteLine(this.ResponseHeaders);

                this.webtoken = this.GetCookie("bfWebToken");
                if (string.IsNullOrEmpty(this.webtoken))
                { this.errmsg = "LoginNoWebtoken"; return; }

                GetAccounts(service_code, service_region, false);
            }
            catch (Exception e)
            {
                if (e is WebException)
                {
                    this.errmsg = "網路連線錯誤，請檢查官方網站連線是否正常。" + e.Message;
                }
                else
                {
                    this.errmsg = "LoginUnknown\n\n" + e.Message + "\n" + e.StackTrace;
                }
                return;
            }
        }

        public void Logout()
        {
            string response = this.DownloadString("https://tw.beanfun.com/generic_handlers/remove_bflogin_session.ashx");
            //response = this.DownloadString("https://tw.newlogin.beanfun.com/logout.aspx?service=999999_T0");
            NameValueCollection payload = new NameValueCollection();
            payload.Add("web_token", "1");
            this.UploadValues("https://tw.newlogin.beanfun.com/generic_handlers/erase_token.ashx", payload);
        }
    }
}
