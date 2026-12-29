# Releasing

One-time setup (maintainer only):
1. Create the GitHub repository, public.
2. Settings > Environments > `release`: add yourself as required reviewer.
3. Settings > Variables: set `PUBLISHER` to your name or organisation.
4. Protect `main`: require a pull request and both `verify` checks.

Each release:
1. Set `<Version>` in Directory.Build.props.
2. Merge to `main`, then **Actions > release > Run workflow** and type the same version (or push a `vX.Y.Z` tag that matches).
   Approve the run. A manual run creates the tag itself, after approval.
3. The release holds two Windows zips, two Linux tar.gz files, SHA256SUMS.txt and manifests-X.Y.Z.zip.

Then, from the manifests zip:
- **winget:** `winget validate` and `winget install --manifest` on the folder, then open a PR
  to microsoft/winget-pkgs (later versions: `wingetcreate update`).
- **Scoop:** copy `scoop/rocli.json` to your bucket repository.
- **Chocolatey:** in the `chocolatey` folder run `choco pack`, test with
  `choco install rocli --source .`, then `choco push`.
