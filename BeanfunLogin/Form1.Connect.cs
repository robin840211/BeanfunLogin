using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Specialized;
using System.Net;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing;

namespace BeanfunLogin
{
    public partial class main : Form
    {
        private string otp;

        // Login do work.
        private void loginWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            while (this.pingWorker.IsBusy)
                Thread.Sleep(137);
            Debug.WriteLine("loginWorker starting");
            Thread.CurrentThread.Name = "Login Worker";
            e.Result = "";
            try
            {
                if (safeReadLoginMethodSetting() != (int)LoginMethod.QRCode)
                    this.bfClient = new BeanfunClient();
                this.bfClient.Login(this.accountInput.Text, this.passwdInput.Text, safeReadLoginMethodSetting(), this.qrcodeClass, this.service_code, this.service_region);
                if (this.bfClient.errmsg != null)
                    e.Result = this.bfClient.errmsg;
                else
                    e.Result = null;
            }
            catch (Exception ex)
            {
                e.Result = "登入失敗，未知的錯誤。\n\n" + ex.Message + "\n" + ex.StackTrace;
            }
        }

        // Login completed.
        private void loginWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Debug.WriteLine("loginWorker end");
            this.panel2.Enabled = true;
            this.UseWaitCursor = false;
            this.loginButton.Text = "登入";
            if (e.Error != null)
            {
                errexit(e.Error.Message, 1);
                return;
            }
            if ((string)e.Result != null)
            {
                errexit((string)e.Result, 1);
                return;
            }

            try
            {
                redrawSAccountList();

                // Handle panel switching.
                this.ActiveControl = null;
                this.Size = new System.Drawing.Size(300, this.Size.Height);
                this.panel2.SendToBack();
                this.panel1.BringToFront();
                // The login screen stays reachable by keyboard behind the account
                // screen; BackToLogin enables it again.
                this.panel2.Enabled = false;
                this.AcceptButton = this.getOtpButton;
                // Leave the list unselected when the remembered account is not in it.
                int autoSelectIndex = FindAutoSelectIndex();
                if (autoSelectIndex >= 0 && autoSelectIndex < this.listView1.Items.Count)
                    this.listView1.Items[autoSelectIndex].Selected = true;
                ShowToolTip(listView1, "步驟1", "選擇欲開啟的遊戲帳號，雙擊以複製帳號。");
                ShowToolTip(getOtpButton, "步驟2", "按下以在右側產生並自動複製密碼，至遊戲中貼上帳密登入。");
                Tip.SetToolTip(getOtpButton, "點擊獲取密碼");
                Tip.SetToolTip(listView1, "雙擊即自動複製");
                Tip.SetToolTip(textBox3, "點擊一次即自動複製");
                Properties.Settings.Default.showTip = false;
                Properties.Settings.Default.Save();
                this.listView1.Select();
                // Start the worker last, so a failure above cannot return to the
                // login screen while it runs.
                if (Properties.Settings.Default.autoSelect == true && autoSelectIndex >= 0 && autoSelectIndex < this.bfClient.accountList.Count())
                {
                    if (this.pingWorker.IsBusy)
                    {
                        this.pingWorker.CancelAsync();
                    }
                    this.textBox3.Text = "獲取密碼中...";
                    this.listView1.Enabled = false;
                    this.getOtpButton.Enabled = false;
                    this.comboBox2.Enabled = false;
                    this.button1.Enabled = false;
                    RememberAutoSelectAccount(autoSelectIndex);
                    Properties.Settings.Default.Save();
                    this.getOtpWorker.RunWorkerAsync(autoSelectIndex);
                }
                // getOtpWorker waits for the ping worker to stop; it restarts it when done.
                if (this.bfClient != null && !this.loginWorker.IsBusy && !this.getOtpWorker.IsBusy && !this.pingWorker.IsBusy)
                    this.pingWorker.RunWorkerAsync();
            }
            catch
            {
                errexit("登入失敗，無法取得帳號列表。", 1);
            }

        }

        private void redrawSAccountList()
        {
            listView1.Items.Clear();
            foreach (var account in this.bfClient.accountList)
            {
                string[] row = { WebUtility.HtmlDecode(account.sname), account.sacc };
                var listViewItem = new ListViewItem(row);
                this.listView1.Items.Add(listViewItem);
            }
        }

        // getOTP do work.
        private void getOtpWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            while (this.pingWorker.IsBusy)
                Thread.Sleep(133);
            Debug.WriteLine("getOtpWorker start");
            Thread.CurrentThread.Name = "GetOTP Worker";
            int index = (int)e.Argument;
            e.Result = index;
            Debug.WriteLine("Count = " + this.bfClient.accountList.Count + " | index = " + index);
            if (this.bfClient.accountList.Count <= index)
            {
                return;
            }
            Debug.WriteLine("call GetOTP");
            this.otp = this.bfClient.GetOTP(this.bfClient.accountList[index], this.service_code, this.service_region);
            Debug.WriteLine("call GetOTP done");
            if (this.otp == null)
            {
                e.Result = -1;
                return;
            }

            if (false == Properties.Settings.Default.opengame)
            {
                Debug.WriteLine("no open game");
                return;
            }

            string procPath = gamePaths.Get(service_name);
            string sacc = this.bfClient.accountList[index].sacc;
            string otp = new string(this.otp.Where(c => char.IsLetter(c) || char.IsDigit(c)).ToArray());

            if (!File.Exists(procPath))
                return;

            if (procPath.Contains("elsword.exe"))
            {
                processStart(procPath, sacc + " " + otp + " TW");
            }
            else if (procPath.Contains("KartRider.exe"))
            {
                processStart(procPath, "-id:" + sacc + " -password:" + otp + " -region:1");
            }
            else if (procPath.Contains("mabinogi.exe"))
            {
                processStart(procPath, "/N:" + sacc + " /V:" + otp + " /T:gamania");
            }
            else // fallback to default strategy
            {
                if (procPath.Contains("MapleStory.exe"))
                {
                    foreach (Process process in Process.GetProcesses())
                    {
                        if (process.ProcessName == "MapleStory")
                        {
                            Debug.WriteLine("find game");
                            return;
                        }
                    }
                }

                processStart(procPath, "tw.login.maplestory.beanfun.com 8484 BeanFun " + sacc + " " + otp);
            }


            return;
        }

        private void processStart(string prog, string arg)
        {
            try
            {
                Debug.WriteLine("try open game");
                ProcessStartInfo psInfo = new ProcessStartInfo();
                psInfo.FileName = prog;
                psInfo.Arguments = arg;
                psInfo.WorkingDirectory = Path.GetDirectoryName(prog);
                Process.Start(psInfo);
                Debug.WriteLine("try open game done");
            }
            catch
            {
                errexit("啟動失敗，請嘗試手動以系統管理員身分啟動遊戲。", 2);
            }
        }

        // getOTP completed.
        private void getOtpWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            const int VK_TAB = 0x09;
            const byte VK_CONTROL = 0x11;
            const int VK_V = 0x56;
            const int VK_ENTER = 0x0d;
            const byte KEYEVENTF_EXTENDEDKEY = 0x1;
            const byte KEYEVENTF_KEYUP = 0x2;

            Debug.WriteLine("getOtpWorker end");
            this.getOtpButton.Text = "獲取密碼";
            this.listView1.Enabled = true;
            this.getOtpButton.Enabled = true;
            this.comboBox2.Enabled = true;
            this.button1.Enabled = true;
            if (this.bfClient == null)
                return;
            if (e.Error != null)
            {
                this.textBox3.Text = "獲取失敗";
                // A login that is starting waits for the ping worker to stop.
                if (this.bfClient != null && !this.loginWorker.IsBusy && !this.pingWorker.IsBusy)
                    this.pingWorker.RunWorkerAsync();
                errexit(e.Error.Message, 2);
                return;
            }
            int index = (int)e.Result;

            if (index == -1)
            {
                this.textBox3.Text = "獲取失敗";
                errexit(this.bfClient.errmsg, 2);
            }
            else
            {
                int accIndex = listView1.SelectedItems[0].Index;
                string acc = this.bfClient.accountList[index].sacc;
                this.Text = "進行遊戲 - " + WebUtility.HtmlDecode(this.bfClient.accountList[index].sname);

                this.textBox3.Text = this.otp;

                IntPtr hWnd = WindowsAPI.FindWindow(null, "MapleStory");
                bool pasteToGame = autoPaste.Checked == true && hWnd != IntPtr.Zero;
                bool accountPasted = false;
                bool accountCopyFailed = false;
                if (pasteToGame && TrySetClipboardText(acc, "自動複製遊戲帳號"))
                {
                    WindowsAPI.SetForegroundWindow(hWnd);

                    WindowsAPI.keybd_event(VK_CONTROL, 0x9d, KEYEVENTF_EXTENDEDKEY, 0);
                    WindowsAPI.keybd_event(VK_V, 0x9e, 0, 0);
                    Thread.Sleep(200);
                    WindowsAPI.keybd_event(VK_V, 0x9e, KEYEVENTF_KEYUP, 0);
                    Thread.Sleep(200);
                    WindowsAPI.keybd_event(VK_CONTROL, 0x9d, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, 0);

                    WindowsAPI.keybd_event(VK_TAB, 0, KEYEVENTF_EXTENDEDKEY, 0);
                    WindowsAPI.keybd_event(VK_TAB, 0, KEYEVENTF_KEYUP, 0);
                    accountPasted = true;
                }
                else if (pasteToGame)
                {
                    accountCopyFailed = true;
                }

                bool otpCopied = TrySetClipboardText(textBox3.Text, "複製遊戲密碼", !accountCopyFailed);
                if (accountPasted && otpCopied)
                {
                    Thread.Sleep(250);
                    WindowsAPI.keybd_event(VK_CONTROL, 0x9d, KEYEVENTF_EXTENDEDKEY, 0);
                    WindowsAPI.keybd_event(VK_V, 0x9e, 0, 0);
                    Thread.Sleep(200);
                    WindowsAPI.keybd_event(VK_V, 0x9e, KEYEVENTF_KEYUP, 0);
                    Thread.Sleep(200);
                    WindowsAPI.keybd_event(VK_CONTROL, 0x9d, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, 0);

                    WindowsAPI.keybd_event(VK_ENTER, 0, 0, 0);
                    WindowsAPI.keybd_event(VK_ENTER, 0, KEYEVENTF_KEYUP, 0);

                    listView1.Items[accIndex].BackColor = Color.Green;
                    listView1.Items[accIndex].Selected = false;
                }


            }

            // errexit may have returned to the login screen, where the QR worker
            // can already have created a new client that is not logged in.
            if (this.bfClient != null && !this.loginWorker.IsBusy && !this.qrWorker.IsBusy && !this.pingWorker.IsBusy)
                this.pingWorker.RunWorkerAsync();
        }

        private bool TrySetClipboardText(string text, string operation, bool showError = true)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            try
            {
                Clipboard.SetText(text);
                return true;
            }
            catch (Exception e)
            {
                Debug.WriteLine(
                    "[Clipboard] " + operation + " failed. Type=" + e.GetType().FullName +
                    ", HRESULT=0x" + e.HResult.ToString("X8") +
                    ", Apartment=" + Thread.CurrentThread.GetApartmentState() +
                    ", Message=" + e.Message);
                if (showError)
                {
                    MessageBox.Show(
                        "無法存取系統剪貼簿，內容未自動複製。\r\n" +
                        "若正在取得遊戲密碼，密碼仍會顯示在主畫面，可改用手動輸入。\r\n\r\n" +
                        "操作：" + operation + "\r\n" +
                        "錯誤：" + e.GetType().Name + "\r\n" +
                        "HRESULT：0x" + e.HResult.ToString("X8") + "\r\n" +
                        e.Message,
                        "剪貼簿存取失敗",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                return false;
            }
        }

        // Ping to Beanfun website.
        private void pingWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            Thread.CurrentThread.Name = "ping Worker";
            Debug.WriteLine("pingWorker start");
            const int WaitSecs = 60; // 1min
            const int MaxPingFailures = 5; // consecutive failed requests, 4 minutes or more
            int failures = 0;

            while (true)
            {
                if (this.pingWorker.CancellationPending)
                {
                    Debug.WriteLine("break duo to cancel");
                    break;
                }

                if (this.getOtpWorker.IsBusy || this.loginWorker.IsBusy)
                {
                    Debug.WriteLine("ping.busy sleep 1s");
                    System.Threading.Thread.Sleep(1000 * 1);
                    continue;
                }

                if (this.bfClient == null)
                {
                    Debug.WriteLine("break due to no client");
                    break;
                }

                try
                {
                    this.bfClient.Ping();
                    failures = 0;
                }
                catch (Exception ex)
                {
                    // Retry quietly; give up after repeated failed requests.
                    Debug.WriteLine("ping failed: " + ex.Message);
                    if (++failures >= MaxPingFailures)
                    {
                        Debug.WriteLine("ping stopped after repeated failed requests");
                        break;
                    }
                }

                for (int i = 0; i < WaitSecs; ++i)
                {
                    if (this.pingWorker.CancellationPending)
                        break;
                    System.Threading.Thread.Sleep(1000 * 1);
                }
            }
        }

        private void pingWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Debug.WriteLine("ping.done");
        }

        private void qrWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            this.bfClient = new BeanfunClient();
            string skey = this.bfClient.GetSessionkey();
            this.qrcodeClass = this.bfClient.GetQRCodeValue(skey, (bool)e.Argument);
        }

        private void qrWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            this.loginMethodInput.Enabled = true;
            wait_qrWorker_notify.Visible = false;
            this.useNewQRCode.Enabled = true;
            this.qrReload.Enabled = true;
            // A request that threw leaves the previous QR code in place.
            if (e.Error != null)
                this.qrcodeClass = null;
            if (this.loginMethodInput.SelectedIndex != (int)LoginMethod.QRCode)
                return;
            if (this.qrcodeClass == null)
            {
                qrCheckLogin.Enabled = false;
                qrcodeImg.Image = null;
                // Say why the QR code area stays empty.
                bool blocked = this.bfClient != null && this.bfClient.IpBlocked;
                if (blocked)
                    wait_qrWorker_notify.Text = "連線過於頻繁被阻擋\n請稍候幾分鐘再試";
                else
                    wait_qrWorker_notify.Text = "QRCode 取得失敗\n請稍後再試";
                wait_qrWorker_notify.Visible = true;
                SetQrLink(null);
                if (blocked)
                    errexit(IpBlockedMessage, 2);
            }
            else
            {
                SetQrLink(this.qrcodeClass.oldAppQRCode ? null : GetQrDeepLink(this.qrcodeClass.value));
                qrcodeImg.Image = qrcodeClass.bitmap;
                qrCheckLogin.Enabled = true;
            }
        }

        // The link the beanfun! app opens for the QR code on screen, or null.
        private string qrLink;

        private void SetQrLink(string link)
        {
            this.qrLink = string.IsNullOrEmpty(link) ? null : link;
            bool available = this.qrLink != null;
            qrLinkHint.Visible = available;
            qrcodeImg.Cursor = available ? Cursors.Hand : Cursors.Default;
            Tip.SetToolTip(qrcodeImg, available ? "點擊複製登入 Deeplink" : null);
        }

        // The server may wrap the app link in a redirect page address,
        // .../deeplink?url=<app link>; hand out the app link itself.
        private static string GetQrDeepLink(string value)
        {
            if (string.IsNullOrEmpty(value))
                return null;
            Uri uri;
            if (Uri.TryCreate(value, UriKind.Absolute, out uri)
                && uri.AbsolutePath.IndexOf("deeplink", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                foreach (string pair in uri.Query.TrimStart('?').Split('&'))
                {
                    if (pair.StartsWith("url=", StringComparison.OrdinalIgnoreCase) && pair.Length > 4)
                        return Uri.UnescapeDataString(pair.Substring(4).Replace("+", "%20"));
                }
            }
            return value;
        }

        private void qrcodeImg_Click(object sender, EventArgs e)
        {
            if (this.qrLink == null)
                return;
            if (TrySetClipboardText(this.qrLink, "點擊 QR 碼"))
                Notification.Show("已複製登入連結", qrcodeImg, qrcodeImg.Width / 2, qrcodeImg.Height / 2, 2000);
        }

        private void qrCheckLogin_Tick(object sender, EventArgs e)
        {
            if (this.qrcodeClass == null)
            {
                MessageBox.Show("QRCode not get yet");
                return;
            }
            int res = this.bfClient.QRCodeCheckLoginStatus(this.qrcodeClass);
            // The block page also reads as "expired"; do not reload into the block.
            if (res == -2 && this.bfClient.IpBlocked)
                res = -1;
            if (res != 0)
            {
                this.qrCheckLogin.Enabled = false;
                // The QR code is used up, expired or failed; so is its link.
                SetQrLink(null);
            }
            if (res == 1)
            {
                // Stays reachable by keyboard behind the account panel;
                // returning to the login screen fetches a QR code and enables it again.
                this.qrReload.Enabled = false;
                loginButton_Click(null, null);
            }
            if (res == -2)
            {
                comboBox1_SelectedIndexChanged(null, null);
            }
            if (res == -1)
            {
                // Checking stopped; this QR code can no longer complete a login.
                bool blocked = this.bfClient.IpBlocked;
                qrcodeImg.Image = null;
                wait_qrWorker_notify.Text = blocked ? "連線過於頻繁被阻擋\n請稍候幾分鐘再試" : "QRCode 已失效\n請重新載入";
                wait_qrWorker_notify.Visible = true;
                if (blocked)
                    errexit(IpBlockedMessage, 2);
            }
        }
    }
}
