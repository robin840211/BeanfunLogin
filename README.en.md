# BeanfunLogin

[繁體中文](README.md) | English

Unofficial Beanfun game login tool for Windows. It signs in to Beanfun, retrieves the one-time password (OTP) for the selected game account, and can start the game.

[Website](https://robin840211.github.io/BeanfunLogin/#en) · [Download the latest release](https://github.com/robin840211/BeanfunLogin/releases/latest) · [Changelog](CHANGELOG.en.md)

<!-- site:start -->
The user interface is in Traditional Chinese. On-screen labels are shown in bold as they appear in the program.

## Current status

- Use **QRCode** login; it needs the beanfun! app on a phone.
- **Regular login (一般登入)**, account plus password, goes through the current official login page and still needs more real-world use to confirm. It cannot be used for accounts that have gamapass enabled or that need OTP or advanced verification; use QRCode for those.
- First written for MapleStory (Taiwan). Passwords can also be retrieved for other games in the Beanfun game list; auto input (**自動輸入**) supports MapleStory only.

## Requirements

- Windows 7 SP1, Windows 8.1, Windows 10, or later.
- [.NET Framework 4.7.2](https://dotnet.microsoft.com/download/dotnet-framework/net472) or later (included in Windows 10 version 1803 and later).

<!-- site:end -->

## Download

Pick one file from [Releases](https://github.com/robin840211/BeanfunLogin/releases/latest):

| File | Description |
| --- | --- |
| `BeanfunLogin.exe` | Single-file executable; run it from any folder |
| `BeanfunLogin.zip` | The same executable in a ZIP archive (also published with the version in its name) |
| `BeanfunLogin.msi` | Installer that adds Start Menu and desktop shortcuts |

On startup the program checks this repository's Releases and notifies you once about each new version. To update, replace the old file with the new one; settings are kept.

<!-- site:start -->
## Usage

### Signing in

- **QRCode**: choose QRCode as the login method, scan the QR code with the beanfun! app, and approve on the phone.
  - Click the QR code to copy the login link (deep link). Opening that link on the phone launches the beanfun! app directly, without scanning.
  - An expired QR code is refreshed automatically. Press **重新載入** (reload) when it fails to load or is no longer valid.
- **Regular login (一般登入)**: enter your Beanfun account and password, then select **登入**.

### Retrieving the password

1. After signing in, choose the game and the game account, then select **獲取密碼** (the button reads **啟動遊戲** until an account is selected).
2. The password is copied to the clipboard. Press `Shift`+`Insert` in the password field of the game's login screen to paste it.
3. To get the game account, double-click it in the list to copy it. The clipboard holds one item at a time, so copy and paste the account and the password separately; click the password field in the program to copy the password again.

- After a disconnect, or to switch accounts, return to the game's login screen, retrieve a new password in the program, and paste it. You do not need to restart the game.
- If the game does not start, select **設定遊戲路徑** and choose the game executable (for example `MapleStory.exe`).
- While signed in, the program contacts Beanfun once a minute to keep the session alive. It stops after several failures in a row and resumes at the next password retrieval.

## Options

| Option | Effect |
| --- | --- |
| Remember account (記住帳號) | Fills in the Beanfun account on the next start (regular login) |
| Remember account and password (記住帳密) | Also stores and fills in the password (regular login) |
| Auto login (自動登入) | Signs in to the remembered account on startup (regular login) |
| Auto select next time (下次自動選擇) | After login, selects the game account used last time and retrieves its password; nothing is selected after switching games or when that account is not in the list |
| Open the game automatically (自動開啟遊戲) | Starts the game executable after retrieving the password |
| Auto input (自動輸入) | If the MapleStory window is already open when the password is retrieved, pastes the account and password and signs in (MapleStory only) |

The **儲存** (save), **讀取** (load), and **刪除** (delete) buttons next to the account list manage several Beanfun accounts (regular login).

## Where data is stored

The program creates no files next to the executable. Everything is kept in `%LOCALAPPDATA%\BeanfunLogin`:

| File | Contents |
| --- | --- |
| `settings.xml` | Options, the remembered Beanfun account name (no password), the game account for auto select, game paths; not encrypted |
| `UserState.dat` | The remembered password |
| `UserList.dat` | The accounts kept with **儲存** |

- The two `.dat` files are encrypted with the Windows Data Protection API (DPAPI), so only the same Windows user can decrypt them. Do not share them.
- The data is kept when you update or move the program. A damaged `settings.xml` is reset to the defaults and the program tells you.
- Several copies of the program run by the same Windows user share this data.
- To remove all data, close the program and delete that folder.
- The program connects only to Beanfun (Gamania) services and to the GitHub API for the update check. Since 1.12.0 it collects and sends no usage statistics.

## Troubleshooting

- **"連線過於頻繁被阻擋" (blocked for too many requests).** Beanfun temporarily blocks an IP address that connects too often in a short time. Wait a few minutes, then press **重新載入** or sign in again.
- **The QR code fails to load or is no longer valid.** Press **重新載入**. If it keeps failing, check in a browser whether the official Beanfun site lets you sign in.
- **Regular login fails.** Follow the message shown. When it says to use QRCode, or the cause is unclear, use QRCode login instead.
- **The program asks for .NET Framework.** Install [.NET Framework 4.7.2](https://dotnet.microsoft.com/download/dotnet-framework/net472) or later.
- **The game does not start, or asks to be run as administrator.** Set the game path again. If that fails, open the game executable's **Properties**, enable **Run this program as an administrator** on the **Compatibility** tab, start the game manually, and paste the account and password on its login screen.
- **Nothing happens after a game patch.** Run the game executable once by hand so it can update itself.
- **The laptop has no separate `Insert` key.** On most laptops, `Shift`+`Fn`+`Delete` (the key shared with `Insert`) pastes.

Report other problems in [Issues](https://github.com/robin840211/BeanfunLogin/issues), and follow the template to include your system version and the steps to reproduce.

## Credits

This repository is a fork of [BeanfunLogin/BeanfunLogin](https://github.com/BeanfunLogin/BeanfunLogin), now maintained by [@robin840211](https://github.com/robin840211) with the aim of keeping it usable as Beanfun changes.

The original project:

- **Kai Hao ([@kevin940726](https://github.com/kevin940726))**: the original author, who created this project.
- **[@xnum](https://github.com/xnum)**: collaborator, who maintained it for years and added features such as managing several accounts.
- Everyone who contributed to the original project.

Work consulted while maintaining this fork (not part of this repository's commit history, so listed here):

- **[@dkalke](https://github.com/dkalke)**: provided fixed builds while Beanfun was changing its login.
- **[@justmatthew00](https://github.com/justmatthew00)**: fixes for Mabinogi and other games, which the related fixes here drew on.
- **[pungin/Beanfun](https://github.com/pungin/Beanfun)**: the QR login link follows the approach of this project.

Released under the [MIT License](https://github.com/robin840211/BeanfunLogin/blob/master/LICENSE.md).

<!-- site:end -->

## Development

1. Install the Visual Studio ".NET desktop development" workload and the .NET Framework 4.7.2 targeting pack.
2. Open `BeanfunLogin.sln`, right-click the solution, and restore NuGet packages.
3. Select `Debug | Any CPU`, set a breakpoint on `Run();` in `Program.cs`, and press F5. The program runs as x86; symbols and DLLs are in `BeanfunLogin\bin\Debug`.
4. To edit the main window, select `Form1.cs` in Solution Explorer and press Shift+F7.
5. For a release build, select `Release | Any CPU`, build the solution, and take the single file `BeanfunLogin\bin\Release\BeanfunLogin.exe`.

The optional MSI installer needs a Release build first. Then, from a Developer Command Prompt in the solution folder, with WiX Toolset 3.14 installed:

```bat
msbuild WiX\WiXInstaller.wixproj /p:Configuration=Release /p:Platform=x86 /p:DefineSolutionProperties=false /p:BuildProjectReferences=false
```

## Releasing

GitHub Actions builds Debug, Release, and the MSI on every branch push. A release is published by running the workflow manually on `master`, which creates the tag and the GitHub Release. See the [push and release guide](RELEASING.md) (Traditional Chinese).
