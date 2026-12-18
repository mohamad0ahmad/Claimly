# Claimly

[العربية](docs/README.ar.md) · [Contributing](CONTRIBUTING.md) · [License](LICENSE)

Claimly is a Windows desktop app for finding limited-time free games on Epic Games Store and Steam. Select an offer, pick a saved account and open the store in its dedicated browser profile. You review the price and finish claiming the game yourself.

![Claimly Home with sample offers and separate Epic and Steam accounts](docs/home.png)

*The screenshot uses fictional offers and test accounts.*

## Download for Windows x64

Download [Claimly v0.1.0-beta for Windows x64](https://github.com/mohamad0ahmad/Claimly/releases/download/v0.1.0-beta/Claimly-v0.1.0-beta-win-x64.zip). Install the [x64 .NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0/runtime), extract the entire ZIP and open `Claimly.exe`. Keep the accompanying DLL and JSON files together. See the [release notes](https://github.com/mohamad0ahmad/Claimly/releases/tag/v0.1.0-beta) for known limitations.

## Build and run

Use Windows x64, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and at least one of Brave, Edge, Chrome or Firefox. Open PowerShell in the repository root.

```powershell
.\build.ps1
.\artifacts\app\Claimly.exe
```

The script publishes a Release build, then briefly opens test windows using temporary data. Close any running copy from the output folder before rebuilding. To run a prebuilt copy, keep the files in `artifacts/app` together and install the .NET 10 Desktop Runtime on the destination PC.

## First run

1. In **Settings**, choose the default browser for new accounts.
2. On **Home**, choose **+ Add** under a store. Enter a nickname and sign in on the store website. Repeat for each account.
3. Select an offer and press **Claim** by the account you want. **Search** opens Steam search when Claimly cannot match the title. **Store** opens the storefront.
4. Verify the account, edition, regional availability and final price. Confirm the offer in the store. Opening a page does not record a successful claim.

**Open All Accounts** asks for confirmation and opens the selected store for every account in that store across all groups. To open a specific product, paste its direct store link under **Accounts**.

## Offer availability

Claimly checks [Epic](https://store.epicgames.com/en-US/free-games), [Steam](https://store.steampowered.com/) and [GamerPower](https://www.gamerpower.com/) on startup and every five minutes while open. **Refresh** also rescans profile folders.

- **Saved** indicates a local cache loaded at startup, up to 24 hours old. **Offline** means a refresh failed. Hover over it for details.
- When one Steam source fails, the header identifies it. Partial results can miss games. The previous list can remain visible if the other source returns no games.
- Steam results depend on store markup and title matching. Trials or region-specific offers may slip through. A countdown with `~` is an estimate based on GamerPower data.

## Local data and privacy

Claimly stores account labels, optional email addresses, avatars and paths under `%LOCALAPPDATA%\ClaimlyLocal`. Browser profiles can contain active sessions. Keep them private. Claimly requests public offers and images from external providers. Sign-in takes place in your browser.

- **Export backup** writes plain JSON containing metadata and paths. Sessions and passwords stay with the browser. Only import your own trusted backups.
- Changing storage location applies to new profiles. Existing profiles keep their paths. Switching browsers can require another sign-in.
- When available, Claimly reads legacy `accounts.xml` labels and checks `ClaimlyV2` for older profiles. Use **Assign & rename** for an unidentified folder after verifying the original browser.
- **Remove only** keeps folders on disk. Deleting managed folders can erase sign-in data for all browsers on the selected account.

See [security and reporting](SECURITY.md) and the [developer guide](CONTRIBUTING.md). This independent project has no affiliation with Epic Games, Valve or GamerPower.

## License

Claimly is licensed under the [GNU General Public License, version 3 only](LICENSE) (`GPL-3.0-only`).
