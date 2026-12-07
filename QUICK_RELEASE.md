# Quick Release Commands - Thermal Canvas 1.0.1

Copy and paste these commands to release version 1.0.1 to GitHub.

## One-Liner Release (Execute in Repository Root)

```powershell
# Full release in one command
cd C:\Users\bdiffenbaugh\source\repos\Thermal-Canvas; git add . ; git commit -m "Release v1.0.1: Add IP address history and connection management features" ; git tag -a v1.0.1 -m "Release version 1.0.1" ; git push origin master ; git push origin v1.0.1
```

## Step-by-Step Commands

```powershell
# Step 1: Navigate to repository
cd C:\Users\bdiffenbaugh\source\repos\Thermal-Canvas

# Step 2: Verify status
git status

# Step 3: Stage all changes
git add .

# Step 4: Commit
git commit -m "Release v1.0.1: Add IP address history and connection management features"

# Step 5: Create tag
git tag -a v1.0.1 -m "Release version 1.0.1 - IP address history and connection management"

# Step 6: Push commits
git push origin master

# Step 7: Push tag
git push origin v1.0.1
```

## Verify Release

```powershell
# Verify tag was created
git tag -l v1.0.1

# Verify tag was pushed
git ls-remote --tags origin | grep v1.0.1

# Check log
git log --oneline -5
```

## GitHub Release Page

After pushing, create release on GitHub:
1. Visit: https://github.com/MrFrickinFixit/Thermal-Canvas/releases/new
2. Select tag: v1.0.1
3. Title: Thermal Canvas 1.0.1
4. Description: Copy from RELEASE_NOTES_1.0.1.md
5. Click "Publish release"

## Build Artifacts (Optional)

```powershell
# Publish application
dotnet publish ThermalCanvas -c Release -r win-x64 --self-contained false

# Create archive
Compress-Archive -Path "ThermalCanvas\bin\Release\net8.0-windows\win-x64\publish\*" `
				 -DestinationPath "ThermalCanvas-1.0.1-win-x64.zip" `
				 -Force

# Verify archive
Get-ChildItem ThermalCanvas-1.0.1-win-x64.zip | Select-Object FullName, Length
```

## Undo If Needed

```powershell
# Undo last commit (keep changes)
git reset --soft HEAD~1

# Undo last commit (discard changes)
git reset --hard HEAD~1

# Delete tag locally
git tag -d v1.0.1

# Delete tag from remote
git push origin :refs/tags/v1.0.1
```

---

**Note:** Ensure git is in PATH or use the full git executable path before running these commands.
