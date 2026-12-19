# BeanfunLogin

New Beanfun MapleStory OTP login.

[下載最新版本](https://github.com/robin840211/BeanfunLogin/releases/latest)


========================

Login to Beanfun and MapleStory without browsers, using 3DES to encrypt the storing password. Use DES to decrypt and get the OTP.

========================

### Visual Studio 開發

1. 安裝 Visual Studio 的「.NET 桌面開發」工作負載與 .NET Framework 4.7.2 目標套件。
2. 開啟 `BeanfunLogin.sln`，在方案上按右鍵選「還原 NuGet 套件」。
3. 選擇 `Debug | Any CPU`，在 `Program.cs` 的 `Run();` 設中斷點，按 F5。主程式以 x86 執行，偵錯符號和 DLL 放在 `BeanfunLogin\bin\Debug`。
4. 修改主畫面時，在方案總管選取 `Form1.cs`，按 Shift+F7 開啟設計工具。
5. 發行時選擇 `Release | Any CPU`，執行「建置方案」，取用 `BeanfunLogin\bin\Release\BeanfunLogin.exe` 單檔。

選用的 MSI 安裝包需先建置 Release，再從 Developer Command Prompt 於方案目錄使用 WiX Toolset 3.14 執行：

```bat
msbuild WiX\WiXInstaller.wixproj /p:Configuration=Release /p:Platform=x86 /p:DefineSolutionProperties=false /p:BuildProjectReferences=false
```

### GitHub Actions 發布

[推送與發布手冊](RELEASING.md)

1. 在 `BeanfunLogin/Properties/AssemblyInfo.cs` 設定三段式 `AssemblyVersion`，例如 `1.12.0`。
2. 推送分支後，GitHub Actions 會自動驗證 Debug、Release 與 MSI 建置。
3. 確認要發布的提交已在 `master`，到 GitHub 的 **Actions → Build and release → Run workflow**，選擇 `master` 執行。
4. 建置通過後，工作流程會為該次提交建立 Tag（例如 `Release-1.12.0`）與 GitHub Release，附上 EXE、ZIP 和 MSI。若 Tag 已存在，發布會停止。

### Collaborators
- [@xnum](https://github.com/xnum)

---

### Version Log

See [CHANGELOG.md](CHANGELOG.md) for the complete version history.

==============================
### TODO

- Add tooltip.

==============================
### License

This project use a [MIT license](LICENSE.md).
