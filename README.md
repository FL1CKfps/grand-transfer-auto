# Grand Transfer Auto

A portable Windows x64 manager for sequential multipart RAR downloads from FuckingFast. Import your own links, keep archives on one drive and extract on another.

**[Download the Windows EXE](https://github.com/FL1CKfps/grand-transfer-auto/releases/download/v1.3.0/GrandTransferAuto-1.3.0.exe)** · [Release notes and SHA-256](https://github.com/FL1CKfps/grand-transfer-auto/releases/latest)

![Transfer dashboard with speed history and per-volume progress](dashboard.png)

## Local history

Use **History** to select a previous download and restore its archive list and folders. Confirm the destination and start the queue to resume. Each Windows account keeps its own JSON records in `%LOCALAPPDATA%\GrandTransferAuto\History`. There is no cloud synchronization.

Each record holds the source list, archive name, paths, saved volumes, current part, byte offset, expected size, extraction progress, state and UTC timestamps. Transfer checkpoints are saved about every five seconds and on state changes. The actual files and response identifiers determine where to resume. Interrupted extraction starts again from the archives.

These local files contain URLs and paths in plain text. Keep them private. The project does not upload your history.

## Start a queue

1. Use Windows x64 with .NET Framework 4.8, [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) and current [WinRAR](https://www.rarlab.com/download.htm) installed under `C:\Program Files\WinRAR`.
2. **Import links** reads a local text file with one URL per line. Use only files you have permission to download. The EXE contains no archive links.
3. Choose the parts folder and an extraction parent. The app creates a new `Extracted` directory and keeps the archives. Disk checks are estimates. Compressed archives can expand beyond the estimate.
4. Start the transfer. If the host requires interaction, select **Verify**. Otherwise the browser stays hidden.

![Setup](preview.png)

### Supported format

Currently supports 2–99 numbered volumes of 2,000 MiB each, with a final volume larger than 1 MiB and no more than 2,000 MiB. List URLs in order with matching archive names, two-digit part numbers, and 12-character lowercase alphanumeric host IDs. Example format with placeholder IDs:

```text
https://fuckingfast.co/aaaaaaaaaaaa#Sample.part01.rar
https://fuckingfast.co/bbbbbbbbbbbb#Sample.part02.rar
```

### Resume and extraction

Keep partial files and their metadata together. Resume requires matching HTTP range and ETag responses. If the identifier changes, the app stops before appending data. Existing volumes are initially checked by name, header and size. UnRAR checks archive integrity during extraction.

**Keep the window open through extraction.** The percentage comes from UnRAR. The app waits for successful verification and folder finalization before displaying 100%. A failed extraction can leave a working directory.

![Extraction progress and optional Windows packages](launchers.png)

### Optional community launchers

Selecting a package downloads a pinned Windows release into a separate folder under `Community Launchers` beside the extraction output. Review the [release URLs and hashes](releases.txt) before selecting. Files are checked against pinned SHA-256 values. No downloaded program is started automatically. Hashes do not guarantee safety or compatibility.

- [VODKA](https://github.com/skuza-oss/vodka) uses the upstream portable package. Keep its two executables together outside your game directory. Choose your game folder on Play and check Runtimes.
- [XSEmu](https://github.com/zortos293/XSEmu) preserves its original `XSEmuLauncher/bin` layout. Add your own game folder in the launcher.

### Build and test

Run `./Build.ps1` in PowerShell on Windows x64. The build checks the WebView2 NuGet package hash before invoking the .NET Framework compiler. Run `./Test.ps1` with WinRAR on NTFS to exercise legacy partial detection, 50 saved parts, multipart extraction progress and a SHA-256 comparison. The test creates a temporary 2 GB file.

Local settings, URLs, browser data, runtime libraries and logs are stored under `%LOCALAPPDATA%\GrandTransferAuto`. Keep that folder private. The EXE is unsigned. WebView2 license and notice files are embedded and unpacked with the runtime libraries.

Independent MIT-licensed project built with ChatGPT. No affiliation with the hosting service or listed projects.
