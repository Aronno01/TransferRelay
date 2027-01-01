# Building and testing TransferRelay

[Back to TransferRelay](../README.md) · [Verification report](VERIFICATION.md)

## Build and test

With .NET SDK 10 (tested SDK 10.0.405), run dotnet run --project Tests. From a clean Linux checkout with zip, unzip and sha256sum run bash release.sh. Outputs are in dist/1.1.1/. Windows users can use the publish command from the workflow. Use a clean output directory for each release. Desktop uses Avalonia and QRCoder. Core owns storage, Server owns Kestrel and embedded web assets. Tests is a console harness.

For a headless screenshot run dotnet run --project Desktop -p:Preview=true (changes restore graph, restore release before committing). For browser integration run dotnet build Tests then python Tests/browser.py with Python 3.11+, Playwright, /usr/bin/chromium and an isolated private IPv4 adapter. This binds TCP 18787 temporarily. The script measures resume elapsed time including hashing. Run python Tests/benchmark.py after a Release build to collect CPU and peak RSS. Real Wi-Fi benchmarks are still required.

### Large HTTP integration test

On Linux with a sparse-capable filesystem, use dotnet run --project Tests -c Release -- --large on an isolated private network. This opens port 18789 temporarily. It sends 12,801 full 4 MiB zero-filled chunks and a distinct 24-byte trailer using HTTP. The receiver verifies every digest, records every acknowledgement and rereads the full logical file for verification. Ensure sufficient storage for 51 GiB if sparse files are unavailable. The test uses a temporary directory and removes its own data on completion.

## Manual release gate

On clean Windows x64 without .NET, verify checksums, launch and check taskbar, focus, Narrator and folder dialog. Test 900×640 at 100/125/150/200%, long paths, Bengali and emoji. Rapidly alternate tabs, toggle advanced settings and reduced motion. Record frame times at 60 and 120 Hz while sending. On Safari and Android Chrome try QR, link, portrait and landscape, multiple files, removal and screen lock. Disable Wi-Fi during a large synthetic upload, stop and restart, reject the old link, reselect, compare Get-FileHash and verify collision naming. Test full and disconnected drives, permission denial, links, concurrent senders and large ordinary files over 50 GiB before relying on them.


## Runtime notes

- The portable Windows executable includes .NET. Native libraries unpack under the current user's temporary directory. Preferences are saved under `%LOCALAPPDATA%\TransferRelay`. Extract upgrades into a fresh folder.
- Advanced network settings allow a manual private IPv4 address and port. The override takes precedence after adapter changes. For a narrower Windows Firewall rule, restrict inbound TCP to the app, configured port, private profile and local subnet.
- The sender needs precise browser byte offsets and reads an original before requesting a transfer. Closing the tab loses the pending selection. A retained receipt can prevent repeat uploads, but a file sent again after its receipt expires may create another copy. After 99 numbered alternatives, the receiver chooses a short random suffix.
- The desktop shows **Waiting for phone** after 12 seconds without a confirmed chunk. Slow links can also trigger this state. Check the phone for errors. Records appear after starting the receiver. **Verified on receipt** describes the previous successful transfer. The PC does not rehash all historical files at startup or automatically clean orphaned recovery files.
- The release targets Windows x64. There is no ARM64 package or installer.

## Bidirectional checks for 1.1

Run these from the repository root on an isolated Linux test machine with a private IPv4 address, Playwright and Chromium. Use a sparse-capable temporary filesystem. Run the Windows publish last to restore the release lockfile graph.

```sh
dotnet run --project Desktop -p:Preview=true -- --smoke
dotnet build Tests
python Tests/browser.py
python Tests/downloads.py
bash release.sh
```

The smoke test uses port 18790 and isolated preferences under dist/preview. Browser tests use 18787 and 18788. The download test reads just the last four bytes of a sparse file spanning more than 51 GiB.

Before publishing, extract the ZIP on clean Windows x64. Confirm the app reports 1.1.1, then run the existing manual checks above. Use **Send to phone** with an empty file, a video and a Unicode filename. Check the list after changing the selection. Scan in iOS Safari and Android Chrome. Confirm only selected files appear, save each file, compare sizes and SHA-256 with the originals, then interrupt a download and check the browser's retry behavior. Stop while downloading and confirm the old link fails after restarting. Verify the source files can be edited after stopping. Switch back to Receive and upload from each phone.

## Repository checks

- Windows CI builds the standalone application with locked dependencies, runs the console suite and checks that the main window opens.
- Linux CI runs both browser suites with Playwright and the runner’s Chrome installation. To use another local Chromium executable, set `CHROMIUM_PATH` to its absolute path.
- The published download check compares the README button, quick-start and checksum links with GitHub’s latest stable release. It downloads the Windows archive and checksum file, checks the hash and inspects the ZIP without running it. To check a downloaded pair locally, run `python scripts/check_release.py dist/1.1.1 v1.1.1` from the repository root with Python 3.11 or newer. Update both arguments when checking a newer release.
- Before publishing a new version, update the README links and version references together. Build the portable archive from a clean checkout so the bundled documentation includes the current screenshots and security policy. After publication, check the **Verify published download** workflow. It also runs weekly.
