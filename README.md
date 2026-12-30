<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/branding/dark.svg">
    <img src="assets/branding/master.svg" alt="TransferRelay logo" width="84" height="84">
  </picture>
</p>

<h1 align="center">TransferRelay</h1>

<p align="center">
  <a href="https://github.com/Aronno01/TransferRelay/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/Aronno01/TransferRelay?label=release&amp;color=203B46"></a>
  <a href="https://github.com/Aronno01/TransferRelay/actions/workflows/build.yml"><img alt="Windows build" src="https://img.shields.io/github/actions/workflow/status/Aronno01/TransferRelay/build.yml?branch=main&amp;label=Windows"></a>
  <a href="https://github.com/Aronno01/TransferRelay/releases"><img alt="Total release asset downloads" src="https://img.shields.io/github/downloads/Aronno01/TransferRelay/total?color=328579"></a>
</p>

<p align="center">
  <strong>Scan. Send. Resume.</strong><br>
  Send photos, videos and documents from your phone’s browser to a Windows PC over Wi-Fi.<br>
  No cable, phone app, account or cloud upload required.
</p>

<p align="center">
  <a href="https://github.com/Aronno01/TransferRelay/releases/download/v1.0.1/TransferRelay-1.0.1-win-x64.zip"><img src="assets/branding/download-windows.svg" width="288" alt="Download TransferRelay for Windows x64 (ZIP)"></a>
  <br>
  <a href="https://github.com/Aronno01/TransferRelay/releases/tag/v1.0.1">v1.0.1</a> · Portable ZIP · 52.3 MiB · <a href="https://github.com/Aronno01/TransferRelay/releases/download/v1.0.1/SHA256SUMS.txt">SHA-256 checksums</a>
</p>

**Jump to:** [Quick start](#send-your-first-file) · [Resume](#if-the-connection-drops) · [FAQs](#common-questions) · [Project resources](#project-resources)

<p align="center">
  <a href="assets/screenshots/overview.webp"><img src="assets/screenshots/overview.webp" width="100%" alt="TransferRelay on a laptop and phone showing the same verified file. The example QR code does not pair devices."></a>
  <br>
  <sub><a href="assets/screenshots/receiver-verified.png">Desktop receiver</a> &nbsp; · &nbsp; <a href="assets/screenshots/sender-verified.png">Phone sender</a> &nbsp; · &nbsp; <a href="assets/screenshots/batch.png">Batch transfer</a></sub>
</p>


## How it works

1. **Scan** — Start receiving on Windows, then scan the QR code with your phone.

2. **Send** — Select files in your browser. The PC verifies each file with SHA-256.

3. **Resume** — Retry or reselect unfinished originals to continue from the last saved chunk.

## Why TransferRelay

TransferRelay offers a local, account-free way to move original files from a phone browser to Windows. No phone app, cable or cloud upload is needed; interrupted transfers can resume, and received files are checked with SHA-256.

| Aspect | Details |
| :--- | :--- |
| **Direction** | Phone browser → Windows x64 PC |
| **Connection** | Same trusted Wi-Fi; internet access is not required |
| **Integrity** | Browser-provided bytes are saved without recompression and checked with SHA-256 |
| **Recovery** | Resume interrupted files from the last saved chunk |
| **Capacity** | Batches and large files, subject to browser, device and drive limits |

## Before you start

- Use a private, trusted network where the phone and PC can reach each other.
- Leave enough free space on the PC. Use NTFS or exFAT for files of 4 GiB or larger.
- Transfers use unencrypted HTTP. Keep the pairing link private and stop receiving when finished.
- The Windows executable is unsigned. Keep Windows security protections enabled.

## Send your first file

Connect your phone and PC to the **same trusted Wi-Fi network**. The devices need to reach each other, even when there’s no internet access.

1. **Open TransferRelay on your PC.** [Download the Windows ZIP](https://github.com/Aronno01/TransferRelay/releases/download/v1.0.1/TransferRelay-1.0.1-win-x64.zip), right-click it and choose **Extract All**. Open the new folder and double-click **TransferRelay.exe**. No installer or separate .NET download is needed.

2. **Choose where to save files.** Click **Choose folder**, confirm you trust the network and click **Start Receiving**. A QR code appears.

3. **Scan with your phone.** Open the link from your camera, tap **Select files**, review your selection and tap **Send files**. Keep the tab open and your screen awake.

4. **Check the result.** When your phone says **All files verified on your PC**, click **Open folder** on the PC. Choose **Stop Receiving** when you’re done to revoke the link.

> [!IMPORTANT]
> Transfers use unencrypted HTTP. Anyone with the pairing link can send files while the receiver is running. Use a private network and a folder outside cloud sync. The Windows executable is unsigned. Keep Windows security protections enabled.

## If the connection drops

Tap **Retry** if the page is still open. If you closed the tab or restarted the receiver, scan the current QR code and select the **same unfinished originals** again. TransferRelay rereads each file to identify it, then resumes from the last chunk the PC saved.

## Common questions

<details>
<summary><strong>Will my photos and videos keep their original quality?</strong></summary>

TransferRelay saves the bytes your browser provides without recompression. For camera originals, select files from **Files** when possible. A photo library may convert media before handing it to the browser. The PC verifies each chunk and the complete file using SHA-256.

</details>

<details>
<summary><strong>Can I send a whole batch or a large video?</strong></summary>

Yes. TransferRelay has no fixed file-size or batch-count limit. It shows eight previews per page and verifies one file before starting the next. If a file fails, the queue pauses there. [See a 125-file batch](assets/screenshots/batch.png).

Your browser, device and destination drive still have limits. Choose NTFS or exFAT for files of 4 GiB or larger. Windows needs enough room for the remaining bytes plus a 1 MiB reserve.

</details>

<details>
<summary><strong>What if my phone can’t connect?</strong></summary>

Check that both devices are on the same network. Guest Wi-Fi can block connections between devices. In **Settings**, select the PC address on your phone’s network. If Windows Firewall prompts you, allow access only on **Private networks**. Start receiving again and scan the new code. You can also use **Copy link**.

</details>

<details>
<summary><strong>What happens if a filename already exists?</strong></summary>

TransferRelay keeps the existing file and gives a different file a name such as <code>Video (1).mp4</code>. If the name, size and SHA-256 match a recent transfer, it verifies the existing copy instead. To receive another copy, stop receiving and choose **Clear record** for that file. This keeps the saved file.

The PC retains up to 100 recent records. Old completion records expire automatically. If all slots contain unfinished transfers, finish one or explicitly discard an unwanted partial to free a slot.

</details>

<details>
<summary><strong>What should I do if verification fails?</strong></summary>

Stop receiving. For a damaged partial, choose **Discard partial** on that row and confirm. Start receiving again, scan the new code and select the original. If an already delivered file changed, clear its record instead. If a recovery record cannot be read, preserve the folder and choose another destination.

</details>

## Project resources

[Build and test](docs/BUILD.md) · [Transfer protocol and security](docs/PROTOCOL.md) · [Test results](docs/VERIFICATION.md) · [Changelog](CHANGELOG.md) · [Third-party notices](licenses/NOTICE.txt) · [Report an issue](https://github.com/Aronno01/TransferRelay/issues)


## License

TransferRelay is available under the [MIT License](LICENSE). Bundled libraries, fonts and other third-party components retain their [own licenses](licenses/NOTICE.txt).
