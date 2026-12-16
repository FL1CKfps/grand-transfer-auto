<img src="logo.png" align="right" width="98" alt="Grand Transfer Auto logo">

# Grand Transfer Auto

[![README hits](https://hits.sh/github.com/FL1CKfps/grand-transfer-auto.svg?label=README%20hits&color=9d4edd)](https://hits.sh/github.com/FL1CKfps/grand-transfer-auto/)
[![Release downloads](https://img.shields.io/github/downloads/FL1CKfps/grand-transfer-auto/total)](https://github.com/FL1CKfps/grand-transfer-auto/releases)
[![GitHub stars](https://img.shields.io/github/stars/FL1CKfps/grand-transfer-auto)](https://github.com/FL1CKfps/grand-transfer-auto/stargazers)
[![Latest release](https://img.shields.io/github/v/release/FL1CKfps/grand-transfer-auto)](https://github.com/FL1CKfps/grand-transfer-auto/releases/latest)

A portable **Windows 10 and 11 download manager** for multipart RAR archives. Download one volume at a time, pause and resume across restarts, then extract the full set automatically. Save archives on one drive and unpack on another.

**[Download the Windows EXE](https://github.com/FL1CKfps/grand-transfer-auto/releases/download/v1.4.0/GrandTransferAuto-1.4.0.exe)** · [Release notes and SHA-256](https://github.com/FL1CKfps/grand-transfer-auto/releases/latest)

![Transfer dashboard with speed history and per-volume progress](dashboard.png)

## What's included

- **Resumable file downloads** using HTTP range requests and ETag checks, with automatic retries on interrupted transfers.
- **Live progress** with a speed graph, estimated time remaining, current file percentage and an overall download queue.
- **Automatic RAR extraction** with UnRAR progress, integrity checks and a clear safe-to-close message.
- **Local download history** and separate archive and output folders, plus a Windows game launcher directory.

## Local history

Use **History** to select a previous download and restore its archive list and folders. Confirm the destination and start the queue to resume. Each Windows account keeps its own JSON records in `%LOCALAPPDATA%\GrandTransferAuto\History`. There is no cloud synchronization.

Each record holds the source list, archive name, paths, saved volumes, current part, byte offset, expected size, extraction progress, state and UTC timestamps. Transfer checkpoints are saved about every five seconds and on state changes. The actual files and response identifiers determine where to resume. Interrupted extraction starts again from the archives.

These local files contain URLs and paths in plain text. Keep them private. The project does not upload your history.

## Start a queue

1. Use Windows x64 with .NET Framework 4.8, [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) and current [WinRAR](https://www.rarlab.com/download.htm) installed under `C:\Program Files\WinRAR`.
2. The **Default queue** has 76 parts ready to go. **Import links** is optional and reads a local text file with one URL per line. Use only files you have permission to download.
3. Choose the parts folder and an extraction parent. The app creates a new `Extracted` directory and keeps the archives until you choose cleanup. Disk checks are estimates. Compressed archives can expand beyond the estimate.
4. Start the transfer. If the host requires interaction, select **Verify**. Otherwise the browser stays hidden.

![Setup](preview.png)

### Supported format

Currently supports 2–99 numbered volumes of 2,000 MiB each, with a final volume larger than 1 MiB and no more than 2,000 MiB. List URLs in order with matching archive names, two-digit part numbers, and 12-character lowercase alphanumeric host IDs.

### Resume and extraction

Keep partial files and their metadata together. Resume requires matching HTTP range and ETag responses. If the identifier changes, the app stops before appending data. Existing volumes are initially checked by name, header and size. UnRAR checks archive integrity during extraction.

**Keep the window open through extraction.** The percentage comes from UnRAR. The app waits for successful verification and folder finalization before displaying 100%. A failed extraction can leave a working directory.

![Archive extraction](extraction.png)

### Installation

Extraction produces installer files for the default queue. The app looks for one setup.exe beside the data files and checks the supplied MD5 list. These checks can detect damaged files, but cannot establish trust in the installer or the data. **Free archive space** permanently removes only the matching volumes after verification. Keep the extracted files until you have checked the installation.

Copy the suggested destination on the archive drive into Setup. Allow about 209 GiB plus temporary space. The system drive may also need free space. **Review and launch Setup** displays the installer path and hash. Only proceed if you trust the source. Windows security prompts remain separate. The app tries to host a compatible installer window and falls back to a separate window. Use **Pop out** to detach it.

![Installation steps](installation.png)

**Continue installation** reopens the installation steps after a restart or lets you select an existing installation. Finish Setup and any verification first. The launcher page requires the installed executable and MicrosoftGame.config. These checks identify the folder, not playability.

![Launcher choices](launchers.png)

### Optional community launchers

Selecting a package downloads a pinned Windows release into a separate folder under `Community Launchers` beside the installation folder. Review the [release URLs and hashes](releases.txt) before selecting. Files are checked against pinned SHA-256 values. Launchers are never started automatically. Hashes do not guarantee safety or compatibility.

- [VODKA](https://github.com/skuza-oss/vodka) uses the upstream portable package. Keep its two executables together outside your game directory. Choose your game folder on Play and check Runtimes.
- [XSEmu](https://github.com/zortos293/XSEmu) preserves its original `XSEmuLauncher/bin` layout. Add your own game folder in the launcher.

### Repository activity

The README hits badge counts requests for a [Hits](https://hits.sh/about/) image. Caches, bots and repeat visits affect this count. It does not measure unique people. The downloads badge counts GitHub release assets. Maintainers can see [GitHub traffic and unique visitors](https://github.com/FL1CKfps/grand-transfer-auto/graphs/traffic). These badges run only on the repository page. The desktop app has no analytics.

### Build and test

Run `./Build.ps1` in PowerShell on Windows x64. The build checks the WebView2 NuGet package hash before invoking the .NET Framework compiler. Run `./Test.ps1` with WinRAR on NTFS to exercise legacy partial detection, 50 saved parts, multipart extraction progress a SHA-256 comparison, scoped cleanup, game detection and a local mock installer window. The test creates a temporary 2 GB file.

Local settings, URLs, browser data, runtime libraries and logs are stored under `%LOCALAPPDATA%\GrandTransferAuto`. Keep that folder private. The EXE is unsigned. WebView2 license and notice files are embedded and unpacked with the runtime libraries.

Independent MIT-licensed project built with ChatGPT. No affiliation with the hosting service or listed projects.
