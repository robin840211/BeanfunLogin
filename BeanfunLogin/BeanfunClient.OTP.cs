using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net;
using System.Text.RegularExpressions;
using System.Collections.Specialized;
using System.Globalization;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BeanfunLogin
{
    public partial class BeanfunClient : WebClient
    {
        private const string ggmLauncherVersion = "1.5.0.2";
        private const string ggmLauncherHash = "dfd568a69d87abcd8f4a93d1a4481ebb57712d1d28ab0b6fc018fcf140101e06";
        private const string ggmLauncherArchitecture = "x64";
        private const string legacyPpppp = "1F552AEAFF976018F942B13690C990F60ED01510DDF89165F1658CCE7BC21DBA";

        private static readonly string[] ggmLaunchTables = new string[]
        {
            "bac987d65e432f10",
            "3bc4d5e6f2a79108",
            "cdbeaf9012456378",
            "4e6fb81a3c5d7092"
        };

        private sealed class LaunchHandoff
        {
            public string Sn;
            public string Data;
            public string WebToken;
            public string SecretCode;
        }

        // Decrypt OTP.
        private string DecryptDES(string hexString, string key)
        {
            return DecryptDES(hexString, key, Encoding.ASCII);
        }

        private string DecryptDES(string hexString, string key, Encoding resultEncoding)
        {
            try
            {
                if (string.IsNullOrEmpty(hexString) || hexString.Length % 16 != 0)
                    throw new FormatException("DES ciphertext length is invalid.");
                if (string.IsNullOrEmpty(key) || key.Length != 8)
                    throw new FormatException("DES key length is invalid.");

                DESCryptoServiceProvider des = new DESCryptoServiceProvider();
                des.Mode = CipherMode.ECB;
                des.Padding = PaddingMode.None;
                des.Key = Encoding.ASCII.GetBytes(key);
                byte[] s = new byte[hexString.Length / 2];
                int j = 0;
                for (int i = 0; i < hexString.Length / 2; i++)
                {
                    s[i] = Byte.Parse(hexString[j].ToString() + hexString[j + 1].ToString(), System.Globalization.NumberStyles.HexNumber);
                    j += 2;
                }
                ICryptoTransform desencrypt = des.CreateDecryptor();
                return resultEncoding.GetString(desencrypt.TransformFinalBlock(s, 0, s.Length)).TrimEnd('\0');
            }
            catch (Exception e)
            {
                this.errmsg = "DecryptDESError\n\n" + e.Message + "\n" + e.StackTrace;
                return null;
            }
        }

        private Dictionary<string, string> DecodeGgmLaunchData(string data)
        {
            if (string.IsNullOrEmpty(data))
                throw new FormatException("Launch data is empty.");

            int selector;
            if (!int.TryParse(data.Substring(0, 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out selector))
                throw new FormatException("Launch data selector is invalid.");

            string table = ggmLaunchTables[selector % ggmLaunchTables.Length];
            StringBuilder decoded = new StringBuilder(data.Length - 1);
            for (int i = 1; i < data.Length; i++)
            {
                int value = table.IndexOf(char.ToLowerInvariant(data[i]));
                if (value < 0)
                    throw new FormatException("Launch data contains an unsupported character.");
                decoded.Append(value.ToString("x", CultureInfo.InvariantCulture));
            }

            int keyOffset = selector + 1;
            if (decoded.Length < keyOffset + 8)
                throw new FormatException("Launch data is too short.");

            string key = decoded.ToString(keyOffset, 8);
            decoded.Remove(keyOffset, 8);
            string plaintext = DecryptDES(decoded.ToString(), key, Encoding.UTF8);
            if (plaintext == null)
                throw new InvalidOperationException(errmsg ?? "Launch data decryption failed.");

            int terminator = plaintext.IndexOf(';');
            if (terminator >= 0)
                plaintext = plaintext.Substring(0, terminator);

            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] fields = plaintext.IndexOf("&&&&", StringComparison.Ordinal) >= 0
                ? plaintext.Split(new string[] { "&&&&" }, StringSplitOptions.RemoveEmptyEntries)
                : plaintext.Split(new char[] { '&' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string field in fields)
            {
                int separator = field.IndexOf('=');
                if (separator > 0)
                    result[field.Substring(0, separator)] = field.Substring(separator + 1);
            }
            Debug.WriteLine("[OTP] Launch payload fields: " + string.Join(", ", result.Keys.ToArray()));
            return result;
        }

        private Match MatchLaunchObject(string response)
        {
            return Regex.Match(
                response,
                "(?:var|let|const)?\\s*m_objData\\s*=\\s*\\{(.*?)\\}",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
        }

        private string MatchLaunchField(string launchObject, string fieldName)
        {
            Match match = Regex.Match(
                launchObject,
                "\\\"" + Regex.Escape(fieldName) + "\\\"\\s*:\\s*\\\"([^\\\"]*)\\\"",
                RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : null;
        }

        private LaunchHandoff ParseLaunchHandoff(Match launchObject)
        {
            string block = launchObject.Groups[1].Value;
            LaunchHandoff handoff = new LaunchHandoff();
            handoff.Sn = MatchLaunchField(block, "sn");
            handoff.Data = MatchLaunchField(block, "data");
            handoff.WebToken = MatchLaunchField(block, "webToken");
            handoff.SecretCode = MatchLaunchField(block, "secretCode");

            if (string.IsNullOrEmpty(handoff.Sn))
            {
                this.errmsg = "OTPNoLaunchSN";
                return null;
            }
            if (string.IsNullOrEmpty(handoff.Data))
            {
                this.errmsg = "OTPNoLaunchData";
                return null;
            }
            return handoff;
        }

        private bool ResolveAccountCreateTime(string response, AccountList acc, bool required)
        {
            if (!string.IsNullOrEmpty(acc.screatetime))
                return true;

            Match match = Regex.Match(
                response,
                "[\\\"']?ServiceAccountCreateTime[\\\"']?\\s*:\\s*[\\\"']([^\\\"']+)[\\\"']",
                RegexOptions.IgnoreCase);
            if (match.Success)
            {
                acc.screatetime = match.Groups[1].Value;
                return true;
            }

            if (required)
                this.errmsg = "OTPNoCreateTime";
            return !required;
        }

        private void RecordServiceStart(string response, string startUrl, AccountList acc, string serviceCode, string serviceRegion, bool optional)
        {
            try
            {
                NameValueCollection payload = new NameValueCollection();
                payload.Add("service_code", serviceCode);
                payload.Add("service_region", serviceRegion);
                payload.Add("service_account_id", acc.sacc);
                payload.Add("sotp", acc.sotp);
                payload.Add("service_account_display_name", acc.sname);
                payload.Add("service_account_create_time", acc.screatetime ?? string.Empty);

                Match match = Regex.Match(
                    response,
                    "MyAccountData\\.ServiceAccountCreateTime\\s*\\+\\s*\\\"&([^=\\\"]+)=([^\\\"]*)\\\";",
                    RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    payload[match.Groups[1].Value] = Uri.UnescapeDataString(match.Groups[2].Value);
                    Debug.WriteLine("[OTP] Dynamic record field attached.");
                }

                ServicePointManager.Expect100Continue = false;
                Headers.Set(HttpRequestHeader.Referer, startUrl);
                string recordResponse = Encoding.UTF8.GetString(
                    UploadValues("https://tw.beanfun.com/beanfun_block/generic_handlers/record_service_start.ashx", payload));
                Debug.WriteLine("[OTP] record_service_start response: " + recordResponse);
            }
            catch (Exception e)
            {
                if (!optional)
                    throw;
                Debug.WriteLine("[OTP] record_service_start failed but is optional: " + e.Message);
            }
        }

        private string GetOtpSecretCode()
        {
            string response = DownloadString(
                "https://tw.newlogin.beanfun.com/generic_handlers/get_cookies.ashx",
                Encoding.UTF8);
            Match match = Regex.Match(
                response,
                "var\\s+m_strSecretCode\\s*=\\s*['\\\"]([^'\\\"]+)['\\\"]\\s*;",
                RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                this.errmsg = "OTPNoSecretCode";
                return null;
            }
            return match.Groups[1].Value;
        }

        private static string EscapeQueryValue(string value)
        {
            return Uri.EscapeDataString(value ?? string.Empty);
        }

        private string DecryptOtpEnvelope(string response, string errorPrefix)
        {
            if (string.IsNullOrEmpty(response))
            {
                this.errmsg = "OTPNoResponse";
                return null;
            }

            string[] sections = response.Split(';');
            if (sections.Length < 2)
            {
                this.errmsg = errorPrefix + "InvalidResponse\n\n" + response;
                return null;
            }
            if (sections[0].Trim() != "1")
            {
                this.errmsg = errorPrefix + "Rejected\n\n" + sections[1];
                return null;
            }

            string payload = sections[1];
            if (payload.Length < 9)
            {
                this.errmsg = errorPrefix + "InvalidData";
                return null;
            }

            string otp = DecryptDES(payload.Substring(8), payload.Substring(0, 8), Encoding.UTF8);
            if (otp != null)
                this.errmsg = null;
            return otp;
        }

        private string RequestLegacyOtp(
            string launchSn,
            string webToken,
            string secretCode,
            string ppppp,
            string serviceCode,
            string serviceRegion,
            string serviceAccount,
            string createTime,
            string referer)
        {
            StringBuilder url = new StringBuilder(
                "https://tw.beanfun.com/beanfun_block/generic_handlers/get_webstart_otp.ashx");
            url.Append("?SN=").Append(EscapeQueryValue(launchSn));
            url.Append("&WebToken=").Append(EscapeQueryValue(webToken));
            url.Append("&SecretCode=").Append(EscapeQueryValue(secretCode));
            url.Append("&ppppp=").Append(EscapeQueryValue(ppppp));
            url.Append("&ServiceCode=").Append(EscapeQueryValue(serviceCode));
            url.Append("&ServiceRegion=").Append(EscapeQueryValue(serviceRegion));
            url.Append("&ServiceAccount=").Append(EscapeQueryValue(serviceAccount));
            url.Append("&CreateTime=").Append(EscapeQueryValue(createTime));
            url.Append("&d=").Append(Environment.TickCount.ToString(CultureInfo.InvariantCulture));
            url.Append("&CV=").Append(EscapeQueryValue(ggmLauncherVersion));
            url.Append("&Hash=").Append(EscapeQueryValue(ggmLauncherHash));
            url.Append("&arch=").Append(EscapeQueryValue(ggmLauncherArchitecture));

            Headers.Set(HttpRequestHeader.Referer, referer);
            Debug.WriteLine("[OTP] Request legacy OTP endpoint (sensitive query values omitted).");
            string response = DownloadString(url.ToString(), Encoding.UTF8);
            return DecryptOtpEnvelope(response, "OTPLegacy");
        }

        private string RequestV2Otp(string launchSn, string launchTicket, string referer)
        {
            JObject otpRequest = new JObject();
            otpRequest["SN"] = launchSn;
            otpRequest["LaunchTicket"] = launchTicket;
            otpRequest["CV"] = ggmLauncherVersion;
            otpRequest["Hash"] = ggmLauncherHash;
            otpRequest["arch"] = ggmLauncherArchitecture;
            string otpResponse = UploadJson(
                "https://tw.beanfun.com/beanfun_block/generic_handlers/get_webstart_otp_v2.ashx",
                otpRequest,
                referer);

            JObject result;
            try
            {
                result = JObject.Parse(otpResponse);
            }
            catch
            {
                this.errmsg = "OTPV2JsonParseFailed\n\n" + otpResponse;
                return null;
            }

            int? resultCode = (int?)result["result"];
            if (resultCode != 1)
            {
                this.errmsg = "OTPV2Rejected\n\n" + ((string)result["message"] ?? otpResponse);
                return null;
            }

            string encryptedOtp = (string)result["data"];
            if (string.IsNullOrEmpty(encryptedOtp))
            {
                this.errmsg = "OTPV2NoData";
                return null;
            }

            string[] sections = encryptedOtp.Split(';');
            string otpData = sections.Length > 1 ? sections[1] : sections[0];
            if (otpData.Length < 9)
            {
                this.errmsg = "OTPV2InvalidData";
                return null;
            }

            string otp = DecryptDES(otpData.Substring(8), otpData.Substring(0, 8), Encoding.UTF8);
            if (otp != null)
                this.errmsg = null;
            return otp;
        }

        private string UploadJson(string uri, JObject payload, string referer)
        {
            string contentType = Headers[HttpRequestHeader.ContentType];
            string previousReferer = Headers[HttpRequestHeader.Referer];
            try
            {
                Headers.Set(HttpRequestHeader.ContentType, "application/json; charset=utf-8");
                Headers.Set(HttpRequestHeader.Referer, referer);
                byte[] data = Encoding.UTF8.GetBytes(payload.ToString(Formatting.None));
                return Encoding.UTF8.GetString(base.UploadData(uri, "POST", data));
            }
            finally
            {
                if (contentType == null)
                    Headers.Remove(HttpRequestHeader.ContentType);
                else
                    Headers.Set(HttpRequestHeader.ContentType, contentType);

                if (previousReferer == null)
                    Headers.Remove(HttpRequestHeader.Referer);
                else
                    Headers.Set(HttpRequestHeader.Referer, previousReferer);
            }
        }

        public string GetOTP(AccountList acc, string service_code="610074", string service_region="T9")
        {
            try
            {
                Debug.WriteLine("[OTP] Step 1: Request game_start_step2.");
                string startUrl = "https://tw.beanfun.com/beanfun_block/game_zone/game_start_step2.aspx?service_code=" + service_code + "&service_region=" + service_region + "&sotp=" + acc.sotp + "&dt=" + GetCurrentTime(2);
                Headers.Set(HttpRequestHeader.Referer, "https://tw.beanfun.com/");
                string response = DownloadString(startUrl, Encoding.UTF8);
                if (response == "")
                { this.errmsg = "OTPNoResponse"; return null; }

                Match launchObject = MatchLaunchObject(response);
                if (launchObject.Success)
                {
                    Debug.WriteLine("[OTP] Step 1: Launcher handoff found.");
                    LaunchHandoff handoff = ParseLaunchHandoff(launchObject);
                    if (handoff == null)
                        return null;

                    ResolveAccountCreateTime(response, acc, false);
                    Debug.WriteLine("[OTP] Step 2: Record migrated service start (best effort).");
                    RecordServiceStart(response, startUrl, acc, service_code, service_region, true);

                    Debug.WriteLine("[OTP] Step 3: Decode GGM launch data locally.");
                    Dictionary<string, string> launchFields = DecodeGgmLaunchData(handoff.Data);
                    string launchTicket;
                    if (launchFields.TryGetValue("LaunchTicket", out launchTicket) && !string.IsNullOrEmpty(launchTicket))
                    {
                        Debug.WriteLine("[OTP] Step 4: LaunchTicket payload selected; request v2 OTP.");
                        string otp = RequestV2Otp(handoff.Sn, launchTicket, startUrl);
                        if (otp != null)
                            Debug.WriteLine("[OTP] Step 4 done: v2 OTP decrypted successfully.");
                        return otp;
                    }

                    string ppppp;
                    string payloadServiceCode;
                    string payloadServiceRegion;
                    string payloadServiceAccount;
                    string payloadCreateTime;
                    if (!launchFields.TryGetValue("ppppp", out ppppp) || string.IsNullOrEmpty(ppppp) ||
                        !launchFields.TryGetValue("ServiceCode", out payloadServiceCode) || string.IsNullOrEmpty(payloadServiceCode) ||
                        !launchFields.TryGetValue("ServiceRegion", out payloadServiceRegion) || string.IsNullOrEmpty(payloadServiceRegion) ||
                        !launchFields.TryGetValue("ServiceAccount", out payloadServiceAccount) || string.IsNullOrEmpty(payloadServiceAccount) ||
                        !launchFields.TryGetValue("CreateTime", out payloadCreateTime) || string.IsNullOrEmpty(payloadCreateTime))
                    {
                        this.errmsg = "OTPUnsupportedLaunchData";
                        return null;
                    }

                    string payloadWebToken = string.IsNullOrEmpty(handoff.WebToken) ? this.webtoken : handoff.WebToken;
                    if (string.IsNullOrEmpty(payloadWebToken))
                    {
                        this.errmsg = "OTPNoLongPollingKey";
                        return null;
                    }
                    string payloadSecretCode = string.IsNullOrEmpty(handoff.SecretCode)
                        ? GetOtpSecretCode()
                        : handoff.SecretCode;
                    if (payloadSecretCode == null)
                        return null;

                    Debug.WriteLine("[OTP] Step 4: Legacy payload selected; request legacy OTP.");
                    string legacyOtp = RequestLegacyOtp(
                        handoff.Sn,
                        payloadWebToken,
                        payloadSecretCode,
                        ppppp,
                        payloadServiceCode,
                        payloadServiceRegion,
                        payloadServiceAccount,
                        payloadCreateTime,
                        startUrl);
                    if (legacyOtp != null)
                        Debug.WriteLine("[OTP] Step 4 done: legacy OTP decrypted successfully.");
                    return legacyOtp;
                }

                Debug.WriteLine("[OTP] Step 1: No launcher handoff; try the original long-polling flow.");
                Match longPollingMatch = Regex.Match(
                    response,
                    "GetResultByLongPolling&key=([^\\\"']+)",
                    RegexOptions.IgnoreCase);
                if (!longPollingMatch.Success || string.IsNullOrEmpty(longPollingMatch.Groups[1].Value))
                {
                    Debug.WriteLine("[OTP] Session appears expired. Final URI: " + (ResponseUri == null ? "(unknown)" : ResponseUri.AbsoluteUri));
                    this.errmsg = "OTPNoLongPollingKey";
                    return null;
                }

                if (!ResolveAccountCreateTime(response, acc, true))
                    return null;
                string secretCode = GetOtpSecretCode();
                if (secretCode == null)
                    return null;

                Debug.WriteLine("[OTP] Step 2: Record original service start.");
                RecordServiceStart(response, startUrl, acc, service_code, service_region, false);
                Headers.Set(HttpRequestHeader.Referer, startUrl);
                DownloadString(
                    "https://tw.beanfun.com/generic_handlers/get_result.ashx?meth=GetResultByLongPolling&key=" +
                    EscapeQueryValue(longPollingMatch.Groups[1].Value) + "&_=" + EscapeQueryValue(GetCurrentTime()),
                    Encoding.UTF8);

                Debug.WriteLine("[OTP] Step 3: Request OTP through the original endpoint.");
                return RequestLegacyOtp(
                    longPollingMatch.Groups[1].Value,
                    this.webtoken,
                    secretCode,
                    legacyPpppp,
                    service_code,
                    service_region,
                    acc.sacc,
                    acc.screatetime,
                    startUrl);
            }
            catch (Exception e)
            {
                this.errmsg = "獲取密碼失敗，請嘗試重新登入。\n\n" + e.Message + "\n" + e.StackTrace;
                return null;
            }
        }

    }
}
