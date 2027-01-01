# Security policy

## Supported versions

Security fixes target the latest stable [Windows x64 release](https://github.com/Aronno01/TransferRelay/releases/latest). If you use an older version, extract the latest ZIP into a fresh folder before retesting with **non-sensitive sample files**.

## Reporting a vulnerability

Keep technical details private. Open the [Security tab](https://github.com/Aronno01/TransferRelay/security) and choose **Report a vulnerability** if available. If the button is missing, [request a private reporting channel](https://github.com/Aronno01/TransferRelay/issues/new?title=Private%20security%20contact%20request) with only that title. Wait for the maintainer to arrange a private channel before sending details.

In the private report, include the app version, Windows and browser versions, transfer direction, impact and minimal reproduction steps. Remove pairing links, QR codes, cookies, personal filenames, local addresses and file contents from attachments. Never post a proof of concept or sensitive logs in a public issue.

## Using TransferRelay safely

- Use a trusted private network. HTTP is unencrypted. Someone on the network could read or change traffic, including credentials. SHA-256 checks on uploads detect corruption and do not authenticate the sender.
- Anyone with the pairing link can use its active mode. In Receive mode they can upload files and consume storage. In Send mode they can download all selected files. Review your selection and keep QR codes and clipboard history private.
- Stop receiving or sharing when finished or if you suspect exposure. Starting again creates a new link. Stopping cannot recall files already downloaded.
- Keep Windows Firewall and antivirus enabled. Restrict any firewall exception to private networks and the local subnet. Avoid public Wi-Fi and port forwarding.
- Receive into a local folder you control. Scan unexpected files and confirm their source before opening them. The portable executable is unsigned. Compare the ZIP with the published SHA-256 checksum before extracting.

See the [protocol and trust boundary](docs/PROTOCOL.md) for storage, recovery and authentication details.
