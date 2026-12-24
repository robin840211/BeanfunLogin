# BeanfunLogin

繁體中文 | [English](README.en.md)

不必開啟瀏覽器，就能登入 Beanfun、取得遊戲帳號的一次性密碼（OTP）並啟動遊戲的 Windows 登入器。最初為新楓之谷製作，也支援 Beanfun 遊戲清單中的其他遊戲。

[下載最新版本](https://github.com/robin840211/BeanfunLogin/releases/latest) · [版本紀錄](CHANGELOG.md)

<!-- site:start -->
## 系統需求

- Windows 7 SP1、Windows 8.1、Windows 10 或更新版本。
- [.NET Framework 4.7.2](https://dotnet.microsoft.com/download/dotnet-framework/net472) 以上（Windows 10 1803 之後的版本已內建）。

<!-- site:end -->

## 下載與安裝

到 [Releases](https://github.com/robin840211/BeanfunLogin/releases/latest) 任選一種：

| 檔案 | 說明 |
| --- | --- |
| `BeanfunLogin.exe` | 單檔執行檔，放到任意資料夾直接執行 |
| `BeanfunLogin.zip` | 上述執行檔的壓縮包（另有檔名帶版本號的同一份檔案） |
| `BeanfunLogin.msi` | 安裝包，會建立開始功能表與桌面捷徑 |

程式啟動時會檢查本 repo 的 Releases，有新版時提醒一次。

<!-- site:start -->
## 使用說明

1. 開啟 `BeanfunLogin.exe`，選擇登入模式：
   - **一般登入**：輸入 Beanfun 帳號與密碼後按**登入**。
   - **QRCode**：以 beanfun! App 掃描畫面上的 QR Code。掃描失敗時，可切換**使用新版 QRCode 圖片**再試。使用新版圖片時，點一下 QR Code 可複製登入連結，在手機上開啟即可直接叫出 beanfun! App。
2. 登入後選擇遊戲與遊戲帳號，按**獲取密碼**（尚未選取帳號時，按鈕顯示為**啟動遊戲**）。程式會取得 OTP，並依設定開啟遊戲。
3. 取得的密碼會自動複製到剪貼簿，在遊戲登入畫面的密碼欄按 `Shift`+`Insert` 貼上。
4. 需要貼上遊戲帳號時，雙擊清單中的帳號即可複製。剪貼簿一次只保留一項，帳號與密碼要分別複製、貼上；點一下密碼欄位可再次複製密碼。

遊戲斷線或要換帳號時，回到遊戲登入畫面，在程式中重新取得密碼並貼上即可，不必重開遊戲。

登入期間程式會每分鐘連線 Beanfun 一次以保持登入，避免閒置過久被登出。

遊戲沒有自動開啟時，按**設定遊戲路徑**選擇遊戲主程式（例如 `MapleStory.exe`）。

## 功能

| 選項 | 作用 |
| --- | --- |
| 記住帳號 | 下次啟動時自動填入 Beanfun 帳號 |
| 記住帳密 | 連同密碼一併儲存並自動填入 |
| 自動登入 | 啟動程式時自動登入已記住的帳號 |
| 下次自動選擇 | 登入後自動選取上次使用的遊戲帳號並取得密碼；換了遊戲或找不到該帳號時不會自動選取 |
| 自動開啟遊戲 | 取得密碼後自動啟動遊戲主程式 |
| 自動輸入 | 取得密碼時若新楓之谷視窗已開啟，自動貼上帳號與密碼並登入（僅支援新楓之谷） |

帳號清單旁的**儲存**、**讀取**、**刪除**可管理多組 Beanfun 帳密，方便切換。

## 資料與隱私

- 記住的密碼存在 `UserState.dat`，多組帳密存在 `UserList.dat`，兩者都放在 `%LOCALAPPDATA%\BeanfunLogin`，以 Windows 資料保護 API（DPAPI）加密，只有同一個 Windows 使用者能解開。請勿將這兩個檔案提供給他人。
- 記住的 Beanfun 帳號（不含密碼）、自動選擇的遊戲帳號與各項選項存在 `%LOCALAPPDATA%\BeanfunLogin\settings.xml`，未加密。更新版本或搬動程式位置都會沿用這份設定；檔案損毀時程式會自動重置為預設值並提示。
- 自 1.12.0 起，程式不再蒐集或傳送任何使用統計。程式只會連線到 Beanfun 的服務，以及 GitHub 的版本檢查 API。

## 常見問題

**程式顯示需要安裝 .NET Framework？**

請安裝 [.NET Framework 4.7.2](https://dotnet.microsoft.com/download/dotnet-framework/net472) 或更新版本。

**遊戲沒有正常開啟，或顯示需要以系統管理員身分開啟？**

先按**設定遊戲路徑**重新選擇遊戲主程式再試。仍然失敗時，在遊戲主程式上按右鍵選**內容**，於**相容性**頁面勾選**以系統管理員身分執行此程式**，再手動開啟遊戲。

**更新登入器後，取得密碼時不會自動開啟遊戲？**

重新設定一次遊戲路徑，並確認已勾選**自動開啟遊戲**。也可以手動開啟遊戲，在登入畫面自行貼上帳密。

**遊戲改版後按啟動沒有反應？**

先手動執行一次遊戲主程式完成更新，之後即可正常使用。

**筆電沒有獨立的 `Insert` 鍵？**

多數筆電可用 `Shift`+`Fn`+`Delete`（與 `Insert` 共用的按鍵）貼上。

**其他問題**

請到 [Issues](https://github.com/robin840211/BeanfunLogin/issues) 回報，並依範本提供系統版本與操作流程。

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

## 來源與授權

本 repo 是 [BeanfunLogin/BeanfunLogin](https://github.com/BeanfunLogin/BeanfunLogin) 的 fork，原作者為 Kai Hao（[@kevin940726](https://github.com/kevin940726)），協作者為 [@xnum](https://github.com/xnum) 與歷來的貢獻者。

以 [MIT License](LICENSE.md) 授權。
