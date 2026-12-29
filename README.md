# TransferRelay 1.0.1

**Scan. Send. Resume.**

Transfer original file bytes from your phone's browser to a Windows PC over a trusted local network. Scan the QR code, select files and keep the page open. The PC verifies each file with SHA-256 before the next one starts. No account, cloud service or phone app is required.

[Download for Windows x64](https://github.com/Aronno01/TransferRelay/releases/download/v1.0.1/TransferRelay-1.0.1-win-x64.zip) · [Release and checksums](https://github.com/Aronno01/TransferRelay/releases/tag/v1.0.1) · [Test results](VERIFICATION.md)

> Use only on trusted networks. HTTP traffic is unencrypted. The executable is unsigned.

## Getting started

Right-click the ZIP, select **Extract All** and choose a new folder. Double-click **TransferRelay.exe**. If Windows hides extensions, look for **TransferRelay** with type **Application**. The only other item is the Documentation folder.

The portable app includes .NET. At launch the runtime unpacks native libraries into the current user’s temporary directory. No installation is needed. Verify the ZIP checksum and keep Windows security protections enabled. When upgrading, extract into an empty folder so older DLLs stay out of view.

1. Choose a local receiving folder. In Settings choose the PC address on your phone's Wi-Fi. Use Advanced for a manual address or port. Save. Preferences live under LocalAppData/TransferRelay.
2. Confirm a trusted network and start receiving. If prompted by Windows Defender Firewall, allow only Private networks. For tighter access restrict inbound TCP to this executable, selected port and local subnet in Advanced Firewall. Avoid public or isolated guest Wi-Fi.
3. Scan the code. Choose files and tap Send. Keep the browser awake through preparation, upload and verification. A full local read before upload is expected. For originals use Files. Photos can convert media.
4. If disconnected, retry or rescan and reselect the same original. Stop receiving to revoke access. Stop before removing a record. Clearing a receipt leaves the final file in place and allows another copy.

Select any number of files your device can provide. Browse the selection eight at a time and remove unwanted files before starting. TransferRelay prepares, sends and verifies one file at a time in selection order. If one fails, the queue pauses there. Retry to continue. Keep the tab open. Closing it loses the pending selection, but the PC retains partial transfers. After verification, tap Send more files to begin another batch. The oldest completed receipts expire as new transfers need room. The PC keeps the actual files. Sending an original again after its receipt expires will create a new copy.

There is no fixed TransferRelay file-size or selection-count ceiling. Windows needs enough free space for the remaining bytes plus a 1 MiB safety margin. FAT32 can store at most 4 GiB minus one byte per file. Choose a local NTFS or exFAT destination for large videos. Filesystem, quota, memory and browser picker limits still apply. The sender needs exact browser byte offsets and reads each original once to identify it before uploading. Storage is checked after identification so resumed transfers only need room for the missing bytes.

The receiver retains up to 100 recent records, separate from the phone queue. If every slot holds an unfinished or unresolved transfer, finish one or explicitly clear it before sending new files. The same name, size and digest reuse a retained receipt. If the base name and its first 99 numbered alternatives are occupied, the receiver uses a short random suffix. When reselecting after a long batch, pick the unfinished files to avoid extra copies of older files.

If a checksum fails, stop receiving, confirm Discard partial on the affected row, start again and scan the new code. Pick the same original. For a changed final file, clear its receipt instead. Neither action deletes the final file. If a recovery record cannot be read, use another folder and preserve the original folder for repair.

Read PROTOCOL.md before use. HTTP is unencrypted. Use an exclusive folder outside cloud sync. No internet is needed at runtime.

## Build and test

With .NET SDK 10 (tested SDK 10.0.100), run dotnet run --project Tests. From a clean Linux checkout with zip, unzip and sha256sum run bash release.sh. Outputs are in dist/1.0.1/. Windows users can use the publish command from the workflow. Use a clean output directory for each release. Desktop uses Avalonia and QRCoder. Core owns storage, Server owns Kestrel and embedded web assets. Tests is a console harness.

For a headless screenshot run dotnet run --project Desktop -p:Preview=true (changes restore graph, restore release before committing). For browser integration run dotnet build Tests then python Tests/browser.py with Python 3.11+, Playwright, /usr/bin/chromium and an isolated private IPv4 adapter. This binds TCP 18787 temporarily. The script measures resume elapsed time including hashing. Run python Tests/benchmark.py after a Release build to collect CPU and peak RSS. Real Wi-Fi benchmarks are still required.

### Large HTTP integration test

On Linux with a sparse-capable filesystem, use dotnet run --project Tests -c Release -- --large on an isolated private network. This opens port 18789 temporarily. It sends 12,801 full 4 MiB zero-filled chunks and a distinct 24-byte trailer using HTTP. The receiver verifies every digest, records every acknowledgement and rereads the full logical file for verification. Ensure sufficient storage for 51 GiB if sparse files are unavailable. The test uses a temporary directory and removes its own data on completion.

## Manual release gate

On clean Windows x64 without .NET, verify checksums, launch and check taskbar, focus, Narrator and folder dialog. Test 900×640 at 100/125/150/200%, long paths, Bengali and emoji. Rapidly alternate tabs, toggle advanced settings and reduced motion. Record frame times at 60 and 120 Hz while sending. On Safari and Android Chrome try QR, link, portrait and landscape, multiple files, removal and screen lock. Disable Wi-Fi during a large synthetic upload, stop and restart, reject the old link, reselect, compare Get-FileHash and verify collision naming. Test full and disconnected drives, permission denial, links, concurrent senders and large ordinary files over 50 GiB before relying on them.

## Limitations

No native Windows, physical phone, high refresh rate or maximum-size certification. Verified on receipt describes the last successful transfer. The PC does not rehash every historical file on startup. One operation at a time. After 12 seconds without a confirmed chunk, the desktop shows Waiting for phone. Slow links can also trigger this indicator. Some errors only appear on the phone. Records appear after starting. After an adapter change, verify the selected IP before starting again. A manual override takes precedence. The app does not clean orphaned recovery files. Rehashing after reselection can take time. The sender uses browser timeouts. No ARM64 package or installer.
