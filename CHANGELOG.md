# Changelog

## 1.1.1 — Receive and recovery fixes

- Moving completed files out of the receiving folder no longer blocks new uploads when the history fills up.
- You can resend a moved file without restarting the receiver or clearing the record.
- If the recovery manifest is missing, retrying preserves the unverified partial under a unique .orphan name and starts at byte zero.
- Bengali and emoji filenames retain their joiners. Unsafe control characters remain blocked.

## 1.1.0 — Send files both ways

- Choose **Send to phone** to share selected Windows files through a new QR code. Receive remains the default.
- Download individual files with the phone browser. A running session supports byte ranges, including offsets beyond 50 GiB.
- Stop Sharing revokes access. Start a separate session to change direction or share other files.
- Windows verifies uploads as before. Download completion and resume depend on the browser.

## 1.0.1 — Simpler Windows download

Bundle the runtime and application libraries in TransferRelay.exe. Group guides and licenses under Documentation. Reject packages with extra top-level files. File transfer behavior is unchanged.

## 1.0.0 — First packaged GitHub release

Promotes the 0.3.0 transfer engine and interface to version 1.0.0. Includes the self-contained Windows x64 ZIP, source archive and SHA-256 checksums. No changes to file transfer behavior.

## 0.3.0 — Sequential transfers

* Removed the 50 GiB policy limit. Check available space, remaining bytes and FAT32 compatibility. Support sparse zero extents on Linux.
* Use a short random suffix in crowded folders after ordinary numbered copies. Keep the extension and never overwrite an existing file.
* Removed the 100-file picker limit. Show eight preview rows per page and only the active file during transfer. Reuse bounded receiver history independently of batch size.
* Advance only after the current file is verified. Release completed file references and update aggregate progress without scanning the queue.
* Added large HTTP integration and browser selection, ordering and byte comparison tests.

## 0.2.0 — Stability preview

* Reuse receipt slots without deleting final files. Preserve historical verification, isolate damaged manifests and distinguish bad checksums from stalled connections.
* Refresh network choices on address changes and prefer Wi-Fi on first launch. Stop if the selected address disappears.
* Update changed cards only, sleep the progress timer when idle and reuse chunk buffers.
* Reject oversized selections as a whole, reset Retry and simplify verified completion with Send more files.
* Add receiver and browser regression tests. No new runtime dependencies.

## 0.1.0

First preview with local pairing, resumable uploads, collision handling and SHA-256 verification.
