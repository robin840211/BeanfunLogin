# BeanfunLogin

[繁體中文](README.md) | English

A Windows launcher that signs in to Beanfun, retrieves the one-time password (OTP) for a game account, and starts the game without a browser. It was first written for MapleStory (Taiwan) and also works with other games in the Beanfun game list.

[Download the latest release](https://github.com/robin840211/BeanfunLogin/releases/latest) · [Changelog](CHANGELOG.en.md)

<!-- site:start -->
The user interface is in Traditional Chinese. Option names below are followed by their on-screen labels.

## Requirements

- Windows 7 SP1, Windows 8.1, Windows 10, or later.
- [.NET Framework 4.7.2](https://dotnet.microsoft.com/download/dotnet-framework/net472) or later (included in Windows 10 version 1803 and later).

<!-- site:end -->

## Download and install

Pick one file from [Releases](https://github.com/robin840211/BeanfunLogin/releases/latest):

| File | Description |
| --- | --- |
| `BeanfunLogin.exe` | Single-file executable; run it from any folder |
| `BeanfunLogin.zip` | The same executable in a ZIP archive (also published with the version in its name) |
| `BeanfunLogin.msi` | Installer that adds Start Menu and desktop shortcuts |

On startup the program checks this repository's Releases and notifies you once about each new version.

<!-- site:start -->
## Usage

1. Start `BeanfunLogin.exe` and choose a login mode:
   - **Regular login (一般登入)**: enter your Beanfun account and password, then select **登入**.
   - **QRCode**: scan the QR code with the beanfun! app; press **重新載入** when the QR code has expired or failed to load. Click the QR code to copy the login link; opening it on a phone launches the beanfun! app directly.
2. After signing in, choose the game and the game account, then select **獲取密碼** (the button reads **啟動遊戲** until an account is selected). The program retrieves the OTP and starts the game according to your settings.
3. The retrieved password is copied to the clipboard automatically. Press `Shift`+`Insert` in the password field of the game's login screen to paste it.
4. To paste the game account, double-click it in the list to copy it. The clipboard holds one item at a time, so copy and paste the account and the password separately; click the password field in the program to copy the password again.

After a disconnect, or to switch accounts, return to the game's login screen, retrieve a new password in the program, and paste it. You do not need to restart the game.

While signed in, the program contacts Beanfun once a minute to keep the session from timing out.

If the game does not start, select **設定遊戲路徑** and choose the game executable (for example `MapleStory.exe`).

## Options

| Option | Effect |
| --- | --- |
| Remember account (記住帳號) | Fills in the Beanfun account on the next start |
| Remember account and password (記住帳密) | Also stores and fills in the password |
| Auto login (自動登入) | Signs in to the remembered account on startup |
| Auto select next time (下次自動選擇) | After login, selects the game account used last time and retrieves its password; nothing is selected after switching games or when that account is not in the list |
| Open the game automatically (自動開啟遊戲) | Starts the game executable after retrieving the password |
| Auto input (自動輸入) | If the MapleStory window is already open when the password is retrieved, pastes the account and password and signs in (MapleStory only) |

The **儲存** (save), **讀取** (load), and **刪除** (delete) buttons next to the account list manage several Beanfun accounts.

## Data and privacy

- The remembered password is stored in `UserState.dat` and the saved account list in `UserList.dat`. Both are kept in `%LOCALAPPDATA%\BeanfunLogin` and encrypted with the Windows Data Protection API (DPAPI), so only the same Windows user can decrypt them. Do not share these files.
- The remembered Beanfun account name (without the password), the game account for auto select, and the option settings are stored unencrypted in `%LOCALAPPDATA%\BeanfunLogin\settings.xml`. The file is kept when you update or move the program; if it is damaged, the program resets it to the defaults and tells you.
- Since 1.12.0 the program collects and sends no usage statistics. It connects only to Beanfun services and to the GitHub API for the update check.

## Troubleshooting

- **The program asks for .NET Framework.** Install [.NET Framework 4.7.2](https://dotnet.microsoft.com/download/dotnet-framework/net472) or later.
- **The game does not start, or asks to be run as administrator.** Set the game path again. If that fails, open the game executable's **Properties**, enable **Run this program as an administrator** on the **Compatibility** tab, and start the game manually.
- **After updating the launcher, the game no longer opens automatically.** Set the game path again and make sure **自動開啟遊戲** is enabled. You can also start the game yourself and paste the account and password on its login screen.
- **Nothing happens after a game patch.** Run the game executable once by hand so it can update itself.
- **The laptop has no separate `Insert` key.** On most laptops, `Shift`+`Fn`+`Delete` (the key shared with `Insert`) pastes.

Report other problems in [Issues](https://github.com/robin840211/BeanfunLogin/issues), and follow the template to include your system version and the steps to reproduce.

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

## Credits and license

This repository is a fork of [BeanfunLogin/BeanfunLogin](https://github.com/BeanfunLogin/BeanfunLogin). The original author is Kai Hao ([@kevin940726](https://github.com/kevin940726)), with [@xnum](https://github.com/xnum) as collaborator and many other contributors.

Released under the [MIT License](LICENSE.md).
