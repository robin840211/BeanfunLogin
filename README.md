# BeanfunLogin

繁體中文 | [English](README.en.md)

第三方的 Beanfun 遊戲登入器（Windows）。登入 Beanfun 後，為選定的遊戲帳號取得一次性密碼（OTP），並可代為啟動遊戲。

[網站](https://robin840211.github.io/BeanfunLogin/) · [下載最新版本](https://github.com/robin840211/BeanfunLogin/releases/latest) · [版本紀錄](CHANGELOG.md)

<!-- site:start -->
## 目前狀況

- 建議使用 **QRCode** 登入，需要手機上的 beanfun! App。
- **一般登入**（帳號加密碼）走官方新版登入頁，尚待更多實際使用驗證。帳號已開通 gamapass、需要 OTP 或進階驗證時無法使用，請改用 QRCode。
- 最初為新楓之谷製作，Beanfun 遊戲清單中的其他遊戲也可取得密碼；「自動輸入」只支援新楓之谷。

## 系統需求

- Windows 7 SP1、Windows 8.1、Windows 10 或更新版本。
- [.NET Framework 4.7.2](https://dotnet.microsoft.com/download/dotnet-framework/net472) 以上（Windows 10 1803 之後的版本已內建）。

<!-- site:end -->

## 下載

到 [Releases](https://github.com/robin840211/BeanfunLogin/releases/latest) 任選一種：

| 檔案 | 說明 |
| --- | --- |
| `BeanfunLogin.exe` | 單檔執行檔，放到任意資料夾直接執行 |
| `BeanfunLogin.zip` | 上述執行檔的壓縮包（另有檔名帶版本號的同一份檔案） |
| `BeanfunLogin.msi` | 安裝包，會建立開始功能表與桌面捷徑 |

程式啟動時會檢查本 repo 的 Releases，有新版時提醒一次；更新方式是下載新檔案取代舊檔，設定會保留。

<!-- site:start -->
## 使用說明

### 登入

- **QRCode**：登入方式選 QRCode，以 beanfun! App 掃描畫面上的 QR Code 並在手機上同意。
  - 點一下 QR Code 可複製登入連結（Deeplink）；在手機上開啟該連結會直接叫出 beanfun! App，不必掃描。
  - QR Code 逾時會自動更新；取得失敗或失效時按**重新載入**。
- **一般登入**：輸入 Beanfun 帳號與密碼後按**登入**。

### 取得密碼

1. 登入後選擇遊戲與遊戲帳號，按**獲取密碼**（尚未選取帳號時，按鈕顯示為**啟動遊戲**）。
2. 密碼會自動複製到剪貼簿，在遊戲登入畫面的密碼欄按 `Shift`+`Insert` 貼上。
3. 需要遊戲帳號時，雙擊清單中的帳號即可複製。剪貼簿一次只保留一項，帳號與密碼要分別複製、貼上；點一下密碼欄位可再次複製密碼。

- 遊戲斷線或要換帳號時，回到遊戲登入畫面，在程式中重新取得密碼並貼上即可，不必重開遊戲。
- 遊戲沒有自動開啟時，按**設定遊戲路徑**選擇遊戲主程式（例如 `MapleStory.exe`）。
- 登入期間程式每分鐘連線 Beanfun 一次以保持登入；連續失敗多次後會停止，下次取得密碼時恢復。

## 選項

| 選項 | 作用 |
| --- | --- |
| 記住帳號 | 下次啟動時自動填入 Beanfun 帳號（一般登入） |
| 記住帳密 | 連同密碼一併儲存並自動填入（一般登入） |
| 自動登入 | 啟動程式時自動登入已記住的帳號（一般登入） |
| 下次自動選擇 | 登入後自動選取上次使用的遊戲帳號並取得密碼；換了遊戲或找不到該帳號時不會自動選取 |
| 自動開啟遊戲 | 取得密碼後自動啟動遊戲主程式 |
| 自動輸入 | 取得密碼時若新楓之谷視窗已開啟，自動貼上帳號與密碼並登入（僅支援新楓之谷） |

帳號清單旁的**儲存**、**讀取**、**刪除**可管理多組 Beanfun 帳密（一般登入）。

## 資料存放位置

程式不會在執行檔旁建立檔案，資料都放在 `%LOCALAPPDATA%\BeanfunLogin`：

| 檔案 | 內容 |
| --- | --- |
| `settings.xml` | 各項選項、記住的 Beanfun 帳號（不含密碼）、自動選擇的遊戲帳號、遊戲路徑；未加密 |
| `UserState.dat` | 記住的密碼 |
| `UserList.dat` | 以「儲存」保留的多組帳密 |

- 兩個 `.dat` 以 Windows 資料保護 API（DPAPI）加密，只有同一個 Windows 使用者能解開；請勿提供給他人。
- 更新版本或搬動程式位置都會沿用這些資料。`settings.xml` 損毀時程式會自動重置為預設值並提示。
- 同一個 Windows 使用者開啟多份程式時共用這些資料。
- 要清除所有資料，關閉程式後刪除該資料夾即可。
- 程式只會連線到 Beanfun（遊戲橘子）的服務，以及 GitHub 的版本檢查 API；自 1.12.0 起不蒐集或傳送任何使用統計。

## 常見問題

**顯示「連線過於頻繁被阻擋」？**

Beanfun 會暫時阻擋短時間內連線過多的 IP。等待幾分鐘後再按**重新載入**或重新登入。

**QR Code 顯示取得失敗或已失效？**

按**重新載入**。持續失敗時，先以瀏覽器確認 Beanfun 官方網站能否正常登入。

**一般登入失敗？**

依畫面上的訊息處理；訊息提示改用 QRCode，或原因不明時，請改用 QRCode 登入。

**程式顯示需要安裝 .NET Framework？**

請安裝 [.NET Framework 4.7.2](https://dotnet.microsoft.com/download/dotnet-framework/net472) 或更新版本。

**遊戲沒有正常開啟，或顯示需要以系統管理員身分開啟？**

先按**設定遊戲路徑**重新選擇遊戲主程式再試。仍然失敗時，在遊戲主程式上按右鍵選**內容**，於**相容性**頁面勾選**以系統管理員身分執行此程式**，再手動開啟遊戲，並在登入畫面自行貼上帳密。

**遊戲改版後按啟動沒有反應？**

先手動執行一次遊戲主程式完成更新，之後即可正常使用。

**筆電沒有獨立的 `Insert` 鍵？**

多數筆電可用 `Shift`+`Fn`+`Delete`（與 `Insert` 共用的按鍵）貼上。

**其他問題**

請到 [Issues](https://github.com/robin840211/BeanfunLogin/issues) 回報，並依範本提供系統版本與操作流程。

## 致謝

本 repo 是 [BeanfunLogin/BeanfunLogin](https://github.com/BeanfunLogin/BeanfunLogin) 的 fork，目前由 [@robin840211](https://github.com/robin840211) 維護，目標是讓它在官方改版後能繼續使用。

原專案：

- **Kai Hao（[@kevin940726](https://github.com/kevin940726)）**：原作者，建立了這個專案。
- **[@xnum](https://github.com/xnum)**：協作者，長期維護並加入多帳號管理等功能。
- 原專案歷來的所有貢獻者。

維護過程中參考過的修改與協助（不在本 repo 的提交紀錄中，特此列出）：

- **[@dkalke](https://github.com/dkalke)**：在官方改版期間提供過修復版。
- **[@justmatthew00](https://github.com/justmatthew00)**：瑪奇等其他遊戲的修復，本 repo 相關的修正參考了這些修改。
- **[pungin/Beanfun](https://github.com/pungin/Beanfun)**：QRCode 登入連結的做法參考自這個專案。

以 [MIT License](https://github.com/robin840211/BeanfunLogin/blob/master/LICENSE.md) 授權。

<!-- site:end -->

## 開發

1. 安裝 Visual Studio 的「.NET 桌面開發」工作負載與 .NET Framework 4.7.2 目標套件。
2. 開啟 `BeanfunLogin.sln`，在方案上按右鍵選「還原 NuGet 套件」。
3. 選擇 `Debug | Any CPU`，在 `Program.cs` 的 `Run();` 設中斷點，按 F5。主程式以 x86 執行，偵錯符號和 DLL 放在 `BeanfunLogin\bin\Debug`。
4. 修改主畫面時，在方案總管選取 `Form1.cs`，按 Shift+F7 開啟設計工具。
5. 發行時選擇 `Release | Any CPU`，執行「建置方案」，取用 `BeanfunLogin\bin\Release\BeanfunLogin.exe` 單檔。

選用的 MSI 安裝包需先建置 Release，再從 Developer Command Prompt 於方案目錄使用 WiX Toolset 3.14 執行：

```bat
msbuild WiX\WiXInstaller.wixproj /p:Configuration=Release /p:Platform=x86 /p:DefineSolutionProperties=false /p:BuildProjectReferences=false
```

## 發布

推送任何分支時，會由 GitHub Actions 驗證 Debug、Release 與 MSI 建置；正式發布則在 `master` 手動執行工作流程，由它建立 Tag 與 GitHub Release。完整步驟見[推送與發布手冊](RELEASING.md)。
