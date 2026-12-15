# Upload WinNotch to GitHub (+ SEO)

`gh` is not installed on this PC yet. Follow these steps in **PowerShell**.

## 1) Install GitHub CLI (once)

```powershell
winget install --id GitHub.cli -e
```

Close and reopen the terminal, then check:

```powershell
gh --version
```

## 2) Log in with the account you want for THIS repo

```powershell
gh auth login
```

Choose:

1. **GitHub.com**
2. **HTTPS**
3. **Login with a web browser**
4. Complete login in the browser (**pick the correct account**)

Confirm:

```powershell
gh auth status
```

## 3) First commit (from project root)

```powershell
cd "F:\Dynamic Notch"

git add .
git status
git commit -m "Initial release: WinNotch v1.0.0 — Dynamic Island for Windows"
```

## 4) Create the public repo and push

```powershell
gh repo create WinNotch --public --source=. --remote=origin --push --description "Dynamic Island for Windows — Mac-style Dynamic Notch with media, weather, battery & calendar. WinUI 3 · C#"
```

If the repo already exists under that account:

```powershell
git remote add origin https://github.com/YOUR_USERNAME/WinNotch.git
git push -u origin main
```

## 5) SEO on the GitHub page (2 minutes)

On the repo page → ⚙️ **About** (right sidebar):

**Description:**

```text
Dynamic Island for Windows — Mac-style Dynamic Notch with Spotify media, weather, battery & calendar. WinUI 3 · C# · open source.
```

**Topics** (add these tags):

```text
windows
dynamic-island
dynamic-notch
winui3
csharp
dotnet
desktop
spotify
system-tray
windows-11
windows-10
mac-notch
open-source
```

**Website** (optional): leave blank or your site.

Check **Releases** and **Packages** if you want them shown.

## 6) Optional: publish a Release zip (helps downloads + SEO)

```powershell
cd "F:\Dynamic Notch\winui-notch"
.\publish.ps1

Compress-Archive -Path ".\publish\DynamicNotch-win-x64\*" -DestinationPath ".\publish\DynamicNotch-win-x64.zip" -Force

gh release create v1.0.0 ".\publish\DynamicNotch-win-x64.zip" --title "WinNotch v1.0.0" --notes "First public release — Dynamic Island for Windows. Auto-start, tray, media, weather."
```

## Done

Your SEO-ready README is already in `README.md`. After push, search GitHub for “Dynamic Island Windows” / “Dynamic Notch” and your repo should rank with those topics + description.
