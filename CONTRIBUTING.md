# Contributing to Claimly

Start from the [build instructions](README.md#build-and-run). Run `./build.ps1` before submitting a change. The Windows workflow uses the same command on pushes and pull requests.

## Source map

| Path | Responsibility |
| --- | --- |
| `src/Claimly/Program.cs` | Startup, single-instance guard, test and audit modes |
| `src/Claimly/Accounts/` | Profile discovery, storage, migration, URL checks and browser arguments |
| `src/Claimly/Offers/` | Public feeds, parsing, matching and merging |
| `src/Claimly/UI/` | WPF windows, dialogs, offer cache and refresh |
| `tests/SmokeTests.cs` | Offline checks compiled into the app for the `--test` entry point |

## Checking changes

The smoke tests use a temporary profile tree and synthetic offers. They check browser arguments without launching the browsers. They exercise WPF and write screenshots under `artifacts/tests`. Settings screenshots can include local paths. Review any image before sharing.

For feed changes, add a small synthetic example covering the expected result and exclusions. Manually compare the displayed offers with the relevant store in your region. Check the empty, offline and partial-source states separately.

For account changes, use disposable profiles. Verify that switching between two profiles and restarting preserves the expected paths. Test removal with temporary data only. Never attach personal settings or sessions.

To inspect profile counts in a disposable data directory after building, run the following from the repository root.

```powershell
dotnet .\artifacts\app\Claimly.dll --audit "$PWD\artifacts\sample\ClaimlyLocal"
```

Keep pull requests focused. Describe the issue, how you tested it, and any changes to storage or migration. For an executable release, include the license and make the exact corresponding source available with the release.
