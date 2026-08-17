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

        private static readonly string[] ggmLaunchTables = new string[]
        {
            "bac987d65e432f10",
            "3bc4d5e6f2a79108",
            "cdbeaf9012456378",
            "4e6fb81a3c5d7092"
        };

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
            string[] fields = plaintext.Split(new string[] { "&&&&" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string field in fields)
            {
                int separator = field.IndexOf('=');
                if (separator > 0)
                    result[field.Substring(0, separator)] = field.Substring(separator + 1);
            }
            return result;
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
                Debug.WriteLine("[OTP] Step 1: Request game_start_step2 launch data.");
                string startUrl = "https://tw.beanfun.com/beanfun_block/game_zone/game_start_step2.aspx?service_code=" + service_code + "&service_region=" + service_region + "&sotp=" + acc.sotp + "&dt=" + GetCurrentTime(2);
                Headers.Set(HttpRequestHeader.Referer, "https://tw.beanfun.com/");
                string response = DownloadString(startUrl, Encoding.UTF8);
                if (response == "")
                { this.errmsg = "OTPNoResponse"; return null; }

                Match match = Regex.Match(response, "\"sn\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase);
                if (!match.Success)
                { this.errmsg = "OTPNoLaunchSN"; return null; }
                string launchSn = match.Groups[1].Value;

                match = Regex.Match(response, "\"data\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase);
                if (!match.Success)
                { this.errmsg = "OTPNoLaunchData"; return null; }
                string launchData = match.Groups[1].Value;

                if (acc.screatetime == null)
                {
                    match = Regex.Match(response, "[\"']?ServiceAccountCreateTime[\"']?\\s*:\\s*[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase);
                    if (!match.Success)
                    { this.errmsg = "OTPNoCreateTime"; return null; }
                    acc.screatetime = match.Groups[1].Value;
                }
                Debug.WriteLine("[OTP] Step 1 done: launch SN and encrypted data found.");

                Debug.WriteLine("[OTP] Step 2: Record service start with the current page fields.");
                NameValueCollection payload = new NameValueCollection();
                payload.Add("service_code", service_code);
                payload.Add("service_region", service_region);
                payload.Add("service_account_id", acc.sacc);
                payload.Add("sotp", acc.sotp);
                payload.Add("service_account_display_name", acc.sname);
                payload.Add("service_account_create_time", acc.screatetime);
                match = Regex.Match(response, "MyAccountData\\.ServiceAccountCreateTime\\s*\\+\\s*\"&([^=\"]+)=([^\"]*)\";", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    payload[match.Groups[1].Value] = Uri.UnescapeDataString(match.Groups[2].Value);
                    Debug.WriteLine("[OTP] Step 2: Dynamic record field attached.");
                }
                ServicePointManager.Expect100Continue = false;
                Headers.Set(HttpRequestHeader.Referer, startUrl);
                string recordResponse = Encoding.UTF8.GetString(UploadValues("https://tw.beanfun.com/beanfun_block/generic_handlers/record_service_start.ashx", payload));
                Debug.WriteLine("[OTP] Step 2 response: " + recordResponse);

                Debug.WriteLine("[OTP] Step 3: Decode GGM launch data locally.");
                Dictionary<string, string> launchFields = DecodeGgmLaunchData(launchData);
                string launchTicket;
                if (!launchFields.TryGetValue("LaunchTicket", out launchTicket) || string.IsNullOrEmpty(launchTicket))
                { this.errmsg = "OTPNoLaunchTicket"; return null; }

                Debug.WriteLine("[OTP] Step 4: Request OTP from get_webstart_otp_v2.");
                JObject otpRequest = new JObject();
                otpRequest["SN"] = launchSn;
                otpRequest["LaunchTicket"] = launchTicket;
                otpRequest["CV"] = ggmLauncherVersion;
                otpRequest["Hash"] = ggmLauncherHash;
                otpRequest["arch"] = ggmLauncherArchitecture;
                string otpResponse = UploadJson("https://tw.beanfun.com/beanfun_block/generic_handlers/get_webstart_otp_v2.ashx", otpRequest, startUrl);

                JObject result;
                try
                {
                    result = JObject.Parse(otpResponse);
                }
                catch
                {
                    errmsg = "OTPV2JsonParseFailed\n\n" + otpResponse;
                    return null;
                }

                int? resultCode = (int?)result["result"];
                if (resultCode != 1)
                {
                    errmsg = "OTPV2Rejected\n\n" + ((string)result["message"] ?? otpResponse);
                    return null;
                }

                string encryptedOtp = (string)result["data"];
                if (string.IsNullOrEmpty(encryptedOtp))
                { this.errmsg = "OTPV2NoData"; return null; }

                string[] sections = encryptedOtp.Split(';');
                string otpData = sections.Length > 1 ? sections[1] : sections[0];
                if (otpData.Length < 9)
                { this.errmsg = "OTPV2InvalidData"; return null; }

                string otp = DecryptDES(otpData.Substring(8), otpData.Substring(0, 8), Encoding.UTF8);
                if (otp != null)
                {
                    this.errmsg = null;
                    Debug.WriteLine("[OTP] Step 4 done: OTP decrypted successfully.");
                }
                return otp;
            }
            catch (Exception e)
            {
                this.errmsg = "獲取密碼失敗，請嘗試重新登入。\n\n" + e.Message + "\n" + e.StackTrace;
                return null;
            }
        }

    }
}
