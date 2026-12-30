<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="brand/dark.svg">
    <img src="brand/master.svg" alt="TransferRelay logo" width="84" height="84">
  </picture>
</p>

<h1 align="center">TransferRelay</h1>

<p align="center">
  <strong>Scan. Send. Resume.</strong><br>
  Send photos, videos and documents from your phone’s browser to a Windows PC over Wi-Fi.<br>
  No cable, phone app, account or cloud upload required.
</p>

<p align="center">
  <a href="https://github.com/Aronno01/TransferRelay/releases/download/v1.0.1/TransferRelay-1.0.1-win-x64.zip"><img src="brand/download-windows.svg" width="288" alt="Download TransferRelay for Windows x64 (ZIP)"></a>
  <br>
  <a href="https://github.com/Aronno01/TransferRelay/releases/tag/v1.0.1">v1.0.1</a> · Portable ZIP · 52.3 MiB · <a href="https://github.com/Aronno01/TransferRelay/releases/download/v1.0.1/SHA256SUMS.txt">SHA-256 checksums</a>
</p>

<p align="center">
  <a href="desktop.png"><img src="desktop.png" width="71%" alt="Desktop receiver with folder selection, network confirmation and Start Receiving"></a>
  <a href="sender.png"><img src="sender.png" width="24%" alt="Phone browser showing a verified transfer and the Send more files button"></a>
</p>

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

Yes. TransferRelay has no fixed file-size or batch-count limit. It shows eight previews per page and verifies one file before starting the next. If a file fails, the queue pauses there. [See a 125-file batch](batch.png).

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

[Build and test](BUILD.md) · [Transfer protocol and security](PROTOCOL.md) · [Test results](VERIFICATION.md) · [Changelog](CHANGELOG.md) · [Third-party notices](NOTICE.txt) · [Report an issue](https://github.com/Aronno01/TransferRelay/issues)
