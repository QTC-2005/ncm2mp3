# Q-NCM2E Release Implementation Plan

> **For the executing agent:** keep the scope tight. Update the visible product name, refresh the home-page tagline, and produce a Windows installer that friends can run directly.

**Goal:** ship the current desktop app as `Q-NCM2E` with a clearer first impression and a friend-friendly installer.

**Architecture:** keep the existing WinForms app and conversion core intact, rename only the published product surface, then package the published self-contained build with Inno Setup.

**Files**
- Modify `Ncm2Mp3.App/Ncm2Mp3.App.csproj` for assembly/product metadata.
- Modify `Ncm2Mp3.App/Form1.cs` and `Ncm2Mp3.App/Form1.Designer.cs` for visible app title and tagline.
- Modify `README.md` for new launch and installer paths.
- Create `packaging/Q-NCM2E.iss` for the installer definition.
- Create `tools/build-release.ps1` for repeatable publish + installer generation.

**Execution**
- [ ] Update product metadata to publish `Q-NCM2E.exe`.
- [ ] Replace the home-page subtitle with the approved line.
- [ ] Add an Inno Setup script that installs per-user, creates shortcuts, and supports uninstall.
- [ ] Add a build script that publishes self-contained `win-x64` output and compiles the installer.
- [ ] Run tests, publish, build the installer, and verify the output paths.
