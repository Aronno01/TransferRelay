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
  Send photos, videos and documents both ways between Windows and your iPhone, iPad or Android device over Wi-Fi.<br>
  No cable, phone app, account or cloud upload required.
</p>

<p align="center">
  <a href="https://github.com/Aronno01/TransferRelay/releases/download/v1.1.1/TransferRelay-1.1.1-win-x64.zip"><img src="assets/branding/download-windows.svg" width="288" alt="Download TransferRelay for Windows x64 (ZIP)"></a>
  <br>
  <a href="https://github.com/Aronno01/TransferRelay/releases/tag/v1.1.1">v1.1.1</a> · Portable ZIP · 53.7 MiB · <a href="https://github.com/Aronno01/TransferRelay/releases/download/v1.1.1/SHA256SUMS.txt">SHA-256 checksums</a>
</p>

[Get started](#get-started) · [Phone to PC](#phone-to-pc) · [PC to phone](#pc-to-phone) · [Resume](#if-the-connection-drops) · [FAQs](#common-questions) · [Project resources](#project-resources)

## Get started

1. [Download the Windows x64 ZIP](https://github.com/Aronno01/TransferRelay/releases/download/v1.1.1/TransferRelay-1.1.1-win-x64.zip), right-click it and select **Extract All**. Open **TransferRelay.exe** in the extracted folder. No installer or separate .NET runtime is required.
2. Connect both devices to the **same trusted Wi-Fi network**. They need to reach each other, even when there’s no internet access.
3. Choose a direction below. To switch directions, stop the current session and scan the new QR code. Use the code on your PC. The examples below do not pair devices.

> [!IMPORTANT]
> TransferRelay uses unencrypted HTTP. Anyone with the link can upload while you receive or download the files you share. Keep the link private and stop the session when you finish. The Windows executable is unsigned. Keep Windows security protections enabled.

## Phone to PC

<p align="center">
  <a href="assets/screenshots/phone-to-pc.webp"><img src="assets/screenshots/phone-to-pc.webp" width="100%" alt="Studio.png verified on the Windows receiver and the phone after upload."></a>
  <br>
  <sub>Full size · <a href="assets/screenshots/receiver-verified.png">Windows receiver</a> · <a href="assets/screenshots/sender-verified.png">Phone upload</a></sub>
</p>

1. On Windows, click **Choose folder**, confirm you trust the network and click **Start Receiving**.
2. Scan the QR code with your phone, open the link in your browser and tap **Select files**. Review the list and tap **Send files**.
3. Keep the tab open and the screen awake. Windows checks each chunk and the complete file with SHA-256.
4. When your phone says **All files verified on your PC**, click **Open folder** on Windows, then **Stop Receiving**.

## PC to phone

<p align="center">
  <a href="assets/screenshots/pc-to-phone.webp"><img src="assets/screenshots/pc-to-phone.webp" width="100%" alt="Windows shares two selected images and the phone shows a Download button for each."></a>
  <br>
  <sub>Full size · <a href="assets/screenshots/pc-share.png">Windows sharing</a> · <a href="assets/screenshots/phone-download.png">Phone downloads</a></sub>
</p>

1. On Windows, click **Send to phone** and **Choose files**. Review the selection, confirm you trust the network and click **Start Sharing**.
2. Scan the QR code with your phone. Tap **Download** beside each file you want. Only the files you selected on Windows are available.
3. Check your browser’s downloads on Android or **Files → Downloads** on iPhone or iPad. Your browser controls saving, renaming and resume.
4. Keep the PC awake until the downloads finish, then click **Stop Sharing**. This revokes the link and cancels any remaining downloads.

## If the connection drops

For PC-to-phone downloads, use the browser’s resume option if available or tap **Download** again. A browser may restart from zero.

**For uploads to Windows**

Tap **Retry** if the page is still open. If you closed the tab or restarted the receiver, scan the current QR code and select the **same unfinished originals** again. TransferRelay rereads each file to identify it, then resumes from the last chunk the PC saved.

## Common questions

<details>
<summary><strong>Will my photos and videos keep their original quality?</strong></summary>

TransferRelay saves the bytes your browser provides without recompression. For camera originals, select files from **Files** when possible. A photo library may convert media before handing it to the browser. The PC verifies each chunk and the complete file using SHA-256.

</details>

<details>
<summary><strong>Can I send a whole batch or a large video?</strong></summary>

Yes. For phone-to-PC uploads, TransferRelay has no fixed file-size or batch-count limit. It shows eight previews per page and verifies one file before starting the next. If a file fails, the queue pauses there. [See a 125-file batch](assets/screenshots/batch.png).

Your browser, device and destination drive still have limits. Choose NTFS or exFAT for files of 4 GiB or larger. Windows needs enough room for the remaining bytes plus a 1 MiB reserve.

</details>

<details>
<summary><strong>What if my phone can’t connect?</strong></summary>

Check that both devices are on the same network. Guest Wi-Fi can block connections between devices. In **Settings**, select the PC address on your phone’s network. If Windows Firewall prompts you, allow access only on **Private networks**. Restart the session and scan the new code. You can also use **Copy link**.

</details>

<details>
<summary><strong>What happens if a filename already exists?</strong></summary>

TransferRelay keeps the existing file and gives a different file a name such as <code>Video (1).mp4</code>. If the name, size and SHA-256 match a recent transfer, it verifies the existing copy instead. To receive another copy, stop receiving and choose **Clear record** for that file. This keeps the saved file.

If you moved the saved file, send the original again to receive a new copy. The PC retains up to 100 recent records. Old completion records expire automatically. If all slots contain unfinished transfers, finish one or explicitly discard an unwanted partial to free a slot.

</details>

<details>
<summary><strong>What should I do if verification fails?</strong></summary>

Stop receiving. For a damaged partial, choose **Discard partial** on that row and confirm. Start receiving again, scan the new code and select the original. If an already delivered file changed, clear its record instead. If a recovery record is missing, retrying starts at zero and preserves any unverified partial as an `.orphan` file in `.transferrelay-partials`. If a record exists but cannot be read, preserve the folder and choose another destination.

</details>

## Project resources

[Build and test](docs/BUILD.md) · [Transfer protocol](docs/PROTOCOL.md) · [Security policy](SECURITY.md) · [Test results](docs/VERIFICATION.md) · [Changelog](CHANGELOG.md) · [Third-party notices](licenses/NOTICE.txt) · [Report an issue](https://github.com/Aronno01/TransferRelay/issues/new/choose)


## License

TransferRelay is available under the [MIT License](LICENSE). Bundled libraries, fonts and other third-party components retain their [own licenses](licenses/NOTICE.txt).
