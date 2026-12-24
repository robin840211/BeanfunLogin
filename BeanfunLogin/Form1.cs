using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net;
using System.Text.RegularExpressions;
using System.Collections.Specialized;
using System.Security;
using System.Security.Cryptography;
using System.IO;
using Utility.ModifyRegistry;
using Microsoft.Win32;
using System.Diagnostics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Threading;
using System.Reflection;

namespace BeanfunLogin
{
    enum LoginMethod : int {
        Regular = 0,
        QRCode = 1
    };

    public partial class main : Form
    {
        private AccountManager accountManager = null;

        public BeanfunClient bfClient;

        public BeanfunClient.QRCodeClass qrcodeClass;

        private string service_code = "610074" , service_region = "T9" , service_name = "";

        public List<GameService> gameList = new List<GameService>();

        private Version currentVersion = Assembly.GetExecutingAssembly().GetName().Version;

        private GamePathDB gamePaths = new GamePathDB();

        public main()
        {
            this.FormClosing += new FormClosingEventHandler((sender, e) => {
                if (this.bfClient != null)
                {
                    try
                    {
                        this.bfClient.Logout();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("logout failed: " + ex.Message);
                    }
                }
            });

            InitializeComponent();
            // Load the game list first so that auto login, which init() starts,
            // signs in to the remembered game instead of the default one.
            LoadGameList();
            init();
            Shown += CheckForUpdate;
        }

        public void ShowToolTip(IWin32Window ui, string title, string des, int iniDelay = 2000, bool repeat = false)
        {
            if (Properties.Settings.Default.showTip || repeat)
            {
                ToolTip toolTip = new ToolTip();
                toolTip.ToolTipTitle = title;
                toolTip.UseFading = true;
                toolTip.UseAnimation = true;
                toolTip.IsBalloon = true;
                toolTip.InitialDelay = iniDelay;

                toolTip.Show(string.Empty, ui, 3000);
                toolTip.Show(des, ui);
            }
        }

        private const string IpBlockedMessage = "連線過於頻繁被阻擋，請稍候幾分鐘再試";

        public bool errexit(string msg, int method, string title = null)
        {
            if (this.bfClient != null && this.bfClient.IpBlocked)
            {
                // Not a fault of the program or the account; never exit for it.
                MessageBox.Show(IpBlockedMessage, title);
                if (method == 1)
                    BackToLogin();
                return false;
            }

            switch (msg)
            {
                case "LoginNoResponse":
                    msg = "初始化失敗，請檢查網路連線。";
                    method = 0;
                    break;
                case "LoginNoSkey":
                    method = 0;
                    break;
                case "LoginNoAkey":
                    msg = "登入失敗，帳號或密碼錯誤。";
                    break;
                case "LoginNoAccountMatch":
                    msg = "登入失敗，無法取得帳號列表。";
                    break;
                case "LoginNoAccount":
                    msg = "找不到遊戲帳號。";
                    break;
                case "LoginUnknown":
                    msg = "登入失敗，請稍後再試";
                    method = 0;
                    break;
                case "OTPNoLongPollingKey":
                    msg = "已從伺服器斷線，請重新登入。";
                    method = 1;
                    break;
                case "OTPUnknown":
                    msg = "獲取密碼失敗，請嘗試重新登入。";
                    break;
                default:
                    break;
            }

            MessageBox.Show(msg, title);
            if (method == 0)
                Application.Exit();
            else if (method == 1)
            {
                BackToLogin();
            }

            return false;
        }

        public void BackToLogin()
        {
            this.Size = new System.Drawing.Size(459, this.Size.Height);
            panel1.SendToBack();
            panel2.BringToFront();
            panel2.Enabled = true;
            Properties.Settings.Default.autoLogin = false;
            if (this.pingWorker.IsBusy)
            {
                this.pingWorker.CancelAsync();
            }
            init();
            comboBox1_SelectedIndexChanged(null, null);

            for(int i = 0; i < accounts.Items.Count; ++i)
            {
                if ((string)accounts.Items[i] == accountInput.Text)
                {
                    accounts.SelectedIndex = i;
                    break;
                }
            }
        }

        public bool init()
        {
            try
            {
                this.Text = "BeanfunLogin - v" + currentVersion.ToString(3);
                this.AcceptButton = this.loginButton;
                this.bfClient = null;
                this.accountManager = new AccountManager();

                bool res = accountManager.init();
                if (res == false)
                    errexit("帳號記錄初始化失敗，未知的錯誤。", 0);
                refreshAccountList();
                // Properties.Settings.Default.Reset(); //SetToDefault.                  

                // Handle settings.
                if (Properties.Settings.Default.rememberAccount == true)
                    this.accountInput.Text = Properties.Settings.Default.AccountID;
                CredentialFiles.Migrate(CredentialFiles.UserStatePath, Properties.Settings.Default.entropy);
                if (Properties.Settings.Default.rememberPwd == true)
                {
                    this.rememberAccount.Enabled = false;
                    // Load password.
                    if (File.Exists(CredentialFiles.UserStatePath))
                    {
                        try
                        {
                            Byte[] cipher = File.ReadAllBytes(CredentialFiles.UserStatePath);
                            string entropy = Properties.Settings.Default.entropy;
                            byte[] plaintext = ProtectedData.Unprotect(cipher, Encoding.UTF8.GetBytes(entropy), DataProtectionScope.CurrentUser);
                            this.passwdInput.Text = System.Text.Encoding.UTF8.GetString(plaintext);
                        }
                        catch (Exception e)
                        {
                            CredentialFiles.DeleteUndecryptable(CredentialFiles.UserStatePath, e);
                        }
                    }
                }
                if (Properties.Settings.Default.autoLogin == true)
                {
                    this.UseWaitCursor = true;
                    this.panel2.Enabled = false;
                    this.loginButton.Text = "請稍後...";
                    this.loginWorker.RunWorkerAsync();
                }
                if (gamePaths.Get("新楓之谷") == "")
                {
                    ModifyRegistry myRegistry = new ModifyRegistry();
                    myRegistry.BaseRegistryKey = Registry.CurrentUser;
                    myRegistry.SubKey = "Software\\Gamania\\MapleStory";
                    if (myRegistry.Read("Path") != "")
                    {
                        gamePaths.Set("新楓之谷", myRegistry.Read("Path"));
                        gamePaths.Save();
                    }
                }

                this.loginMethodInput.SelectedIndex = safeReadLoginMethodSetting();
                this.textBox3.Text = "";

                if (this.accountInput.Text == "")
                    this.ActiveControl = this.accountInput;
                else if (this.passwdInput.Text == "")
                    this.ActiveControl = this.passwdInput;

                // .NET textbox full mode bug.
                //this.accountInput.ImeMode = ImeMode.OnHalf;
                //this.passwdInput.ImeMode = ImeMode.OnHalf;
                return true;
            }
            catch (Exception e)
            { 
                return errexit("初始化失敗，未知的錯誤。" + e.Message, 0); 
            }
        }

        public class GameService
        {
            public string name { get; set; }
            public string service_code { get; set; }
            public string service_region { get; set; }

            public GameService(string name, string service_code, string service_region)
            {
                this.name = name;
                this.service_code = service_code;
                this.service_region = service_region;
            }
        }

        private void LoadGameList()
        {
            try
            {
                string res;
                using (var wc = new WebClient())
                    res = Encoding.UTF8.GetString(wc.DownloadData(BeanfunClient.PortalHost + "/game_zone/"));
                Regex reg = new Regex("Services.ServiceList = (.*);");
                // Dirty hacky code copied from the url above.
                string json = "[{\"ServiceCode\":\"611639\",\"ServiceRegion\":\"T0\",\"ServiceSubtypeName\":\"角色扮演\",\"ServiceFamilyName\":\"天堂國際伺服器\",\"ServiceWebsiteURL\":\"https://tw.beanfun.com/lineagenew\",\"ServiceForumPageURL\":null,\"ServiceRank\":0,\"ServiceXLargeImageName\":\"https://images.beanfun.com/GameZone/20190807113741791_xl.jpg\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/20190807113741791.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20190807183837199_s.jpg\",\"ServiceDownloadURL\":\"https://tw.hicdn.beanfun.com/beanfun/GamaWWW/lineagenew/remastered/download/index.html\",\"IsHotGame\":false,\"IsNewGame\":true,\"ServiceStartMode\":0,\"ServiceName\":\"天堂國際伺服器\"},{\"ServiceCode\":\"611653\",\"ServiceRegion\":\"VA\",\"ServiceSubtypeName\":\"角色扮演\",\"ServiceFamilyName\":\"新龍之谷\",\"ServiceWebsiteURL\":\"https://dragonnest.beanfun.com/\",\"ServiceForumPageURL\":null,\"ServiceRank\":0,\"ServiceXLargeImageName\":\"https://images.beanfun.com/GameZone/20191007120943878_xl.jpg\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/20191007120943878.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20191007120943878_s.jpg\",\"ServiceDownloadURL\":\"https://tw.beanfun.com/DragonNest/beginner.aspx\",\"IsHotGame\":true,\"IsNewGame\":true,\"ServiceStartMode\":0,\"ServiceName\":\"新龍之谷\"},{\"ServiceCode\":\"600035\",\"ServiceRegion\":\"T7\",\"ServiceSubtypeName\":\"角色扮演\",\"ServiceFamilyName\":\"天堂\",\"ServiceWebsiteURL\":\"https://tw.beanfun.com/lineage\",\"ServiceForumPageURL\":null,\"ServiceRank\":1,\"ServiceXLargeImageName\":\"\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/20120928124510872.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20120928124510872_s.jpg\",\"ServiceDownloadURL\":\"https://tw-event.beanfun.com/lineage/Download/Index.aspx\",\"IsHotGame\":false,\"IsNewGame\":false,\"ServiceStartMode\":0,\"ServiceName\":\"天堂\"},{\"ServiceCode\":\"600037\",\"ServiceRegion\":\"T7\",\"ServiceSubtypeName\":\"角色扮演\",\"ServiceFamilyName\":\"天堂。健康伺服器\",\"ServiceWebsiteURL\":\"https://tw.beanfun.com/lineage\",\"ServiceForumPageURL\":null,\"ServiceRank\":3,\"ServiceXLargeImageName\":\"\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/20120928124542747.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20120928124542747_s.jpg\",\"ServiceDownloadURL\":\"https://tw.dl.lineage.beanfun.com/Lineage/TW_Lineage_8.1C7m19d.EXE\",\"IsHotGame\":false,\"IsNewGame\":false,\"ServiceStartMode\":0,\"ServiceName\":\"天堂。健康伺服器\"},{\"ServiceCode\":\"600041\",\"ServiceRegion\":\"BE\",\"ServiceSubtypeName\":\"角色扮演\",\"ServiceFamilyName\":\"天堂免費伺服器\",\"ServiceWebsiteURL\":\"https://tw.beanfun.com/LineageFree\",\"ServiceForumPageURL\":null,\"ServiceRank\":0,\"ServiceXLargeImageName\":\"https://images.beanfun.com/GameZone/20140206185307780_xl.jpg\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/20140206185307780.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20140206185307780_s.jpg\",\"ServiceDownloadURL\":\"https://tw-event.beanfun.com/lineage/Download/Index.aspx\",\"IsHotGame\":false,\"IsNewGame\":false,\"ServiceStartMode\":0,\"ServiceName\":\"天堂。免費伺服器\"},{\"ServiceCode\":\"610074\",\"ServiceRegion\":\"T9\",\"ServiceSubtypeName\":\"角色扮演\",\"ServiceFamilyName\":\"新楓之谷 MapleStory\",\"ServiceWebsiteURL\":\"https://maplestory.beanfun.com/\",\"ServiceForumPageURL\":null,\"ServiceRank\":0,\"ServiceXLargeImageName\":\"https://images.beanfun.com/GameZone/20140714122314126_xl.jpg\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/20170110120804222.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20130531183006245_s.jpg\",\"ServiceDownloadURL\":\"https://maplestory.beanfun.com/download\",\"IsHotGame\":false,\"IsNewGame\":false,\"ServiceStartMode\":0,\"ServiceName\":\"新楓之谷 Maplestory\"},{\"ServiceCode\":\"610153\",\"ServiceRegion\":\"TN\",\"ServiceSubtypeName\":\"射擊\",\"ServiceFamilyName\":\"絕對武力 online\",\"ServiceWebsiteURL\":\"https://cso.beanfun.com\",\"ServiceForumPageURL\":null,\"ServiceRank\":0,\"ServiceXLargeImageName\":\"\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/20120928124729716.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20120928124729716_s.jpg\",\"ServiceDownloadURL\":\"https://cso.beanfun.com/download.html\",\"IsHotGame\":false,\"IsNewGame\":false,\"ServiceStartMode\":0,\"ServiceName\":\"絕對武力 online\"},{\"ServiceCode\":\"300148\",\"ServiceRegion\":\"AF\",\"ServiceSubtypeName\":\"動作\",\"ServiceFamilyName\":\"艾爾之光\",\"ServiceWebsiteURL\":\"https://tw.beanfun.com/elsword\",\"ServiceForumPageURL\":null,\"ServiceRank\":0,\"ServiceXLargeImageName\":\"\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/1704295474174.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20120928125322403_s.jpg\",\"ServiceDownloadURL\":\"https://tw.beanfun.com/ELSWORD/index.aspx?url=downloads/game.aspx\",\"IsHotGame\":false,\"IsNewGame\":false,\"ServiceStartMode\":0,\"ServiceName\":\"艾爾之光\"},{\"ServiceCode\":\"600309\",\"ServiceRegion\":\"A2\",\"ServiceSubtypeName\":\"角色扮演\",\"ServiceFamilyName\":\"新瑪奇mabinogi\",\"ServiceWebsiteURL\":\"https://mabinogi.beanfun.com/Main\",\"ServiceForumPageURL\":null,\"ServiceRank\":0,\"ServiceXLargeImageName\":\"https://images.beanfun.com/GameZone/20130820175530929_xl.jpg\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/20130820175530929.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20130820175530929_s.jpg\",\"ServiceDownloadURL\":\"https://mabinogi.beanfun.com/Download?page=program\",\"IsHotGame\":false,\"IsNewGame\":false,\"ServiceStartMode\":0,\"ServiceName\":\"新瑪奇mabinogi\"},{\"ServiceCode\":\"610085\",\"ServiceRegion\":\"TC\",\"ServiceSubtypeName\":\"休閒\",\"ServiceFamilyName\":\"爆爆王\",\"ServiceWebsiteURL\":\"https://tw.beanfun.com/bnb\",\"ServiceForumPageURL\":null,\"ServiceRank\":0,\"ServiceXLargeImageName\":\"\",\"ServiceLargeImageName\":\"https://images.beanfun.com/GameZone/20130306130235034.jpg\",\"ServiceSmallImageName\":\"https://images.beanfun.com/GameZone/20130306130235034_s.jpg\",\"ServiceDownloadURL\":\"https://tw.beanfun.com/bnb/download.htm\",\"IsHotGame\":false,\"IsNewGame\":false,\"ServiceStartMode\":0,\"ServiceName\":\"爆爆王\"}]";
                if (reg.IsMatch(res))
                {
                    json = reg.Match(res).Groups[1].Value;
                }

                JArray a = JArray.Parse(json);
                foreach (JObject game in a)
                {
                    Debug.Write(game["ServiceCode"]);
                    this.comboBox2.Items.Add((string)game["ServiceFamilyName"]);
                    gameList.Add(new GameService((string)game["ServiceFamilyName"], (string)game["ServiceCode"], (string)game["ServiceRegion"]));
                }

                try
                {

                    string gameCode;
                    int gameIndex = 0;
                    foreach (GameService gs in gameList)
                    {
                        gameCode = $"{ gs.service_code }_{ gs.service_region }";
                        if (gameCode.Equals(Properties.Settings.Default.loginGame)) break;
                        gameIndex++;
                    }
                    if (gameList.Count > gameIndex) this.comboBox2.SelectedIndex = gameIndex;
                } catch {}

            }
            catch { return; }
        }

        private async void CheckForUpdate(object sender, EventArgs e)
        {
            const string repo = "robin840211/BeanfunLogin";
            try
            {
                string response;
                using (var wc = new WebClient { Encoding = Encoding.UTF8 })
                {
                    wc.Headers[HttpRequestHeader.UserAgent] = "BeanfunLogin/" + currentVersion.ToString(3);
                    response = await wc.DownloadStringTaskAsync("https://api.github.com/repos/" + repo + "/releases/latest");
                }

                string tag = (string)JObject.Parse(response)["tag_name"];
                var match = Regex.Match(tag ?? "", @"^Release-(\d+\.\d+\.\d+(?:\.\d+)?)\z");
                Version latest;
                if (IsDisposed || !Version.TryParse(match.Groups[1].Value, out latest) || latest <= currentVersion)
                    return;

                string version = latest.ToString();
                if (version == Properties.Settings.Default.IgnoreVersion)
                    return;

                Properties.Settings.Default.IgnoreVersion = version;
                Properties.Settings.Default.Save();
                if (MessageBox.Show(this, "有新版本 " + version + "，是否前往查看更新內容並下載？\n此版本只會提醒一次。",
                    "檢查更新", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    Process.Start("https://github.com/" + repo + "/releases/tag/" + tag);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Update check failed: " + ex.Message);
            }
        }

        private void refreshAccountList()
        {
            string[] accArray = accountManager.getAccountList();
            accounts.Items.Clear();
            accounts.Items.AddRange(accArray);
        }

        // The login botton.
        private void loginButton_Click(object sender, EventArgs e)
        {

            foreach (ListViewItem item in listView1.Items)
                item.BackColor = DefaultBackColor;
            if (this.pingWorker.IsBusy)
            {
                this.pingWorker.CancelAsync();
            }
            if (this.rememberAccount.Checked == true)
                Properties.Settings.Default.AccountID = this.accountInput.Text;
            if (this.rememberAccPwd.Checked == true)
            {
                try
                {
                    // Create random entropy of 8 characters.
                    var chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
                    var random = new Random();
                    string entropy = new string(Enumerable.Repeat(chars, 8).Select(s => s[random.Next(s.Length)]).ToArray());

                    CredentialFiles.Write(CredentialFiles.UserStatePath, ciphertext(this.passwdInput.Text, entropy));
                    // Keep the old entropy unless the new file was written.
                    Properties.Settings.Default.entropy = entropy;
                }
                catch (Exception ex)
                {
                    // The file still holds the previous password, which may
                    // belong to another account; stop using it.
                    Properties.Settings.Default.entropy = "";
                    MessageBox.Show("無法儲存帳號密碼：" + ex.Message);
                }
            }
            else
            {
                Properties.Settings.Default.entropy = "";
                try
                {
                    CredentialFiles.Delete(CredentialFiles.UserStatePath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("無法儲存帳號密碼：" + ex.Message);
                }
            }
            Properties.Settings.Default.Save();


            this.UseWaitCursor = true;
            this.panel2.Enabled = false;

            this.loginButton.Text = "請稍後...";
            this.loginWorker.RunWorkerAsync();
        }    

        // The get OTP button.
        private void getOtpButton_Click(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count <= 0 || this.loginWorker.IsBusy) return;
            if (this.pingWorker.IsBusy)
            {
                this.pingWorker.CancelAsync();
            }
            if (Properties.Settings.Default.autoSelect == true)
            {
                RememberAutoSelectAccount(listView1.SelectedItems[0].Index);
                Properties.Settings.Default.Save();
            }

            this.textBox3.Text = "獲取密碼中...";
            this.listView1.Enabled = false;
            this.getOtpButton.Enabled = false;
            this.comboBox2.Enabled = false;
            // Going back now would drop the client the worker is using.
            this.button1.Enabled = false;
            this.getOtpWorker.RunWorkerAsync(listView1.SelectedItems[0].Index);
        }

        // Building ciphertext by 3DES.
        private byte[] ciphertext(string plaintext, string key)
        {
            byte[] plainByte = Encoding.UTF8.GetBytes(plaintext);
            byte[] entropy = Encoding.UTF8.GetBytes(key);
            return ProtectedData.Protect(plainByte, entropy, DataProtectionScope.CurrentUser);
        }


        /* Handle other elements' statements. */
        private void BackToLogin_ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (this.getOtpWorker.IsBusy)
                return;
            BackToLogin();
        }

        private void SetGamePath_ToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            string identName = comboBox2.SelectedItem.ToString();
            string binaryName = gamePaths.GetAlias(identName);
            if (binaryName == identName) binaryName = "*.exe";
            openFileDialog.Filter = String.Format("{0} ({1})|{1}|All files (*.*)|*.*", identName, binaryName);
            openFileDialog.Title = "Set Path.";
            openFileDialog.InitialDirectory = gamePaths.Get(identName);

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string file = openFileDialog.FileName;
                gamePaths.Set(identName, file);
                gamePaths.Save();
            }
        }

        private void checkBox3_CheckedChanged(object sender, EventArgs e)
        {
            if (this.checkBox3.Checked == true)
            {
                Properties.Settings.Default.autoLogin = true;
                this.rememberAccount.Checked = true;
                this.rememberAccPwd.Checked = true;
                this.rememberAccount.Enabled = false;
                this.rememberAccPwd.Enabled = false;
            }
            else
            {
                Properties.Settings.Default.autoLogin = false;
                this.rememberAccount.Enabled = true;
                this.rememberAccPwd.Enabled = true;
            }

            Properties.Settings.Default.Save();
        }

        private void checkBox2_CheckedChanged(object sender, EventArgs e)
        {
            if (this.rememberAccPwd.Checked == true)
            {
                Properties.Settings.Default.rememberPwd = true;
                this.rememberAccount.Checked = true;
                this.rememberAccPwd.Checked = true;
                this.rememberAccount.Enabled = false;
            }
            else
            {
                Properties.Settings.Default.rememberPwd = false;
                this.rememberAccount.Enabled = true;
            }
        }

        // Remember the game account for "下次自動選擇" by game and account ID.
        // A list position alone points at another account after the game,
        // the Beanfun account or the order of the list changes.
        private void RememberAutoSelectAccount(int index)
        {
            Properties.Settings.Default.autoSelectIndex = index;
            if (index < this.bfClient.accountList.Count)
                Properties.Settings.Default.autoSelectAccount =
                    service_code + "_" + service_region + ":" + this.bfClient.accountList[index].sacc;
        }

        // Returns the list position of the remembered game account, or -1
        // when it is not in the current list.
        private int FindAutoSelectIndex()
        {
            string saved = Properties.Settings.Default.autoSelectAccount;
            if (string.IsNullOrEmpty(saved))
                return Properties.Settings.Default.autoSelectIndex; // saved by 1.12.0 or earlier

            string game = service_code + "_" + service_region + ":";
            if (!saved.StartsWith(game, StringComparison.Ordinal))
                return -1;
            string account = saved.Substring(game.Length);
            return this.bfClient.accountList.FindIndex(a => a.sacc == account);
        }

        private void checkBox4_CheckedChanged(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count > 0)
            {
                if (this.checkBox4.Checked == true && this.listView1.SelectedItems[0].Index != -1 && this.listView1.SelectedItems[0].Index <= this.bfClient.accountList.Count())
                {
                    RememberAutoSelectAccount(this.listView1.SelectedItems[0].Index);
                    Properties.Settings.Default.autoSelect = true;
                }
                else
                    Properties.Settings.Default.autoSelect = false;
            }
            Properties.Settings.Default.Save();
        }

        private void textBox3_OnClick(object sender, EventArgs e)
        {
            if (textBox3.Text == "" || textBox3.Text == "獲取失敗") return;
            TrySetClipboardText(textBox3.Text, "點選密碼欄位");
        }

        private void listView1_DoubleClick(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count == 1)
            {
                TrySetClipboardText(
                    this.bfClient.accountList[this.listView1.SelectedItems[0].Index].sacc,
                    "雙擊遊戲帳號");
            }
        }

        private void listView1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count == 1)
                this.getOtpButton.Text = "獲取密碼";
        }

        // login method changed event
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            qrCheckLogin.Enabled = false;

            accountInput.Visible = true;
            accountLabel.Visible = true;

            passLabel.Visible = true;
            passwdInput.Visible = true;

            qrReload.Visible = false;
            qrcodeImg.Visible = false;
            SetQrLink(null);

            rememberAccount.Visible = true;
            rememberAccPwd.Visible = true;
            checkBox3.Visible = true;
            loginButton.Visible = true;

            wait_qrWorker_notify.Visible = false;

            this.gamaotp_challenge_code_output.Text = "";

            Properties.Settings.Default.loginMethod = this.loginMethodInput.SelectedIndex;

            if (Properties.Settings.Default.loginMethod == (int)LoginMethod.QRCode)
            {
                accountInput.Visible = false;
                accountLabel.Visible = false;

                passLabel.Visible = false;
                passwdInput.Visible = false;

                // The old QR image no longer loads; its checkbox stays hidden
                // and unsaved, so the new image is always used.
                qrReload.Visible = true;
                qrcodeImg.Visible = true;

                rememberAccount.Visible = false;
                rememberAccPwd.Visible = false;
                checkBox3.Visible = false;
                loginButton.Visible = false;
                ReloadQrCode();
            }
            else
            {
                this.passLabel.Text = "密碼";
            }
        }

        private void delete_Click(object sender, EventArgs e)
        {
            ListBox.SelectedObjectCollection selectedItems = new ListBox.SelectedObjectCollection(accounts);
            selectedItems = accounts.SelectedItems;

            if (accounts.SelectedIndex != -1)
            {
                for (int i = selectedItems.Count - 1; i >= 0; i--)
                {
                    accountManager.removeAccount(accounts.GetItemText(selectedItems[i]));
                    refreshAccountList();
                }
            }
        }

        /// <summary>
        /// After we removed PlaySafe and keypasco, the index of QRCode has beed shrinked to 1.
        /// </summary>
        /// <returns></returns>
        private int safeReadLoginMethodSetting()
        {
            int v = Properties.Settings.Default.loginMethod;
            switch (v)
            {
                case 3: // QRCode
                    // fix setting.
                    Properties.Settings.Default.loginMethod = 1;
                    return 1;
                case 1: // PlaySafe or New QRCode.
                    return 1;
                case 2: // KeyPasco
                    // fix setting.
                    Properties.Settings.Default.loginMethod = 0;
                    return 0;
            }

            return 0;
        }

        private void import_Click(object sender, EventArgs e)
        {
            // Only Regular login is working, QRCode doesn't need to keep account or password.
            bool res = accountManager.addAccount(accountInput.Text, passwdInput.Text, (int)LoginMethod.Regular);
            if (res == false)
                errexit("帳號記錄新增失敗",0);
            refreshAccountList();
        }

        /// <summary>
        ///  Read account from account manager and fill in to account/password input box.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void export_Click(object sender, EventArgs e)
        {
            if(accounts.SelectedIndex != -1)
            {
                string account = accounts.SelectedItem.ToString();
                string passwd = accountManager.getPasswordByAccount(account);
                int method = accountManager.getMethodByAccount(account);

                if( passwd == null || method == -1 )
                {
                    errexit("帳號記錄讀取失敗。", 0);
                }

                accountInput.Text = account;
                passwdInput.Text = passwd;
                // Only Regular login is working, QRCode doesn't need to keep account or password.
                loginMethodInput.SelectedIndex = (int)LoginMethod.Regular;
            }
        }

        private void autoPaste_CheckedChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.Save();
        }

        private void rememberAccount_CheckedChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.Save();
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.Save();
        }

        private void label1_Click(object sender, EventArgs e)
        {
            var f = new FormAccRecovery(this.accountManager);
            f.ShowDialog();
            refreshAccountList();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (this.getOtpWorker.IsBusy)
                return;
            if (this.pingWorker.IsBusy)
            {
                this.pingWorker.CancelAsync();
            }
            try
            {
                this.bfClient.Logout();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("logout failed: " + ex.Message);
            }
            BackToLogin();
        }

        /// <summary>
        /// Set GamePath from File Dialog
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button2_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            string identName = comboBox2.SelectedItem.ToString();
            string binaryName = gamePaths.GetAlias(identName);
            if (binaryName == identName) binaryName = "*.exe";
            openFileDialog.Filter = String.Format("{0} ({1})|{1}|All files (*.*)|*.*", identName, binaryName);
            openFileDialog.Title = "Set Path.";
            openFileDialog.InitialDirectory = gamePaths.Get(identName);

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string file = openFileDialog.FileName;
                gamePaths.Set(identName, file);
                gamePaths.Save();
            }
        }

        private void useNewQRCode_CheckedChanged(object sender, EventArgs e)
        {
            if (this.loginMethodInput.SelectedIndex == (int)LoginMethod.QRCode)
                ReloadQrCode();
        }

        private void qrReload_Click(object sender, EventArgs e)
        {
            ReloadQrCode();
        }

        // Drops the QR code on screen and fetches a new one.
        private void ReloadQrCode()
        {
            if (this.qrWorker.IsBusy)
                return;
            qrCheckLogin.Enabled = false;
            SetQrLink(null);
            qrcodeImg.Image = null;
            wait_qrWorker_notify.Text = "取得 QRCode 中\n請稍後";
            wait_qrWorker_notify.Visible = true;
            this.loginMethodInput.Enabled = false;
            this.useNewQRCode.Enabled = false;
            this.qrReload.Enabled = false;
            this.qrWorker.RunWorkerAsync(!useNewQRCode.Checked);
        }

        // game changed event
        private void comboBox2_SelectedIndexChanged_1(object sender, EventArgs e)
        {
            GameService selectedGS = gameList[this.comboBox2.SelectedIndex];
            string gameCode = $"{ selectedGS.service_code }_{ selectedGS.service_region }";
            Properties.Settings.Default.loginGame = gameCode;
            try
            {
                service_code = gameList[this.comboBox2.SelectedIndex].service_code;
                service_region = gameList[this.comboBox2.SelectedIndex].service_region;
                service_name = comboBox2.SelectedItem.ToString();
            }
            catch
            {
                return;
            }

            if (this.bfClient != null && !loginWorker.IsBusy && !getOtpWorker.IsBusy)
            {
                comboBox2.Enabled = false;
                try
                {
                    this.bfClient.GetAccounts(service_code, service_region);
                }
                catch (Exception ex)
                {
                    // Do not leave the previous game's accounts under the new game.
                    this.bfClient.accountList.Clear();
                    this.bfClient.errmsg = "取得帳號列表失敗，請重新選擇遊戲再試一次。\n\n" + ex.Message;
                }
                finally
                {
                    redrawSAccountList();
                    comboBox2.Enabled = true;
                }
                if (this.bfClient.errmsg != null)
                {
                    errexit(this.bfClient.errmsg, 2);
                    this.bfClient.errmsg = null;
                }
            }
        }

        private void main_FormClosed(object sender, FormClosedEventArgs e)
        {
            gamePaths.Save();
            Properties.Settings.Default.Save();
        }
    }
}
