# BeanfunLogin 推送與發布手冊

| 目的 | 操作 | 結果 |
| --- | --- | --- |
| 日常修正 | Commit 後推送分支 | 自動驗證建置 |
| 準備新版 | 修改 `AssemblyVersion`，提交並推送至 `master` | 驗證版本號及發行檔案 |
| 正式發布 | 在 GitHub Actions 手動執行 `master` | 建立 Tag、Release 並上傳附件 |
| 同步版本紀錄 | `git fetch origin --tags` | 取得遠端建立的 Tag |

**只有決定正式發布時，才在 `master` 按下 Run workflow。** 日常修正可以累積多筆提交，再統一調整版本號。

## 推送前檢查

在方案目錄開啟 PowerShell，確認 `origin` 指向 [robin840211/BeanfunLogin](https://github.com/robin840211/BeanfunLogin)，並檢查即將推送的提交：

```powershell
git status -sb
git remote get-url origin
git fetch origin
git log --oneline origin/master..master
```

建置與發布結果可在 [Actions](https://github.com/robin840211/BeanfunLogin/actions) 的 **Build and release** 查看。

## 日常修正

在 Visual Studio 測試修改後，開啟「Git 變更」，暫存相關檔案、檢查差異、輸入提交訊息，選擇「提交暫存的變更」，再按「推送」。

使用 PowerShell 時，以下以修改 `BeanfunClient.cs` 並在 `master` 工作為例：

```powershell
git status -sb
git diff
git add -- BeanfunLogin/BeanfunClient.cs
git diff --staged
git commit -m "Fix login response handling"
git push origin master
```

推送任何分支都會還原 NuGet 套件、編譯 Debug 與 Release、檢查單檔 EXE 與版號，並製作 ZIP 和 MSI。一般推送時，`build` 成功、`publish` 顯示略過即為正常結果。

## 準備版本號

以 [AssemblyInfo.cs](https://github.com/robin840211/BeanfunLogin/blob/master/BeanfunLogin/Properties/AssemblyInfo.cs) 的 `AssemblyVersion` 為準。假設已發布 `1.12.0`，下一次修正可改為：

```csharp
[assembly: AssemblyVersion("1.12.1")]
```

| 變更規模 | 版本範例 |
| --- | --- |
| 修正登入或遊戲相容性 | `1.12.1`、`1.12.2` |
| 新功能或較大調整 | `1.13.0` |
| 重大架構改版 | `2.0.0` |

需要補充更新紀錄時，一併編輯中文版 [CHANGELOG.md](CHANGELOG.md) 與英文版 [CHANGELOG.en.md](CHANGELOG.en.md)，兩份的條目保持一致。若只改版號，略過下方暫存 CHANGELOG 的指令。

```powershell
git status -sb
git add -- BeanfunLogin/Properties/AssemblyInfo.cs
git add -- CHANGELOG.md CHANGELOG.en.md
git diff --staged
git commit -m "Bump version to 1.12.1"
git push origin master
```

## 正式發布

1. 在 GitHub 確認 `master` 最新提交是要發布的版本，且該次推送的建置已通過。
2. 開啟 [Actions → Build and release](https://github.com/robin840211/BeanfunLogin/actions/workflows/build.yml)。
3. 點選 **Run workflow**，選擇 `master`，再按 **Run workflow** 確認。
4. 等待 `build` 和 `publish` 都成功，再到 [Releases](https://github.com/robin840211/BeanfunLogin/releases) 核對版本與附件。

以 `1.12.1` 為例，工作流程會在本次執行的提交上建立 `Release-1.12.1`，發布標題為 `BeanfunLogin 1.12.1` 的 Release。更新說明取自兩份 CHANGELOG 中該版本（`### 1.12.1`）的條目，後面接 GitHub 自動產生的說明；CHANGELOG 沒有該版本時只有自動產生的部分。Release 附上：

- `BeanfunLogin.exe`：單檔執行檔
- `BeanfunLogin-v1.12.1.zip`：含單檔執行檔的壓縮包
- `BeanfunLogin.zip`：同一個壓縮包的固定檔名版本，供網站的下載按鈕使用
- `BeanfunLogin.msi`：Windows 安裝包

發布後，在本機同步並查看 Tag：

```powershell
git fetch origin --tags
git tag --list 'Release-*' --sort=-version:refname
```

## 網站

網站由 GitHub Pages 從 `master` 分支的根目錄發布，推送後自動重建，不需要另外操作。

- 首頁是 [index.html](index.html)，「使用說明」與「更新日誌」兩個分頁的內容直接取自 `README.md`、`README.en.md`、`CHANGELOG.md`、`CHANGELOG.en.md`。
- 只有夾在 `<!-- site:start -->` 與 `<!-- site:end -->` 兩個註解之間的段落會出現在網站上；調整這兩個註解的位置即可改變顯示範圍。
- 下載按鈕使用 `releases/latest/download/` 的固定網址，發布新版後自動指向新檔案。
- 首次啟用：到 GitHub 的 **Settings → Pages**，Source 選「Deploy from a branch」，分支 `master`、資料夾 `/ (root)`。

## 常見狀況

| 情況 | 處理方式 |
| --- | --- |
| 找不到 Run workflow | 確認工作流程已推送到預設分支、Actions 已啟用，且帳號有寫入權限。 |
| 手動執行後 `publish` 略過 | 確認執行時選的是 `master`，並檢查 `build` 結果。 |
| 顯示 Tag 已存在 | 先查看對應的 Release。若要發布另一版，更新版號、提交並推送後再執行。 |
| 建置或上傳失敗 | 在 Actions 開啟失敗的步驟查看訊息。若已進入發布階段，重試前先核對 Tag、Release 草稿與附件。 |

建置與發布以 GitHub Actions 為主。[AppVeyor 設定範本](https://github.com/robin840211/BeanfunLogin/blob/master/appveyor.yml.example) 僅留作備考，目前未啟用。
