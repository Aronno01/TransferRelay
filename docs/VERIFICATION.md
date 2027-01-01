# TransferRelay 1.1.1 verification

Tested in a Linux cloud environment with .NET SDK 10.0.405 and Chromium. Tests used synthetic files on the same host. The Windows x64 executable is cross-built with runtime 10.0.16. These checks do not establish physical Wi-Fi performance.

| Check | Observed result |
| --- | --- |
| Core regression suite | Passed empty through 128 MiB + 13 bytes, interrupted writes, hash failures, duplicate requests, Unicode collisions, receipt rollover and recovery |
| Moved files | After moving 100 completed files, restarted and received both a new file and a repeat upload. Also re-sent during an active session, including a move between Start and Finish. Verified the earlier copies stayed intact. |
| Recovery metadata | Removed the manifest from both an empty and a nonempty partial. The new upload restarted at zero and preserved the unverified bytes. Confirmed that corrupt metadata stays reserved and that an unfinished upload survives receipt retirement. |
| Filenames | Round-tripped Bengali text with both kinds of joiner and a family emoji through restart. Rejected bidi overrides, zero-width space and tab. Chromium re-sent a moved file with Bengali and emoji in its name. |
| Large HTTP upload | A local .NET client sent 53,691,285,528 bytes in 12,801 full chunks and a 24-byte trailer. The receiver used sparse storage and verified the entire file. Source and received SHA-256 matched `2c477250e0bde90d5df0379c500b9fa3ba454256d514252fd5fb88a5920cbbb8`. |
| Phone to PC | Chromium resumed at 8 MiB after a server restart and verified the 20 MiB + 7 byte file. Compared all 125 files of a second batch and tested retry. A 10,000-item selection mounted eight rows. |
| PC to phone | Chromium downloaded an empty file and a 32 MiB + 19 byte file with a Bengali filename. Names and SHA-256 matched. Checked paging across a 113-file selection and horizontal fit at 320 and 740 CSS pixels. |
| Download recovery | A separate HTTP client disconnected at byte 3,000,001 and resumed with Range and If-Range. Combined SHA-256 matched. Read a four-byte tail at offset 51 GiB from a sparse file. No full 51 GiB download was performed. |
| Access | Rejected unauthorized requests, unexpected origins, unknown IDs and uploads in Send mode. Stop interrupted a live stream. Old links and session cookies failed after restart. |
| Desktop | Avalonia headless navigation and start/stop in both modes passed with synthetic selections. With fresh preferences the 982 × 724 Receive and 900 × 640 Send screenshots matched the 1.1.0 headless captures pixel for pixel. Native file picker and Windows scaling remain manual checks. |

Before publishing, complete the [manual release checks](BUILD.md) on Windows, iPhone Safari and Android Chrome. The browser controls download progress, resume and completion. TransferRelay does not verify a file after the phone saves it.

# Historical verification for 1.0.1

Version 1.0.1 retains the 0.3.0 transfer logic. Browser and large-file measurements below were taken on 0.3.0. The release build reruns the console regression suite and checks archive integrity.

The 1.0.1 distribution bundles the executable and places guides and notices in Documentation. The release script checks the extracted layout. A Windows launch smoke test is included in CI. The [Windows CI run](https://github.com/Aronno01/TransferRelay/actions/runs/52772993176) passed the regression suite and opened a main window from a fresh standalone build. This check did not launch the exact ZIP from the release page.

Linux test environment with .NET 10.0.100 and headless Chromium. Windows x64 is cross-published with .NET and ASP.NET Core 10.0.16.

## Browser

* Selected 10,000 synthetic file handles in Chromium. Selection handling and layout took 107.7 ms in one run, excluding creation of the input files. Eight preview rows mounted. Checked navigation and removal. This measured selection only.
* Selected and uploaded 125 distinct random binary files (97 through 221 bytes) in one batch over HTTP. Verified exact start, put, finish ordering and compared each saved file with its source. 33.87 s on a shared VM under concurrent load. See [batch.png](../assets/screenshots/batch.png) at 320 CSS pixels wide.
* Interrupted a 20 MiB + 7 byte upload at its third chunk, restarted Kestrel, rejected the old token, reselected on a fresh page and confirmed the first resumed offset was 8388608. SHA-256 matched independently. Verified single-file layout, subsequent batches and retry after a forced HTTP 409. Missing or incorrect credentials and unexpected Host and Origin rejected.

## Receiver

* Release regression harness passed boundary cases through 134,217,741 bytes, interrupted recovery, duplicate acknowledgement, corrupt records, wrong hashes, receipt rollover, crowded-name fallback and recovery of a long collision name.
* A .NET client sent 53,691,285,528 bytes over HTTP to Kestrel in 12,802 requests for data. The file contained 12,801 full zero chunks followed by a 24-byte nonzero trailer. The store hashed every chunk and read the whole logical file on verification. The client checked the length and tail. Independent Python hashlib calculation matched the source and receiver SHA-256. Elapsed from initialization through verification was 14 min 0.75 s, excluding source hash preparation. This run used Linux sparse extents and the same host for both processes. It exercised the size and transfer path before the final crowded-name adjustment. It does not measure a 50 GiB phone upload or physically writing that much data on Windows.

### Large HTTP test log

```
Source 53691285528 2c477250e0bde90d5df0379c500b9fa3ba454256d514252fd5fb88a5920cbbb8
Committed 4194304 after 00:00:01.2435953
Committed 4299161600 after 00:01:13.6756705
Committed 8594128896 after 00:01:51.8104918
Committed 12889096192 after 00:02:44.2908627
Committed 17184063488 after 00:03:28.8993409
Committed 21479030784 after 00:04:36.2800720
Committed 25773998080 after 00:05:26.5830072
Committed 30068965376 after 00:05:48.0483586
Committed 34363932672 after 00:06:14.5254752
Committed 38658899968 after 00:06:46.2718467
Committed 42953867264 after 00:07:46.4964828
Committed 47248834560 after 00:08:47.3044804
Committed 51543801856 after 00:09:10.2397380
Committed 53691285504 after 00:09:28.0303726
Committed 53691285528 after 00:09:28.0384333
Verified 53691285528 bytes after 00:14:00.7458377 SHA-256 2c477250e0bde90d5df0379c500b9fa3ba454256d514252fd5fb88a5920cbbb8
```

## Scope

The browser tests used a private address on one machine. Physical Wi-Fi, device-specific file pickers, Windows drive capacity and FAT32 checks, phone backgrounding, maximum-size and memory limits on individual devices are unverified. The README device mockup pairs a headless Avalonia capture with a Chromium sender capture from the same byte-checked transfer. The computer name, address and folder are illustrative, and the sample QR encodes a plain-text note. The device frames are artwork. No independent security review.
