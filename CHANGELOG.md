# Changelog

Formal releases are listed newest first. Historical CI and testing tags are separated because their tag numbers do not form a single product-version sequence.

## Releases

### 1.12.0

- Restore OTP retrieval for games that use the legacy login flow while retaining support for newer launch tickets.
- Detect expired sessions and prompt users to sign in again instead of reporting `OTPNoLaunchSN`.
- Keep retrieved game passwords visible when copying fails, report clipboard errors, and stop automatic pasting after a failed copy.
- Check this fork's GitHub Releases for updates and display three-part version numbers.
- Require .NET Framework 4.7.2 or later. Keep the single-file Release executable by embedding Newtonsoft.Json instead of using ILMerge.
- Remove usage analytics, obsolete security card libraries, and ClickOnce settings.
- Build the optional WiX installer separately and use GitHub Actions for build checks and manual releases.

### 1.11.0.20

- Decode current GGM launch tickets locally using the substitution table and DES payload format.
- Capture service-start fields, including the optional dynamic field from the launch page.
- Request and decrypt game OTPs through `get_webstart_otp_v2` without requiring GGM.

### 1.11.0.19

- Capture the anti-forgery token from `Login/Index`.
- Poll `CheckLoginStatus` with an empty POST request and the required token header.
- Output each QR login polling response to the Visual Studio debug output.

### 1.11.0.18

- Generate and activate the current pSKey exchange token for QR login.
- Load QR images through `InitLogin` and complete login through `SendLogin`.
- Preserve the selectable legacy QR flow and update fallback URLs to HTTPS.
- Prevent legacy ILMerge debug-symbol processing from producing zero-RVA methods and startup `TypeLoadException` failures.
- Keep Debug builds unmerged and disable ILMerge debug-information processing for Release builds.
- Update ignored generated and local files.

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
- Points to the same source commit as the historical `1.9.12` build tag.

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

---

### Old Version Log

Version 1.9.7
- Support KartRider/elsword

Version 1.9.5
- UI/UX optimization
- minor bug fixes
- recover password

Version 1.9.4
- Fix delay

Version 1.9.3
- Support QRCode login

Version 1.9.2
- Fix issue

Version 1.9.1
- Add QR Code login
- Add GA
- Remove unsupported login method
- Fix some bugs and error handling issues.

Version 1.8.1
- fix bugs:
  - auto select out of bound exception
  - check game path before open game

- features
  - user can choose not to open game autoly
  - keep logged in 
  
Version 1.7.0 
- multiple account and password save/load

Version 1.6.5
- Dynamic load game list.
- Add User-Agent at any request.

Version 1.6.3 
- Vakten update.

Version 1.6.2
- Support GAMAOTP (Thanks to 小艾).
- Auto select after login.

Version 1.6.1 
- Support other games of Beanfun.

Versiom 1.6.0 
- Support PlaySafe PKI API.
- Now can auto-login (responsed to the latest update of MapleStory).

Version 1.5.6 
- Testing PlaySafe PKI API.
- Added version log to the checking dialog.

Version 1.5.5 
- Fixed cannot get OTP bug.
- Disable keeplogged temporary.

Version 1.5.4 
- Added exception messages(Help me debug).
- Added some if-else statement in backgroundworker.
- Temporary disable the keeplogged feature.

Version 1.5.3
- Fixed OTPUnknown bug.
- Fixed OTP and GAMAOTP login bug.
- Now can scroll the account list.
- Disable the get OTP button when getting.
- Added some error messages.
- Still working on keeplogged bug.

Version 1.5.2 
- Fixed version check bug.

Version 1.5.1 
- Add version checking.

Version 1.5 
- Rewrite the code.

Version 1.4.4 
- Fixed ping bug (unstable).
- Added tooltips.

Version 1.4.3
- Changed ping url and fixed keeplogged bug.
- Fixed .NET textbox full mode bug.
- Fixed session key bug.

Version 1.4.2
- Remove auto generate OTP with double click event on listview.
- Fixed long delay session key bug.

Version 1.4.1
- Fixed re-login bug.

Version 1.4
- Now can login with PlaySafe (2nd generation only).

Version 1.3.4
- Fix the latest change of beanfun webtoken (f**k you!).

Version 1.3.3
- Bug fixed for re-login.
- Add feature to keep logged in.

Version 1.3.2
- Now can login with OTP (untested).
- Now can login with OTP type:E(聰明鎖) (untested).
- Fix login UI responsed to login method.

Version 1.3.1
- Now can login with GAMAOTP (untested).

Version 1.3
- Now can login with keypasco(金鑰一哥).
- Add login backgroundworker.
- Bug fixed.

Version 1.2.1
- Bug fixed.

Version 1.2 
- Adjust UI and UX.
- Seperate code.
- Fix bugs.
- Now can automatically run the game.
- Add background worker thread.

Version 1.1
- Adjust UI and UX.
- Replace icon with a big fat pig head (oh yeah).
- Fix bugs.
- Adjust code arrangement and add comments.

Version 1.0
- First deployment.

==============================
