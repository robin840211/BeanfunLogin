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

        // Posts JSON to the login site the way its own page does.
        private JObject PostLoginJson(string path, string skey, JObject body)
        {
            Headers.Set("Referer", LoginHost + "/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
            Headers.Set("X-Requested-With", "XMLHttpRequest");
            Headers.Set("Content-Type", "application/json");
            Headers.Remove("requestverificationtoken");
            if (!string.IsNullOrEmpty(requestVerificationToken))
                Headers.Set("requestverificationtoken", requestVerificationToken);
            try
            {
                this.Headers.Set("User-Agent", userAgent);
                byte[] raw = UploadData(LoginHost + path, "POST", Encoding.UTF8.GetBytes(body.ToString(Formatting.None)));
                string response = Encoding.UTF8.GetString(raw);
                if (IsHtmlLikeResponse(response))
                    return null;
                try { return JObject.Parse(response); }
                catch { return null; }
            }
            finally
            {
                // UploadValues refuses to run with a JSON content type left behind.
                Headers.Remove("Content-Type");
                Headers.Remove("X-Requested-With");
                Headers.Remove("requestverificationtoken");
            }
        }

        private const string UseQrCodeHint = "請改用 QRCode 登入。";

        private static string LoginFailureMessage(JObject reply, string fallback)
        {
            string message = (string)reply["ResultMessage"];
            if (string.IsNullOrWhiteSpace(message))
                message = fallback;
            // The site asks for its "I'm not a robot" check, which needs a browser.
            JToken data = reply["ResultData"];
            bool wantsCaptcha = data != null && data.Type == JTokenType.Object && (bool?)data["IsRecaptcha"] == true;
            if (message.Contains("機器人") || (wantsCaptcha && message == fallback))
                message += "\n" + UseQrCodeHint;
            return message;
        }

        // Account and password login on the current login site: ask for the
        // account type, send the password, then read the form that hands the
        // session back to the portal.
        private bool RegularLogin(string id, string pass, string skey, out NameValueCollection payload, out string returnUrl)
        {
            payload = null;
            returnUrl = null;
            try
            {
                JObject body = new JObject();
                body["Account"] = id;
                body["Captcha"] = "";
                JObject reply = PostLoginJson("/Login/CheckAccountType", skey, body);
                if (reply == null)
                { this.errmsg = "登入失敗，無法辨識伺服器的回應。"; return false; }
                if ((int?)reply["ResultCode"] != 1)
                { this.errmsg = LoginFailureMessage(reply, "登入失敗，帳號無法使用。"); return false; }
                JToken data = reply["ResultData"];
                bool isGamaPass = data != null && data.Type == JTokenType.Object && (bool?)data["IsGamaPass"] == true;
                if (isGamaPass)
                { this.errmsg = "此帳號已開通 gamapass，無法以帳號密碼登入。\n" + UseQrCodeHint; return false; }
                if ((int?)reply["Result"] == 2)
                { this.errmsg = "此帳號需要 OTP 驗證，無法以帳號密碼登入。\n" + UseQrCodeHint; return false; }

                body = new JObject();
                body["Account"] = id;
                body["Captcha"] = "";
                body["Pasw"] = pass;
                body["IsMobile"] = false;
                reply = PostLoginJson("/Login/AccountLogin", skey, body);
                if (reply == null)
                { this.errmsg = "登入失敗，無法辨識伺服器的回應。"; return false; }
                int? code = (int?)reply["ResultCode"];
                if (code == null)
                { this.errmsg = "登入失敗，無法辨識伺服器的回應。"; return false; }
                if (code == 0)
                { this.errmsg = LoginFailureMessage(reply, "登入失敗，伺服器沒有說明原因。"); return false; }
                if (code == 2)
                {
                    if ((string)reply["ResultMessage"] == "AccountLock")
                        this.errmsg = "帳號已被鎖定，請至 Beanfun 官方網站處理。";
                    else
                        this.errmsg = "此帳號需要進階驗證，無法以帳號密碼登入。\n" + UseQrCodeHint;
                    return false;
                }

                return TryReadSendLoginForm(skey, true, out payload, out returnUrl);
            }
            catch (WebException e)
            {
                // An answer with an error status, such as a rejected request
                // token, is not a connection problem.
                HttpWebResponse http = e.Response as HttpWebResponse;
                if (http == null)
                    throw;
                this.errmsg = "登入失敗，伺服器拒絕了請求（HTTP " + (int)http.StatusCode + "）。\n" + UseQrCodeHint;
                return false;
            }
            catch (Exception e)
            {
                this.errmsg = "LoginUnknown\n\n" + e.Message + "\n" + e.StackTrace;
                return false;
            }
        }

        // Reads the form /Login/SendLogin answers with after a confirmed login;
        // posting it to the portal completes the session there.
        private bool TryReadSendLoginForm(string skey, bool requireAuthKey, out NameValueCollection payload, out string returnUrl)
        {
            payload = null;
            returnUrl = null;
            Headers.Set("Referer", LoginHost + "/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
            Debug.WriteLine("[Login] Request /Login/SendLogin.");
            string response = DownloadString(LoginHost + "/Login/SendLogin");
            Debug.WriteLine("[Login] SendLogin response length: " + response.Length);
            if (!Regex.IsMatch(response, "<form", RegexOptions.IgnoreCase))
            {
                errmsg = "SendLoginHtmlNotForm";
                Debug.WriteLine("[Login] SendLogin is not a form page.");
                return false;
            }

            Regex formRegex = new Regex("<form[^>]*id=[\"']form1[\"'][^>]*action=[\"']([^\"']+)[\"'][^>]*>", RegexOptions.IgnoreCase);
            Match formMatch = formRegex.Match(response);
            if (!formMatch.Success)
            {
                formRegex = new Regex("<form[^>]*action=[\"']([^\"']+)[\"'][^>]*>", RegexOptions.IgnoreCase);
                formMatch = formRegex.Match(response);
            }

            returnUrl = formMatch.Success ? WebUtility.HtmlDecode(formMatch.Groups[1].Value) : PortalHost + "/beanfun_block/bflogin/return.aspx";
            if (returnUrl.StartsWith("/"))
                returnUrl = PortalHost + returnUrl;
            Debug.WriteLine("[Login] Parsed form action = " + returnUrl);

            payload = new NameValueCollection();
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

            if (requireAuthKey && string.IsNullOrEmpty(payload["AuthKey"]))
            {
                errmsg = "SendLoginNoAuthKey";
                Debug.WriteLine("[Login] AuthKey not found in SendLogin form.");
                return false;
            }
            return true;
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
            string url = Uri.EscapeDataString(PortalHost + "/#");
            return PortalHost + "/beanfun_block/bflogin/default.aspx?service=999999_T0&dt=" + dt + "&url=" + url;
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
            Headers.Set("Referer", AuthHost + "/checkin_step2.aspx?skey=" + skey + "&display_mode=2");
            Debug.WriteLine("[QR] Step 1-3: Visit Login/Index with pSKey to activate InitLogin.");
            string indexResponse = DownloadString(LoginHost + "/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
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
            string response = DownloadString(AuthHost + "/login/qr_form.aspx?skey=" + skey);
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

            string qrdata = DownloadString(AuthHost + "/generic_handlers/get_qrcodeData.ashx?skey=" + skey + "&startGame=");
            regex = new Regex("\"strEncryptData\": \"(.*)\"}");
            if (!regex.IsMatch(qrdata))
            {
                errmsg = "LoginNoQrcodedata";
                return null;
            }

            string value = regex.Match(qrdata).Groups[1].Value;
            string encryptedData = Uri.UnescapeDataString(value);
            using (Stream stream = OpenRead(AuthHost + "/qrhandler.ashx?u=" + value))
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

                Headers.Set("Referer", LoginHost + "/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
                Debug.WriteLine("[QR] Step 2: Request InitLogin for QR image.");
                string response = DownloadString(LoginHost + "/Login/InitLogin");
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
            Headers.Set("Referer", AuthHost + "/login/qr_form.aspx?skey=" + skey);
            redirect = false;
            byte[] data;
            try
            {
                data = DownloadData(AuthHost + "/login/qr_step2.aspx?skey=" + skey);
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
            DownloadString(AuthHost + "/login/final_step.aspx?akey=" + akey + "&authkey=" + authkey + "&bfapp=1");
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
                Headers.Set("Referer", LoginHost + "/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
                Debug.WriteLine("[QR] Step 4-1: Request /QRLogin/QRLogin.");
                string response = DownloadString(LoginHost + "/QRLogin/QRLogin");
                Debug.WriteLine("[QR] Step 4-1 response: " + response);
                if (IsHtmlLikeResponse(response))
                {
                    errmsg = "QRCodeLoginStepInvalidHtml";
                    Debug.WriteLine("[QR] Step 4-1 failed: response is HTML.");
                    return null;
                }

                NameValueCollection payload;
                string returnUrl;
                if (!TryReadSendLoginForm(skey, true, out payload, out returnUrl))
                    return null;
                string authkey = payload["AuthKey"];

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
            Headers.Set("Referer", AuthHost + "/login/qr_form.aspx?skey=" + qrcodeclass.skey);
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
                Headers.Set("Referer", LoginHost + "/Login/Index?pSKey=" + Uri.EscapeDataString(skey));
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
                // string response = DownloadString(LoginHost + "/QRLogin/CheckLoginStatus");
                string response = Encoding.UTF8.GetString(UploadValues(LoginHost + "/QRLogin/CheckLoginStatus", new NameValueCollection()));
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

                NameValueCollection regularPayload = null;
                string regularReturnUrl = null;
                switch (loginMethod)
                {
                    case (int)LoginMethod.Regular:
                        if (skey == null)
                        {
                            // "LoginNoSkey" would close the program.
                            this.errmsg = "登入失敗，無法取得登入代碼，請稍後再試。";
                            return;
                        }
                        if (RegularLogin(id, pass, skey, out regularPayload, out regularReturnUrl))
                            akey = regularPayload["AuthKey"] ?? string.Empty;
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
                string returnUrl = PortalHost + "/beanfun_block/bflogin/return.aspx";
                if (loginMethod == (int)LoginMethod.QRCode && qrcodeClass != null && qrcodeClass.loginReturnPayload != null)
                {
                    payload = qrcodeClass.loginReturnPayload;
                    if (!string.IsNullOrEmpty(qrcodeClass.loginReturnUrl))
                        returnUrl = qrcodeClass.loginReturnUrl;
                }
                else if (regularPayload != null)
                {
                    payload = regularPayload;
                    returnUrl = regularReturnUrl;
                }
                else
                {
                    // The old QR flow hands back only the keys.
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
                    response = DownloadString(new Uri(new Uri(PortalHost + "/"), ResponseHeaders["Location"]).ToString());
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
            string response = this.DownloadString(PortalHost + "/generic_handlers/remove_bflogin_session.ashx");
            //response = this.DownloadString(AuthHost + "/logout.aspx?service=999999_T0");
            NameValueCollection payload = new NameValueCollection();
            payload.Add("web_token", "1");
            this.UploadValues(AuthHost + "/generic_handlers/erase_token.ashx", payload);
        }
    }
}
