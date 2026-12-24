# Changelog

[繁體中文](CHANGELOG.md) | English

<!-- site:start -->

Formal releases are listed newest first. Historical CI and testing tags are separated because their tag numbers do not form a single product-version sequence.

## Unreleased

- Connect to the hosts Beanfun uses now: `tw.games.gamania.com`, `login.games.gamania.com` and `auth.games.gamania.com`.
- Move regular login (account plus password) to the current official login page; the old login form has been shut down. Accounts with gamapass enabled, or needing OTP or advanced verification, are told to use QRCode.

## Releases

### 1.13.0

- Remember the game and the game account for "auto select next time" instead of the list position, so another account is no longer selected after switching games, signing in with a different Beanfun account, or a change in the list order.
- Remove the hidden "keep logged in" option; the program always contacts Beanfun once a minute while signed in, which matches the previous default.
- Retry keep-alive requests in the background after a failure, stop quietly after 5 consecutive failures, and resume after the next password retrieval; a failed password retrieval no longer stops them.
- Store settings at a fixed location, `%LOCALAPPDATA%\BeanfunLogin\settings.xml`, so they are kept after an update or after moving the program; the first run takes over the earlier settings.
- Reset a damaged settings file to the defaults and notify the user, instead of failing to start.
- Keep the remembered password and the saved account list (`UserState.dat`, `UserList.dat`) in `%LOCALAPPDATA%\BeanfunLogin` instead of next to the program; the first run moves an earlier file that can still be decrypted.
- Show a message and continue when a credential file cannot be written, instead of interrupting the login.
- Leave the saved credentials untouched while the settings file is temporarily unreadable.
- Show a dedicated message when Beanfun has temporarily locked the IP address after too many requests, instead of another error or closing the program.
- Hide the "use new QRCode image" option and always use the new image; add a reload button for the QR code.
- Copy the login link by clicking the QR code; opening the link on a phone launches the beanfun! app directly.
- Show a message when the QR code cannot be loaded or is no longer valid, instead of an empty area or the previous QR code.
- Show a message for an unexpected error at startup instead of ending without a window.
- Start keep-alive only after a successful login and stop it on logout or when returning to the login screen; a failed logout request no longer affects closing the program or returning to the login screen.
- Fix auto login always loading the MapleStory account list instead of the list for the game selected last time.
- Fix an error window when returning to the login screen while a password is being retrieved; going back is disabled until it finishes.
- Fix the game list staying disabled and still showing the previous game's accounts when switching game fails.
- Add a project site built from the readme and the changelog; each release also includes a fixed-name `BeanfunLogin.zip`.

### 1.12.0

- Fix OTP retrieval for games that still use the older login flow; games using the newer launch tickets keep working.
- Ask the user to sign in again when the session has expired, instead of showing `OTPNoLaunchSN`.
- Keep the retrieved password on screen when copying to the clipboard fails, show the clipboard error, and skip auto input after a failed copy.
- Point the update check to this repository's releases.
- Switch to three-part version numbers (`1.12.0` instead of `1.11.0.20`).
- Require .NET Framework 4.7.2 or later.
- Remove usage analytics, the unused security card libraries, and the ClickOnce settings.
- Embed Newtonsoft.Json in the Release executable instead of merging it with ILMerge; the Release build is still a single file.
- Build the WiX installer as a separate step.
- Build with GitHub Actions on every branch push and publish releases by running the workflow manually.

### 1.11.0.20

- Retrieve game OTPs through `get_webstart_otp_v2`, the flow the GGM launcher uses, so GGM does not need to be installed.
- Decode GGM launch tickets inside the program.
- Send the service-start fields that the launch page provides, including the optional dynamic field.

### 1.11.0.19

- Fix status polling in the newer QR login flow: read the anti-forgery token from `Login/Index` and send it with the `CheckLoginStatus` requests.
- Write the token capture result to the debug output.

### 1.11.0.18

- Update QR login to Beanfun's current flow: load the QR image through `InitLogin` and finish the login through `SendLogin`.
- Keep the older QR flow selectable.
- Change the remaining HTTP URLs in the built-in game list to HTTPS.
- Fix a `TypeLoadException` at startup caused by ILMerge processing debug symbols; Debug builds are no longer merged.
- Update `.gitignore` for generated and local files.

### 1.11.0.17

- Use HTTPS for the game OTP endpoint.
- Use HTTPS when retrieving the Beanfun game list.

### 1.11.0.14

- Parse the updated game list as a JSON array and refresh the fallback game data.
- Correct the case-sensitive `ServiceCode` key used by debug output.

### 1.11.0.12

- Update the MapleStory auto-login server address from the retired Gamania host to the Beanfun host.

### 1.11.0.9

- Remove the retired PlaySafe and KeyPasco login methods.
- Retrieve game accounts through the game server account-list endpoint to support Counter-Strike Online.

### 1.11.0.6

- Update session ping requests from HTTP to HTTPS.
- Remove the retired BotDetect CAPTCHA fields from account-password login.

### 1.11.0.1

- Parse QR login encryption data from JSON instead of a fragile regular expression.
- Extend ignore rules for generated build and user files.

### 1.10.0.6

- Allow users to choose between the legacy and newer QR code formats.
- Store the selected game by service code and region instead of menu position.
- Require TLS 1.2 from application startup to prevent `LoginNoViewstate` failures.
- Standardize updated source comments in English.

### 1.10.0.2

- Parse QR login status as JSON instead of relying on response-text matching.
- Support the revised multifunction QR code format and status endpoint.
- Clear Beanfun login sessions and tokens when logging out or closing the application.

### 1.9.8.10

- Prevent invalid saved game indexes from breaking game selection.
- Provide fallback game data when the remote game list cannot be parsed.

### 1.9.8.7

- Publish the generated MSI installer as an automated release artifact.
- Built from the same commit as the `1.9.12` tag below.

## Historical CI And Testing Tags

### 1.9.12

- Add the MSI installer to AppVeyor build artifacts.
- Points to the same commit and file tree as release `1.9.8.7`.

### 1.9.11

- Add a WiX installer with .NET Framework and Windows version checks, Start Menu integration, and a desktop shortcut.

### 1.9.9

- Contains no file changes from the lightweight `1.9.8` tag; both commits have the same parent, message, and file tree.
- Continues the main history through a separately created commit object.

### 1.9.8

- Fix QR code value retrieval for the updated Beanfun QR data endpoint.
- Improve the login UI and expose game-path and back-to-login actions directly.
- Add ILMerge packaging and AppVeyor CI/CD configuration.
- Improve update checks by comparing structured version values.
- Includes a separate annotated `v1.9.8` testing tag on a parallel branch without the final AppVeyor and version-comparison changes.

## Older Versions

### 1.9.7

- Support KartRider/elsword

### 1.9.5

- UI/UX optimization
- minor bug fixes
- recover password

### 1.9.4

- Fix delay

### 1.9.3

- Support QRCode login

### 1.9.2

- Fix issue

### 1.9.1

- Add QR Code login
- Add GA
- Remove unsupported login method
- Fix some bugs and error handling issues.

### 1.8.1

- fix bugs:
  - auto select out of bound exception
  - check game path before open game

- features
  - user can choose not to open game autoly
  - keep logged in

### 1.7.0

- multiple account and password save/load

### 1.6.5

- Dynamic load game list.
- Add User-Agent at any request.

### 1.6.3

- Vakten update.

### 1.6.2

- Support GAMAOTP (Thanks to 小艾).
- Auto select after login.

### 1.6.1

- Support other games of Beanfun.

### 1.6.0

- Support PlaySafe PKI API.
- Now can auto-login (responsed to the latest update of MapleStory).

### 1.5.6

- Testing PlaySafe PKI API.
- Added version log to the checking dialog.

### 1.5.5

- Fixed cannot get OTP bug.
- Disable keeplogged temporary.

### 1.5.4

- Added exception messages(Help me debug).
- Added some if-else statement in backgroundworker.
- Temporary disable the keeplogged feature.

### 1.5.3

- Fixed OTPUnknown bug.
- Fixed OTP and GAMAOTP login bug.
- Now can scroll the account list.
- Disable the get OTP button when getting.
- Added some error messages.
- Still working on keeplogged bug.

### 1.5.2

- Fixed version check bug.

### 1.5.1

- Add version checking.

### 1.5

- Rewrite the code.

### 1.4.4

- Fixed ping bug (unstable).
- Added tooltips.

### 1.4.3

- Changed ping url and fixed keeplogged bug.
- Fixed .NET textbox full mode bug.
- Fixed session key bug.

### 1.4.2

- Remove auto generate OTP with double click event on listview.
- Fixed long delay session key bug.

### 1.4.1

- Fixed re-login bug.

### 1.4

- Now can login with PlaySafe (2nd generation only).

### 1.3.4

- Fix the latest change of beanfun webtoken (f**k you!).

### 1.3.3

- Bug fixed for re-login.
- Add feature to keep logged in.

### 1.3.2

- Now can login with OTP (untested).
- Now can login with OTP type:E(聰明鎖) (untested).
- Fix login UI responsed to login method.

### 1.3.1

- Now can login with GAMAOTP (untested).

### 1.3

- Now can login with keypasco(金鑰一哥).
- Add login backgroundworker.
- Bug fixed.

### 1.2.1

- Bug fixed.

### 1.2

- Adjust UI and UX.
- Seperate code.
- Fix bugs.
- Now can automatically run the game.
- Add background worker thread.

### 1.1

- Adjust UI and UX.
- Replace icon with a big fat pig head (oh yeah).
- Fix bugs.
- Adjust code arrangement and add comments.

### 1.0

- First deployment.

<!-- site:end -->
