# Q-NCM2E Desktop

Windows desktop wrapper for `taurusxin/ncmdump` 1.5.1.

## Launch

- App: `dist/Q-NCM2E/Q-NCM2E.exe`
- Installer: `dist/installers/Q-NCM2E-Setup.exe`
- Bundled transcoder: `tools/ffmpeg/ffmpeg.exe`

## Tagline

> 不是为了折腾格式，只是想把喜欢的音乐好好留下来。

## Features

- Add one or more `.ncm` files.
- Select a folder and batch scan `.ncm` files.
- Recursively process subfolders.
- Output to source folders or a custom folder.
- Preserve directory structure when recursive output is enabled.
- Remove source `.ncm` files after successful conversion.
- Fix metadata and cover art through `libncmdump.dll`.
- Choose original output or force FLAC output.
- Skip files when matching `.mp3` or `.flac` output already exists.
- Drag and drop files or folders into the window.

## ncmdump Mapping

- `ncmdump 1.ncm 2.ncm` -> Add files.
- `ncmdump -d source_dir` -> Select folder.
- `ncmdump -d source_dir -r` -> Select folder + recursive.
- `ncmdump -o output_dir` -> Custom output folder.
- `ncmdump -m` -> Remove source after success.
- CLI metadata behavior -> Advanced option `Fix metadata`.
- Forced FLAC output -> Bundled `ffmpeg.exe` is copied into the publish folder automatically.

## Principle

The original ncmdump validates the `NCM` magic header, decrypts the embedded key with AES ECB, builds an RC4-like key box, streams and XOR-decrypts the audio payload, then detects MP3 or FLAC from the decoded bytes. It also decrypts metadata and writes title, artist, album, and cover art with TagLib. This desktop app calls the shipped `libncmdump.dll` directly, so the conversion algorithm remains the upstream implementation.
