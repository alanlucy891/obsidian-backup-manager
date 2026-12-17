$proxy=[Net.WebRequest]::GetSystemWebProxy().GetProxy([uri]'https://github.com/')
if($proxy -and $proxy.IsLoopback){$env:HTTPS_PROXY=$proxy.AbsoluteUri}
$ErrorActionPreference='Stop'
$env:GIT_TERMINAL_PROMPT='0'
$env:GCM_INTERACTIVE='never'
$env:GIT_NO_REPLACE_OBJECTS='1'
$vault=Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'learning-notes'
$url='https://github.com/alanlucy891/learning-notes.git'
$log=Join-Path $PSScriptRoot 'status.txt'
function Invoke-NotesGit {
 $result=& $exe -c credential.interactive=false -c core.quotepath=false @args
 if($LASTEXITCODE -ne 0){throw "Git $($args[0]) failed ($LASTEXITCODE)"}
 $result
}
function Test-UnsafeNotesChange {
 $other=Invoke-NotesGit diff --name-only @args -- ':(exclude,icase,glob)**/*.md'
 $hidden=Invoke-NotesGit diff --name-only @args -- ':(glob)**/.*' ':(glob)**/.*/**'
 return [bool]($other -or $hidden)
}
try{
 Set-Location -LiteralPath $vault
 $exe=(Get-Command git.exe -ErrorAction SilentlyContinue | Select-Object -First 1).Source
 if(!$exe){$exe=Get-Content (Join-Path $PSScriptRoot 'git-path.txt') -First 1}
 if(!(Test-Path '.git') -or (Invoke-NotesGit remote get-url --push origin) -ne $url -or (Invoke-NotesGit remote get-url origin) -ne $url -or (Invoke-NotesGit branch --show-current) -ne 'main'){throw 'Verify notes repository and branch'}
 if((Invoke-NotesGit diff --cached --name-only) -or (Test-Path .git\MERGE_HEAD) -or (Test-Path .git\rebase-merge) -or (Test-Path .git\rebase-apply)){throw 'Manual Git work in progress'}
 Invoke-NotesGit add --ignore-removal -- ':(icase,glob)**/*.md' ':(exclude,glob)**/.*' ':(exclude,glob)**/.*/**'
 $changes=@(Invoke-NotesGit diff --cached --name-only)
 if($changes.Count){
  if(Test-UnsafeNotesChange --cached){throw 'Unexpected staged file'}
  Invoke-NotesGit commit -q -m ("Update notes "+(Get-Date -Format 'yyyy-MM-dd HH:mm'))
 }
 Invoke-NotesGit fetch -q origin main
 $ahead=Invoke-NotesGit rev-list --count origin/main..HEAD
 $behind=Invoke-NotesGit rev-list --count HEAD..origin/main
 if([int]$behind -gt 0){
  if([int]$ahead -gt 0){throw 'Branches diverged. Review locally before pushing.'}
  $upstream=@(Invoke-NotesGit diff --name-only HEAD origin/main)
  if((Test-UnsafeNotesChange HEAD origin/main) -or (Invoke-NotesGit diff --name-only --diff-filter=D HEAD origin/main) -or (Invoke-NotesGit status --porcelain --untracked-files=no)){throw 'Remote changes require review'}
  Invoke-NotesGit merge --ff-only -q origin/main
 }
 if([int]$ahead -gt 0){
  if(Test-UnsafeNotesChange origin/main HEAD){throw 'Non-note changes require review'}
  Invoke-NotesGit push -q origin HEAD:refs/heads/main
 }
 "$(Get-Date -Format s) OK - $($changes.Count) notes committed, $ahead commits uploaded" | Set-Content $log
 exit 0
}catch{
 "$(Get-Date -Format s) ERROR - $($_.Exception.Message)" | Set-Content $log
 exit 1
}


