#Requires -Version 7.0
param(
    [ValidateRange(1024, 65535)]
    [int]$Port = 5189,
    [ValidatePattern('\A(?:localhost(?:\\[A-Za-z][A-Za-z0-9_]{0,15})?|\(localdb\)\\[A-Za-z][A-Za-z0-9_]{0,63})\z')]
    [string]$SqlServer = 'localhost',
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [switch]$VerifyRecovery
)
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
if ($VerifyRecovery -and $SqlServer -ne 'localhost') {
    throw 'The backup and restore checks require the default local SQL Server instance.'
}
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$root = Split-Path -Parent $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $root '.cli'
if (!$env:NUGET_PACKAGES) { $env:NUGET_PACKAGES = Join-Path $root '.cli/packages' }
$db='MedicalJournal_Check_'+[guid]::NewGuid().ToString('N')
$restoreTestDatabase = 'MedicalJournal_Restore_Check_' + [guid]::NewGuid().ToString('N')
$recoveryBackup = $null
$env:ConnectionStrings__Journal="Server=$SqlServer;Database=$db;Integrated Security=True;TrustServerCertificate=True"
$env:Setup__Author__User='check-author'
$env:Setup__Editor__User='check-editor'
$pass=[guid]::NewGuid().ToString()+'Aa!9'
$env:Setup__Author__Password=$pass
$env:Setup__Editor__Password=$pass
$env:Logging__LogLevel__Microsoft='Warning'
$env:LocalPort="$Port"
$env:ASPNETCORE_ENVIRONMENT='Production'
$base="http://127.0.0.1:$Port"
$web = Join-Path $root 'src/MedicalJournal.Web'
$scratch = Join-Path $root ".cli/phase-tests/$db"
$artifacts = Join-Path $root '.cli/phase-test-build'
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
Add-Type -AssemblyName System.Data.Odbc
$odbcDriver = Get-OdbcDriver -Name 'ODBC Driver * for SQL Server' -Platform '64-bit' |
    Sort-Object Name -Descending | Select-Object -First 1
if (!$odbcDriver) { throw 'Install Microsoft ODBC Driver 17 or 18 for SQL Server.' }

# LocalDB connects through a local named pipe and does not offer ODBC TLS.
$odbcEncryption = if ($SqlServer.StartsWith('(localdb)', [StringComparison]::OrdinalIgnoreCase)) { 'No' } else { 'Yes' }

function Invoke-TestSql([string]$Database, [string]$Query) {
    $connection = [Data.Odbc.OdbcConnection]::new(
        "Driver={$($odbcDriver.Name)};Server=$SqlServer;Database=$Database;Trusted_Connection=Yes;Encrypt=$odbcEncryption;TrustServerCertificate=Yes;")
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        try {
            $command.CommandText = "SET QUOTED_IDENTIFIER ON; $Query"
            $null = $command.ExecuteNonQuery()
        } finally { $command.Dispose() }
    } finally { $connection.Dispose() }
}
if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) {
    throw "Port $Port is already in use."
}

dotnet build (Join-Path $web 'MedicalJournal.Web.csproj') --configuration $Configuration --artifacts-path $artifacts
$dll = Join-Path $artifacts "bin/MedicalJournal.Web/$($Configuration.ToLowerInvariant())/MedicalJournal.Web.dll"
function Page($path,$session) { Invoke-WebRequest "$base$path" -WebSession $session -SkipHttpErrorCheck }
function Form($path,$session,$field,$body) {
    $match=[regex]::Match($field.Content,'name="__RequestVerificationToken"[^>]+value="([^"]+)"')
    if(!$match.Success){throw "Missing antiforgery token for $path"}
    $body['__RequestVerificationToken']=$match.Groups[1].Value
    Invoke-WebRequest "$base$path" -WebSession $session -Method Post -Body $body -SkipHttpErrorCheck
}
function Check($condition,$name) { if(!$condition){throw $name}; Write-Output "PASS $name" }
Push-Location $web
try {
    dotnet $dll --initialize
    $server=Start-Process dotnet -ArgumentList ('"'+$dll+'"') -PassThru -WindowStyle Hidden -RedirectStandardOutput "$scratch/server.out" -RedirectStandardError "$scratch/server.err"
    try {
        $anonymous=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
        $ready=$false
        for($i=0;$i -lt 25;$i++){
            try { $ready=(Page '/' $anonymous).StatusCode -eq 200; if($ready){break} } catch { if($i -eq 24){ Write-Output $_ } }
            Start-Sleep -Milliseconds 400
        }
        if(!$ready){Get-Content "$scratch/server.out","$scratch/server.err" -Tail 30; try{(Page '/' $anonymous) | Select-Object StatusCode,Content | Format-List}catch{}}
        Check $ready 'public home'
        $homeText = [Net.WebUtility]::HtmlDecode((Page '/' $anonymous).Content)
        Check ($homeText -match 'class="account-link"[^>]*>[^\r\n]*>\s*ورود</a>' -and $homeText -notmatch 'ورود تیم نشریه') 'anonymous header uses the short login label'
        Check ((Page '/Editorial/Desk' $anonymous).BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/account/login') 'anonymous denied'
        $author=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
        $editor=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
        foreach($tuple in @(@($author,'check-author'),@($editor,'check-editor'))){
            $session=$tuple[0]
            $response=Form '/account/login' $session (Page '/account/login' $session) @{UserName=$tuple[1];Password=$pass}
            Check ($response.BaseResponse.RequestMessage.RequestUri.AbsolutePath -match 'Editorial') "login $($tuple[1])"
        }
        $reportPath='/Editorial/Reports'
        $emptyReport=Page $reportPath $editor
        Check ($emptyReport.StatusCode -eq 200 -and $emptyReport.Headers['Cache-Control'] -match 'no-store') 'editor can read private non-cached report'
        Check ($emptyReport.Content -match 'id="report-overdue">0</dd>' -and $emptyReport.Content -match 'id="report-published-issues">0</dd>' -and $emptyReport.Content -match 'مطلبی برای انتشار زمان‌بندی نشده است') 'empty report renders zero metrics'
        Check ((Page $reportPath $anonymous).BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/account/login' -and (Page $reportPath $author).StatusCode -eq 403) 'report is restricted to editors'
        Check ((Page '/Editorial' $editor).Content -match 'href="/Editorial/Reports"' -and (Page '/Editorial' $author).Content -notmatch 'href="/Editorial/Reports"') 'report link is limited to editor desk'
        $editorDesk=(Page '/Editorial' $editor).Content
        $authorDesk=(Page '/Editorial' $author).Content
        Check ($editorDesk -match 'class="editorial-shell"' -and $editorDesk -match 'id="management-heading"' -and $editorDesk -notmatch 'id="open-issues-heading"' -and $editorDesk -match 'href="/css/editorial.css' -and $editorDesk -notmatch 'class="site-header"') 'editor workspace separates public shell and management sections'
        Check ($authorDesk -match 'class="editorial-shell"' -and $authorDesk -match 'id="workflow-heading"' -and $authorDesk -notmatch 'id="management-heading"' -and $authorDesk -notmatch 'href="/Editorial/Authors"') 'author workspace hides editor management'
        Check ((Page '/' $anonymous).Content -match 'class="site-header"' -and (Page '/' $anonymous).Content -notmatch 'class="editorial-shell"') 'public site keeps its own shell'
        Check ((Page '/css/editorial.css' $anonymous).StatusCode -eq 200) 'editorial stylesheet is served locally'
        $compressedStylesheet = Invoke-WebRequest "$base/css/editorial.css" -Headers @{ 'Accept-Encoding' = 'gzip' } -SkipHttpErrorCheck
        Check ($compressedStylesheet.StatusCode -eq 200 -and $compressedStylesheet.Content -match '\.editorial-shell') 'production browser receives nonempty editorial stylesheet'
        Check ((Page '/Editorial/Intake' $editor).Content -match 'aria-label="فیلتر مقالات ارسالی"' -and (Page '/Editorial/Intake' $editor).Content -match 'class="editorial-shell"') 'intake queue uses editorial workspace'
        Check ($emptyReport.Content -match 'مدیریت نشریه / گزارش' -and $emptyReport.Content -match 'report-attention') 'report groups attention and management metrics'
        Check ((Page '/Editorial/Authors' $editor).Content -match 'id="team-list-heading"' -and (Page '/Editorial/Authors' $author).StatusCode -eq 403) 'team list is grouped and editor restricted'
        Check ((Page '/Editorial/Intake/Messages' $editor).Content -match 'صندوق ورودی' -and (Page '/Editorial/Intake/Messages' $author).StatusCode -eq 403) 'contact inbox has editor-only grouped view'
        Check ((Page '/Editorial/Desk/CreateIssue' $author).StatusCode -eq 403) 'author cannot create issue'
        $response=Form '/Editorial/Desk/CreateIssue' $editor (Page '/Editorial/Desk/CreateIssue' $editor) @{Number=1;Title='Medical issue smoke'}
        Check ($response.Content -match 'Medical issue smoke') 'issue creation'
        $fileForm=Page '/Editorial/Desk/Files/1' $editor
        $token=[regex]::Match($fileForm.Content,'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
        $pdfPath=Join-Path $scratch 'check.pdf'
        $badPath=Join-Path $scratch 'check.txt'
        [IO.File]::WriteAllText($pdfPath,"%PDF-1.4`n%%EOF",[Text.Encoding]::ASCII)
        [IO.File]::WriteAllText($badPath,"invalid",[Text.Encoding]::ASCII)
        $bad=Invoke-WebRequest "$base/Editorial/Desk/Files/1" -WebSession $editor -Method Post -Form @{ Pdf=Get-Item $badPath; __RequestVerificationToken=$token } -SkipHttpErrorCheck
        Check ($bad.Content -match 'validation-summary-errors') 'invalid PDF rejected'
        Add-Type -AssemblyName System.Drawing
        $coverPath=Join-Path $scratch 'check.jpg'
        $bitmap=[Drawing.Bitmap]::new(240,320)
        try {
            $drawing=[Drawing.Graphics]::FromImage($bitmap)
            try { $drawing.Clear([Drawing.Color]::FromArgb(22,60,54)) } finally { $drawing.Dispose() }
            $bitmap.Save($coverPath,[Drawing.Imaging.ImageFormat]::Jpeg)
        } finally { $bitmap.Dispose() }
        $uploaded=Invoke-WebRequest "$base/Editorial/Desk/Files/1" -WebSession $editor -Method Post -Form @{ Pdf=Get-Item $pdfPath; Cover=Get-Item $coverPath; __RequestVerificationToken=$token } -SkipHttpErrorCheck
        Check ($uploaded.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial') 'PDF upload'
        Check ((Page '/issues/1/pdf' $anonymous).StatusCode -eq 404) 'unpublished PDF hidden'
        $form=Page '/Editorial/Desk/Create' $author
        $invalid=Form '/Editorial/Desk/Create' $author $form @{Title='';Kind='News'}
        Check ($invalid.Content -match 'validation-summary-errors') 'invalid draft rejected'
        $newsPage=Page '/Editorial/Desk/Create' $author
        $newsToken=[regex]::Match($newsPage.Content,'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
        $photoPath=Join-Path $web 'wwwroot/media/medical-research.jpg'
        $newsData=@{Title='Health news smoke';Summary='Test news summary';Body='Test news body';Kind='News';Photo=Get-Item $photoPath;__RequestVerificationToken=$newsToken}
        $missing=Invoke-WebRequest "$base/Editorial/Desk/Create" -WebSession $author -Method Post -Form $newsData -SkipHttpErrorCheck
        Check ($missing.Content -match 'validation-summary-errors') 'photo requires alternative text'
        $newsData.PhotoAlt='Researchers review a chart'
        $newsData.Photo=Get-Item $badPath
        $invalidPhoto=Invoke-WebRequest "$base/Editorial/Desk/Create" -WebSession $author -Method Post -Form $newsData -SkipHttpErrorCheck
        Check ($invalidPhoto.Content -match 'validation-summary-errors') 'invalid news photo rejected'
        $newsData.Photo=Get-Item $photoPath
        $news=Invoke-WebRequest "$base/Editorial/Desk/Create" -WebSession $author -Method Post -Form $newsData -SkipHttpErrorCheck
        Check ($news.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial') 'news draft with photo'
        Check ((Page '/read/1/photo' $anonymous).StatusCode -eq 404) 'draft photo hidden from public'
        $privateAsset=Page '/Editorial/Desk/Photo/1' $editor
        Check ($privateAsset.Headers['Content-Type'] -match 'image/jpeg' -and $privateAsset.Headers['Cache-Control'] -match 'no-store') 'editor can preview private photo'
        Check ((Page '/Editorial/Desk/Photo/1' $anonymous).BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/account/login') 'anonymous denied editorial photo'
        $issueForm=Page '/Editorial/Desk/Create' $author
        $article=Form '/Editorial/Desk/Create' $author $issueForm @{Title='Issue article smoke';Summary='Test article summary';Body='Test article body';Kind='Article';IssueId=1}
        Check ($article.Content -match 'Issue article smoke') 'issue article draft'
        Check ((Page '/read/1' $anonymous).StatusCode -eq 404) 'draft hidden'
        $forged=Form '/Editorial/Desk/Change/1' $author $article @{transition='Approve'}
        Check ($forged.StatusCode -eq 403) 'author cannot approve'
        foreach($id in 1,2){
            $null=Form "/Editorial/Desk/Change/$id" $author (Page '/Editorial/Desk' $author) @{transition='Submit'}
            if($id -eq 2){
                $null=Form '/Editorial/Desk/RequestRevision/2' $editor (Page '/Editorial/Desk' $editor) @{Note='Please revise the summary'}
                Check ((Page '/Editorial/Desk' $author).Content -match 'Please revise the summary') 'editor revision visible'
                $edit=Form '/Editorial/Desk/Edit/2' $author (Page '/Editorial/Desk/Edit/2' $author) @{Title='Issue article smoke';Summary='Revised summary';Body='Test article body'}
                Check ($edit.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial') 'author revision saved'
                $null=Form '/Editorial/Desk/Change/2' $author (Page '/Editorial/Desk' $author) @{transition='Submit'}
            }
            $null=Form "/Editorial/Desk/Change/$id" $editor (Page '/Editorial/Desk' $editor) @{transition='Approve'}
        }
        $null=Form '/Editorial/Desk/Change/1' $editor (Page '/Editorial/Desk' $editor) @{transition='Publish'}
        Check ((Page '/news?q=Health' $anonymous).Content -match 'Health news smoke') 'published news searchable'
        $publishedPhoto=Page '/read/1/photo' $anonymous
        Check ($publishedPhoto.StatusCode -eq 200 -and $publishedPhoto.Headers['Content-Type'] -match 'image/jpeg') 'published photo available locally'
        Check ((Page '/news' $anonymous).Content -match 'class="archive-photo" src="/read/1/photo"') 'news archive renders local photo'
        Check ((Page '/read/1' $anonymous).Content -match 'Researchers review a chart') 'photo alt appears on news page'
        Check ((Page '/' $anonymous).Content -match '/read/1/photo') 'published lead uses uploaded photo'
        Check ((Page '/read/2' $anonymous).StatusCode -eq 404) 'approved issue article hidden'
        Check ((Page '/Editorial/Desk/PreviewIssue/1' $author).StatusCode -eq 403) 'author cannot access editorial issue preview'
        $null=Form '/Editorial/Desk/Create' $author (Page '/Editorial/Desk/Create' $author) @{Title='Second issue article';Summary='Second preview summary';Body='Second test body';Kind='Article';IssueId=1}
        $before=Page '/Editorial/Desk/PreviewIssue/1' $editor
        Check ($before.StatusCode -eq 200 -and $before.Content -match 'Issue article smoke[\s\S]*Second issue article' -and $before.Content -notmatch 'action="/Editorial/Desk/PublishIssue/1"') 'private preview shows initial order and blocks incomplete issue'
        $bad=Form '/Editorial/Desk/MoveIssueArticle/1' $editor $before @{articleId=1;earlier='true'}
        Check ($bad.StatusCode -eq 404) 'cannot move content from outside the issue'
        $after=Form '/Editorial/Desk/MoveIssueArticle/1' $editor $before @{articleId=3;earlier='true'}
        Check ($after.Content -match 'Second issue article[\s\S]*Issue article smoke') 'editor can reorder issue'
        Check ((Page '/issues/1' $anonymous).StatusCode -eq 404) 'issue stays private before publication'
        $null=Form '/Editorial/Desk/Change/3' $author (Page '/Editorial' $author) @{transition='Submit'}
        $null=Form '/Editorial/Desk/Change/3' $editor (Page '/Editorial' $editor) @{transition='Approve'}
        Check ((Page '/Editorial/Desk/PreviewIssue/1' $editor).Content -match 'action="/Editorial/Desk/PublishIssue/1"') 'approved preview offers publish'
        $null=Form '/Editorial/Desk/PublishIssue/1' $editor (Page '/Editorial/Desk' $editor) @{}
        Check ((Page '/issues/1' $anonymous).Content -match 'Issue article smoke') 'published issue contents'
        Check ((Page '/issues/1' $anonymous).Content -match 'Second issue article[\s\S]*Issue article smoke') 'published issue preserves reordered contents'
        Check ((Page '/Editorial/Desk/PreviewIssue/1' $editor).StatusCode -eq 404) 'preview closes after publication'
        $movePublished=Form '/Editorial/Desk/MoveIssueArticle/1' $editor (Page '/Editorial' $editor) @{articleId=3;earlier='false'}
        Check ($movePublished.StatusCode -eq 404 -and (Page '/issues/1' $anonymous).Content -match 'Second issue article[\s\S]*Issue article smoke') 'published order cannot be altered'
        Check ((Page '/issues/1/cover' $anonymous).Headers['Content-Type'] -match 'image/jpeg') 'published JPEG cover'
        Check ((Page '/issues/1/pdf' $anonymous).Headers['Content-Type'] -match 'application/pdf') 'published PDF download'
        $frontResponse=Page '/' $anonymous
        Check ($frontResponse.Headers['Content-Security-Policy'] -match "default-src 'self'") 'local-only resource policy'
        Check ($frontResponse.Content -notmatch '(?i)(src|href)\s*=\s*["''](?:https?:)?//') 'no external assets or links on home'
        $externalHost=Invoke-WebRequest "$base/" -Headers @{Host='external.invalid'} -SkipHttpErrorCheck
        Check ($externalHost.StatusCode -eq 400) 'non-local host rejected'
        $listeners=Get-NetTCPConnection -LocalPort $Port -State Listen
        Check (@($listeners).Count -ge 1 -and @($listeners | Where-Object LocalAddress -NotIn '127.0.0.1','::1').Count -eq 0) 'loopback-only listener'
        Check ((Page '/read/2' $anonymous).Content -match 'Test article body') 'published article visible'
        $draft=Form '/Editorial/Desk/Create' $author (Page '/Editorial/Desk/Create' $author) @{Title='گزارش پژوهش‌های دانشگاه';Summary='این مطلب برای بررسی نمایش فرم ثبت شده است.';Body='متن پیش‌نویس';Kind='News'}
        Check ($draft.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial') 'draft available for edit check'
        $null=Form '/Editorial/Desk/CreateIssue' $editor (Page '/Editorial/Desk/CreateIssue' $editor) @{Number=2;Title='شماره باز'}
        $editPhotoPage=Page '/Editorial/Desk/Edit/4' $author
        $editToken=[regex]::Match($editPhotoPage.Content,'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
        $editPhotoData=@{Title='گزارش پژوهش‌های دانشگاه';Summary='این مطلب برای بررسی نمایش فرم ثبت شده است.';Body='متن پیش‌نویس';Photo=Get-Item (Join-Path $web 'wwwroot/brand.png');PhotoAlt='عکس دوم';__RequestVerificationToken=$editToken}
        $edited=Invoke-WebRequest "$base/Editorial/Desk/Edit/4" -WebSession $author -Method Post -Form $editPhotoData -SkipHttpErrorCheck
        Check ($edited.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial' -and (Page '/Editorial/Desk/Photo/4' $author).Headers['Content-Type'] -match 'image/png') 'existing draft supports adding photo'
        $remove=Form '/Editorial/Desk/Edit/4' $author (Page '/Editorial/Desk/Edit/4' $author) @{Title=$editPhotoData.Title;Summary=$editPhotoData.Summary;Body=$editPhotoData.Body;RemovePhoto='true'}
        Check ($remove.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial' -and (Page '/Editorial/Desk/Photo/4' $author).StatusCode -eq 404) 'draft photo can be removed'
        $articleCategory=Form '/Editorial/Desk/Create' $author (Page '/Editorial/Desk/Create' $author) @{Title='Invalid category';Summary='Test';Body='Test';Kind='Article';IssueId=1;Category='Research'}
        Check ($articleCategory.Content -match 'validation-summary-errors') 'journal article cannot have a news category'
        $draftCategory=Form '/Editorial/Desk/Edit/4' $author (Page '/Editorial/Desk/Edit/4' $author) @{Title='Draft only';Summary='Archive hidden';Body='Draft';Category='PublicHealth'}
        Check ($draftCategory.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial') 'draft category can be edited'
        $editorDraft=Page '/Editorial/Desk/Edit/4' $author
        Check ($editorDraft.Content -match 'value="PublicHealth"[^>]*selected|selected[^>]*value="PublicHealth"') 'saved category stays selected in edit'
        foreach($id in 5..12){
            $category=if($id -eq 12){'Education'}else{'Research'}
            $response=Form '/Editorial/Desk/Create' $author (Page '/Editorial/Desk/Create' $author) @{Title="Archive lab $id";Summary="Archive summary $id";Body='Archive test body';Kind='News';Category=$category}
            Check ($response.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial') "archive draft $id"
            $null=Form "/Editorial/Desk/Change/$id" $author (Page '/Editorial' $author) @{transition='Submit'}
            $null=Form "/Editorial/Desk/Change/$id" $editor (Page '/Editorial' $editor) @{transition='Approve'}
            $null=Form "/Editorial/Desk/Change/$id" $editor (Page '/Editorial' $editor) @{transition='Publish'}
        }
        $firstPage=Page '/news?q=Archive&category=Research' $anonymous
        Check (([regex]::Matches($firstPage.Content,'<article class="archive-story">')).Count -eq 6) 'filtered archive shows six results on first page'
        Check ($firstPage.Content -notmatch 'Archive lab 12|Archive lab 5<' -and $firstPage.Content -match 'Archive lab 11') 'category filter and stable descending order'
        $next=[regex]::Match($firstPage.Content,'href="([^"]+)" rel="next"|rel="next"[^>]*href="([^"]+)"')
        Check $next.Success 'next page link rendered'
        $nextUrl=[Net.WebUtility]::HtmlDecode($next.Groups[1].Value+$next.Groups[2].Value)
        Check ($nextUrl -match 'q=Archive' -and $nextUrl -match 'category=Research' -and $nextUrl -match 'p=2') 'next page preserves filters'
        $secondPage=Page $nextUrl $anonymous
        Check (([regex]::Matches($secondPage.Content,'<article class="archive-story">')).Count -eq 1 -and $secondPage.Content -match 'Archive lab 5') 'second page has the final result'
        Check ((Page '/news?category=PublicHealth' $anonymous).Content -notmatch 'Draft only') 'unpublished category stays hidden'
        Check ((Page '/news?category=999' $anonymous).StatusCode -eq 400) 'invalid category is rejected'
        Check ((Page '/news?q=Archive&category=Research&p=2147483647' $anonymous).Content -match 'Archive lab 5') 'out-of-range page resolves to last page'
        $management = Page '/Editorial/Desk/ManageNews/1' $editor
        Check ($management.StatusCode -eq 200 -and $management.Headers['Cache-Control'] -match 'no-store') 'management is private'
        Check ((Page '/Editorial/Desk/ManageNews/1' $author).StatusCode -eq 403) 'author cannot open published management'
        $version = [Net.WebUtility]::HtmlDecode([regex]::Match($management.Content, 'name="Version" value="([^"]+)"').Groups[1].Value)
        Check (![string]::IsNullOrWhiteSpace($version)) 'form carries news version'
        $review = @{Version=$version;Title='Corrected research report';Summary='Updated archive summary';Body='Updated publication body';Reason='Corrected the report title'}
        $forbidden = Form '/Editorial/Desk/CorrectNews/1' $author (Page '/Editorial' $author) $review.Clone()
        Check ($forbidden.StatusCode -eq 403) 'author cannot correct published news'
        $correction = Form '/Editorial/Desk/CorrectNews/1' $editor $management $review.Clone()
        Check ($correction.Content -match 'Health news smoke' -and $correction.Content -match 'Corrected the report title') 'correction audit keeps previous title and reason'
        $corrected = Page '/read/1' $anonymous
        Check ($corrected.StatusCode -eq 200 -and $corrected.Content -match 'Updated publication body' -and $corrected.Content -match 'Corrected the report title') 'same public URL shows correction and note'
        Check ((Page '/news?q=Corrected' $anonymous).Content -match 'Corrected research report') 'search finds corrected title'
        $stale = $review.Clone()
        $stale.Title = 'Stale correction attempt'
        $null = Form '/Editorial/Desk/CorrectNews/1' $editor $correction $stale
        Check ((Page '/read/1' $anonymous).Content -notmatch 'Stale correction attempt') 'stale correction cannot overwrite published news'
        $pending = Page '/Editorial?status=Draft' $editor
        Check ($pending.Content -match 'Draft only' -and $pending.Content -notmatch 'Corrected research report') 'desk filter shows only the chosen status'
        $newVersion = [Net.WebUtility]::HtmlDecode([regex]::Match($correction.Content, 'name="Version" value="([^"]+)"').Groups[1].Value)
        $withdraw = @{Version=$newVersion;Reason='Internal withdrawal reason'}
        Check ((Form '/Editorial/Desk/WithdrawNews/1' $author (Page '/Editorial' $author) $withdraw.Clone()).StatusCode -eq 403) 'author cannot withdraw'
        $withdrawn = Form '/Editorial/Desk/WithdrawNews/1' $editor $correction $withdraw
        Check ($withdrawn.Content -match 'Internal withdrawal reason' -and $withdrawn.Content -notmatch 'action="/Editorial/Desk/CorrectNews/1"') 'withdrawal preserves private history and closes editing'
        Check ((Page '/read/1' $anonymous).StatusCode -eq 404 -and (Page '/read/1/photo' $anonymous).StatusCode -eq 404) 'withdrawn story and photo are private'
        Check ((Page '/news?q=Corrected' $anonymous).Content -notmatch 'Corrected research report') 'withdrawn story disappears from search'
        Check ((Page '/Editorial?status=Withdrawn' $editor).Content -match 'Corrected research report') 'withdrawn news remains in desk filter'
        Check ((Page '/issues/1' $anonymous).Content -match 'Second issue article[\s\S]*Issue article smoke') 'issue archive still preserves story order'
        $memberPassword = [Guid]::NewGuid().ToString() + 'Aa!9'
        $authorsUrl = '/Editorial/Authors'
        $createAuthorUrl = "$authorsUrl/Create"
        Check ((Page $authorsUrl $author).StatusCode -eq 403) 'author cannot manage accounts'
        $createAuthor = Page $createAuthorUrl $editor
        $newAuthor = @{UserName='phase-writer';DisplayName='Editorial Test Writer';Password=$memberPassword}
        $weak = $newAuthor.Clone()
        $weak.Password = 'weak'
        Check ((Form $createAuthorUrl $editor $createAuthor $weak).Content -match 'validation-summary-errors') 'weak author password rejected'
        $members = Form $createAuthorUrl $editor $createAuthor $newAuthor
        Check ($members.Content -match 'phase-writer' -and !$members.Content.Contains($memberPassword)) 'editor creates account without displaying password'
        Check ((Form $createAuthorUrl $editor $createAuthor $newAuthor.Clone()).Content -match 'validation-summary-errors') 'duplicate author rejected'
        $editLinks = [regex]::Matches($members.Content, 'href="(/Editorial/Authors/Edit/[^"]+)"')
        $editUrl = @($editLinks | ForEach-Object {$_.Groups[1].Value} | Where-Object { (Page $_ $editor).Content -match 'phase-writer' })[0]
        Check (![string]::IsNullOrWhiteSpace($editUrl)) 'new writer can be managed'
        $newSession = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
        $credentials = @{UserName='phase-writer';Password=$memberPassword}
        $newLogin = Form '/account/login' $newSession (Page '/account/login' $newSession) $credentials.Clone()
        Check ($newLogin.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial') 'created author can sign in'
        $newStory = @{Title='Named writer news';Summary='Author attribution test';Body='News body';Kind='News'}
        $null = Form '/Editorial/Desk/Create' $newSession (Page '/Editorial/Desk/Create' $newSession) $newStory
        $null = Form '/Editorial/Desk/Change/13' $newSession (Page '/Editorial' $newSession) @{transition='Submit'}
        $null = Form '/Editorial/Desk/Change/13' $editor (Page '/Editorial' $editor) @{transition='Approve'}
        $null = Form '/Editorial/Desk/Change/13' $editor (Page '/Editorial' $editor) @{transition='Publish'}
        Check ((Page '/read/13' $anonymous).Content -match 'Editorial Test Writer' -and (Page '/read/13' $anonymous).Content -notmatch 'phase-writer') 'published news displays the public name'
        $null = Form '/Editorial/Desk/Create' $newSession (Page '/Editorial/Desk/Create' $newSession) @{Title='Named issue article';Summary='Issue attribution test';Body='Issue article body';Kind='Article';IssueId=2}
        $null = Form '/Editorial/Desk/Change/14' $newSession (Page '/Editorial' $newSession) @{transition='Submit'}
        $null = Form '/Editorial/Desk/Change/14' $editor (Page '/Editorial' $editor) @{transition='Approve'}
        $null = Form '/Editorial/Desk/PublishIssue/2' $editor (Page '/Editorial/Desk/PreviewIssue/2' $editor) @{}
        Check ((Page '/read/14' $anonymous).Content -match 'Editorial Test Writer') 'issue article displays the public name'
        $null = Form $editUrl $editor (Page $editUrl $editor) @{DisplayName='Renamed Test Writer';Disabled='true'}
        Check ((Page '/Editorial' $newSession).BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/account/login') 'disabling revokes existing browser session'
        $disabledLogin = Form '/account/login' $newSession (Page '/account/login' $newSession) $credentials.Clone()
        Check ($disabledLogin.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/account/login') 'disabled account cannot sign in'
        Check ((Page '/read/13' $anonymous).Content -match 'Renamed Test Writer' -and (Page '/read/14' $anonymous).Content -match 'Renamed Test Writer') 'disabled author retains public attribution on both publication types'
        $null = Form $editUrl $editor (Page $editUrl $editor) @{DisplayName='Renamed Test Writer';Disabled='false'}
        $enabledLogin = Form '/account/login' $newSession (Page '/account/login' $newSession) $credentials.Clone()
        Check ($enabledLogin.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial') 'reactivated account can sign in'
        $about = Page '/about' $anonymous
        Check ($about.StatusCode -eq 200 -and $about.Content -match 'aria-current="page" href="/about"|href="/about"[^>]*aria-current="page"') 'about page marks navigation active'
        Check ($about.Content -match 'href="/contribute"' -and $about.Content -match 'href="/issues"') 'about links to contribution guidance and issues'
        $participation = Page '/contribute' $anonymous
        Check ($participation.StatusCode -eq 200 -and $participation.Content -match 'href="/account/login"' -and $participation.Content -match 'دریافت حساب نویسنده') 'public collaboration guide leads to local sign in'
        $signedInGuide = Page '/contribute' $newSession
        Check ($signedInGuide.Content -match 'href="/Editorial"') 'signed-in collaboration guide leads to the desk'
        $namedIssue = Page '/issues/2' $anonymous
        Check ($namedIssue.Content -match 'Named issue article' -and $namedIssue.Content -match 'Renamed Test Writer' -and $namedIssue.Content -match '<time datetime=') 'issue lists authors and publication date'
        Check ((Page '/read/14' $anonymous).Content -match 'href="/issues/2"') 'article links back to its issue'
        Check ((Page '/issues' $anonymous).Content -match '<time datetime=') 'issue archive shows release dates'
        Check ((Page '/' $anonymous).Content -match 'href="/contact"') 'public footer points to the contact form'
        Check ((Page '/contribute' $anonymous).Content -match 'href="/submit"') 'contribution page points to manuscript submission'
        Check ((Page '/Editorial' $editor).Content -match 'href="/Editorial/Intake/Messages"') 'editorial desk preserves the contact inbox URL'
        $contact = Page '/contact' $anonymous
        Check ($contact.Content -notmatch 'style="display:none"') 'valid public form avoids inline validation styles'
        $invalidContact = Form '/contact' $anonymous $contact @{Name='';Email='';Subject='';Body=''}
        Check ($invalidContact.Content -match 'validation-summary-errors' -and [Net.WebUtility]::HtmlDecode($invalidContact.Content) -match 'موضوع پیام را وارد کنید') 'invalid contact shows clear Persian errors'
        $contactReceipt = Form '/contact' $anonymous $contact @{Name='Test reader';Email='reader@example.test';Subject='Local contact check';Body='A private message'}
        $contactTrack = $contactReceipt.BaseResponse.RequestMessage.RequestUri.AbsolutePath
        Check ($contactTrack -match '^/contact/track/[0-9a-f-]{36}$') 'contact gives private tracking URL'
        Check ($contactReceipt.Content -match 'در انتظار پاسخ' -and $contactReceipt.Content -notmatch 'reader@example.test|A private message') 'private receipt shows waiting status and omits contact details'
        Check ($contactReceipt.Headers['Cache-Control'] -match 'no-store' -and $contactReceipt.Headers['Referrer-Policy'] -eq 'no-referrer') 'tracking prevents caching and referrer leakage'
        Check ((Page "/contact/track/$([guid]::NewGuid())" $anonymous).StatusCode -eq 404) 'unknown contact token rejected'
        Check ((Page '/Editorial/Desk' $editor).Content -match 'badge text-bg-primary">1 خوانده‌نشده') 'editor sees local unread notification'
        Check ((Page '/Editorial/Intake/Messages' $author).StatusCode -eq 403) 'contact access restricted'
        $blockedReply = Form '/Editorial/Intake/Reply/1' $author (Page '/Editorial/Desk' $author) @{Text='Not allowed'}
        Check ($blockedReply.StatusCode -eq 403) 'author cannot reply to contact'
        $pendingReport=Page $reportPath $editor
        Check ($pendingReport.Content -match 'id="report-unread">1</dd>' -and $pendingReport.Content -match 'id="report-awaiting-reply">1</dd>' -and $pendingReport.Content -notmatch 'reader@example.test|A private message') 'report aggregates unread and awaiting contact without private content'
        $inbox = Page '/Editorial/Intake/Messages' $editor
        Check ($inbox.Content -match 'Local contact check') 'editor sees public contact submission'
        $read = Form '/Editorial/Intake/MarkRead/1' $editor $inbox @{}
        Check ($read.Content -notmatch 'action="/Editorial/Intake/MarkRead/1"') 'message marked read'
        Check ((Page '/Editorial/Desk' $editor).Content -notmatch 'badge text-bg-primary">1 خوانده‌نشده') 'unread indicator clears'
        $emptyReply = Form '/Editorial/Intake/Reply/1' $editor $read @{Text='   '}
        Check ($emptyReply.StatusCode -eq 400) 'blank contact reply rejected'
        $reply = Form '/Editorial/Intake/Reply/1' $editor $read @{Text='Local reply <strong>fixture</strong>'}
        Check ($reply.Content -match 'Local reply &lt;strong&gt;fixture&lt;/strong&gt;') 'editor sees saved reply'
        $freshVisitor = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
        $answer = Page $contactTrack $freshVisitor
        Check ($answer.Content -match 'Local reply &lt;strong&gt;fixture&lt;/strong&gt;' -and $answer.Content -notmatch 'در انتظار پاسخ') 'private contact response is available in a fresh session and HTML encoded'
        $duplicateReply = Form '/Editorial/Intake/Reply/1' $editor $inbox @{Text='Replacement reply'}
        Check ([Net.WebUtility]::HtmlDecode($duplicateReply.Content) -match 'قبلا پاسخ ثبت شده است') 'duplicate reply reports an existing response'
        $answeredReport=Page $reportPath $editor
        Check ($answeredReport.Content -match 'id="report-unread">0</dd>' -and $answeredReport.Content -match 'id="report-awaiting-reply">0</dd>' -and $answeredReport.Content -match 'id="report-replied">1</dd>') 'report updates when a contact receives an answer'
        $originalAnswer = Page $contactTrack $freshVisitor
        Check ($originalAnswer.Content -match 'Local reply &lt;strong&gt;fixture&lt;/strong&gt;' -and $originalAnswer.Content -notmatch 'Replacement reply') 'duplicate reply preserves original response'
        $form = Page '/submit' $anonymous
        $payload = @{Name='Independent Researcher';Email='researcher@example.test';Title='Peer review fixture';Summary='Public summary';Body='Initial manuscript body';References="Citation one`nCitation two"}
        $tracking = Form '/submit' $anonymous $form $payload
        $track = $tracking.BaseResponse.RequestMessage.RequestUri.AbsolutePath
        Check ($track -match '^/submission/[0-9a-f-]{36}$' -and $tracking.Content -notmatch 'researcher@example.test') 'private submission tracking'
        $reviewPassword = [Guid]::NewGuid().ToString() + 'Aa!9'
        $null = Form '/Editorial/Authors/Create' $editor (Page '/Editorial/Authors/Create' $editor) @{
            UserName='phase-reviewer'; DisplayName='Phase Reviewer'; Password=$reviewPassword; Role='Reviewer'
        }
        $reviewSession=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
        $reviewLogin=Form '/account/login' $reviewSession (Page '/account/login' $reviewSession) @{UserName='phase-reviewer';Password=$reviewPassword}
        Check ($reviewLogin.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial/Intake') 'independent reviewer opens review queue'
        Check ((Page '/Editorial/Desk/Create' $reviewSession).StatusCode -eq 403 -and (Page '/Editorial/Authors' $reviewSession).StatusCode -eq 403) 'reviewer cannot create publications or manage team'
        $due = (Get-Date).AddDays(3).ToString('yyyy-MM-dd')
        $past = (Get-Date).AddDays(-3).ToString('yyyy-MM-dd')
        $review='/Editorial/Intake/Submission/1'
        Check ((Page $review $author).StatusCode -eq 404) 'unassigned writer cannot view manuscript'
        $reviewPage=Page $review $editor
        $reviewer=[regex]::Match($reviewPage.Content, '<option value="([^"]+)">Phase Reviewer</option>').Groups[1].Value
        Check ($reviewer.Length -gt 0) 'editor can choose reviewer'
        Check ($reviewPage.Content -notmatch '>check-author</option>') 'regular authors are absent from new assignments'
        $null=Form '/Editorial/Intake/Assign/1' $editor $reviewPage @{Reviewer=$reviewer;DueOn=$past}
        Check ((Page $review $reviewSession).StatusCode -eq 404) 'expired deadline cannot be assigned'
        $null=Form '/Editorial/Intake/Assign/1' $editor $reviewPage @{Reviewer=$reviewer;DueOn=$due}
        $assigned=Page $review $reviewSession
        Check ($assigned.Content.Contains($due)) 'assigned reviewer sees deadline'
        Invoke-TestSql $db "UPDATE DeskSubmissions SET ReviewDueOn='$past' WHERE Id=1;"
        Check ((Page $reportPath $editor).Content -match 'id="report-overdue">1</dd>' -and (Page $reportPath $reviewSession).StatusCode -eq 403) 'report counts overdue review and excludes reviewer access'
        Check ((Page '/Editorial/Intake' $reviewSession).Content -match 'class="text-danger"') 'overdue assignment is marked in the queue'
        $null=Form '/Editorial/Intake/Assign/1' $editor (Page $review $editor) @{Reviewer=$reviewer;DueOn=$due}
        Check ($assigned.Content -match 'Initial manuscript' -and $assigned.Content -notmatch 'researcher@example.test') 'assigned reviewer sees manuscript without contact email'
        Check ((Page $review $newSession).StatusCode -eq 404) 'other writer cannot see assigned manuscript'
        $null=Form '/Editorial/Intake/Review/1' $reviewSession $assigned @{Recommendation='Revise';Note='Clarify the method'}
        $null=Form '/Editorial/Intake/RequestRevision/1' $editor (Page $review $editor) @{Note='Please clarify your method'}
        $revision=Page $track $anonymous
        Check ($revision.Content -match 'Please clarify your method' -and $revision.Content -match 'name="References"') 'tracking offers resubmission'
        $null=Form "$track/revise" $anonymous $revision @{Title=$payload.Title;Summary=$payload.Summary;Body='Uncommon searchable words in manuscript';References=$payload.References}
        Check ((Page $review $reviewSession).StatusCode -eq 404) 'revision returns to editorial queue'
        $history = Page $review $editor
        Check ($history.Content -match 'id="round-history"' -and $history.Content -match 'Initial manuscript body' -and $history.Content -match 'Clarify the method' -and $history.Content -match 'Please clarify your method' -and $history.Content -match 'Phase Reviewer') 'editor sees previous manuscript, reviewer and decision'
        Check ($history.Content -match 'Uncommon searchable words in manuscript' -and $history.Content -match 'Citation one') 'previous and current versions coexist'
        Check ((Page $track $anonymous).Content -notmatch 'Initial manuscript body|Clarify the method|round-history') 'private history is hidden from tracking visitors'
        $null = Form "$track/revise" $anonymous $revision @{Title='Duplicate revision';Summary='Test';Body='Test'}
        $afterRepeat = Page $review $editor
        Check (([regex]::Matches($afterRepeat.Content, '<details class="listed">')).Count -eq 1 -and $afterRepeat.Content -notmatch 'Duplicate revision') 'retry cannot overwrite or duplicate round history'
        $null=Form '/Editorial/Intake/Assign/1' $editor (Page $review $editor) @{Reviewer=$reviewer;DueOn=$due}
        Check ((Page $review $reviewSession).Content -notmatch 'round-history|Initial manuscript body') 'assigned reviewer sees only current round'
        $null=Form '/Editorial/Intake/Review/1' $reviewSession (Page $review $reviewSession) @{Recommendation='Accept';Note='Method is now clear'}
        $null=Form '/Editorial/Desk/CreateIssue' $editor (Page '/Editorial/Desk/CreateIssue' $editor) @{Number=3;Title='Peer Reviewed Issue'}
        $null=Form '/Editorial/Intake/Decide/1' $editor (Page $review $editor) @{Accept='true';IssueId=3;Note='Accepted for the next issue'}
        Check ((Page $track $anonymous).Content -match 'Accepted for the next issue') 'tracking shows acceptance'
        Check ((Page '/article-search?q=Uncommon' $anonymous).Content -notmatch 'Peer review fixture') 'article search excludes unpublished manuscripts'
        $null=Form '/Editorial/Desk/Change/15' $editor (Page '/Editorial' $editor) @{transition='Submit'}
        $null=Form '/Editorial/Desk/Change/15' $editor (Page '/Editorial' $editor) @{transition='Approve'}
        $null=Form '/Editorial/Desk/PublishIssue/3' $editor (Page '/Editorial/Desk/PreviewIssue/3' $editor) @{}
        $published=Page '/read/15' $anonymous
        Check ($published.StatusCode -eq 200 -and $published.Content -match 'Independent Researcher' -and $published.Content -match '<li>Citation one</li>' -and $published.Content -match '<li>Citation two</li>') 'publication retains external author and individual references'
        $archive = Page '/issues' $anonymous
        $articleSearchLink = [regex]::Match($archive.Content, '<a[^>]+href="([^"]+)"[^>]*>جستجو در مطالب شماره‌ها').Groups[1].Value
        Check ($articleSearchLink -eq '/article-search') 'archive links to article search'
        $articleSearch = Page $articleSearchLink $anonymous
        Check ($articleSearch.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/article-search' -and
            $articleSearch.Content -match '<form[^>]+action="/article-search"' -and
            $articleSearch.Content -match '<a[^>]+aria-current="page"[^>]+href="/issues"' -and
            $articleSearch.Content -notmatch '<a[^>]+aria-current="page"[^>]+href="/about"') 'article search opens its form and stays in archive navigation'
        $result=Page "${articleSearchLink}?q=Uncommon" $anonymous
        Check ($result.Content -match 'Peer review fixture' -and $result.Content -match 'href="/issues/3"') 'body-only search finds published article and issue'
        foreach ($index in 1..2) {
            $null=Form '/Editorial/Desk/Create' $author (Page '/Editorial/Desk/Create' $author) @{
                Title="Archive queue draft $index"; Summary='Extra queue item'; Body='Queue test'; Kind='News'
            }
        }
        $editorDesk=Page '/Editorial' $editor
        Check ($editorDesk.Content -match 'class="editorial-topbar-actions"' -and $editorDesk.Content -match 'action="/Account/Logout"' -and $editorDesk.Content -match 'href="/"') 'desk exposes public site and logout in topbar'
        $inboxNavigation=Page '/Editorial/Intake/Messages' $editor
        Check ($inboxNavigation.Content -match 'class="editorial-topbar-actions"' -and $inboxNavigation.Content -match 'action="/Account/Logout"') 'long inbox retains topbar actions'
        $newsArchive=Page '/Editorial/PublishedNews' $editor
        Check ($newsArchive.StatusCode -eq 200 -and $newsArchive.Content -match 'خبرهای منتشرشده' -and $newsArchive.Content -notmatch 'Issue article smoke') 'published news has editor-only page and excludes issue articles'
        Check ((Page '/Editorial/PublishedNews' $author).StatusCode -eq 403 -and (Page '/Editorial/PublishedNews' $reviewSession).StatusCode -eq 403) 'news archive denies non-editors'
        Check ((Page '/Editorial/PublishedNews?status=Draft' $editor).StatusCode -eq 400) 'news archive rejects active-work status'
        $withdrawnArchive=Page '/Editorial/PublishedNews?status=Withdrawn' $editor
        Check ($withdrawnArchive.Content -match 'Corrected research report' -and $withdrawnArchive.Content -notmatch 'Archive lab 5') 'news archive filters withdrawn status independently'
        $openIssues=Page '/Editorial/Issues' $editor
        Check ($openIssues.StatusCode -eq 200 -and $openIssues.Content -match 'شماره‌های نشریه' -and $openIssues.Content -match 'شماره جدید') 'open issues have a separate page'
        Check ((Page '/Editorial/Issues' $author).StatusCode -eq 403 -and $editorDesk.Content -notmatch 'id="open-issues-heading"') 'open issues are editor-only and absent from desk'
        Check ($editorDesk.Content -notmatch 'Archive lab 1' -and (Page '/Editorial?status=Published' $editor).Content -match 'Archive lab 1') 'desk defaults to active work while explicit published filter remains available'
        $queueAuthor=[regex]::Match($editorDesk.Content, '<option value="([^"]+)">check-author</option>').Groups[1].Value
        Check ($queueAuthor.Length -gt 0) 'editor can select a desk author'
        $filteredDesk=Page "/Editorial?q=Archive&author=$queueAuthor&status=Published" $editor
        Check (([regex]::Matches($filteredDesk.Content, '<article class="desk-row editorial-queue-item">')).Count -eq 8 -and $filteredDesk.Content -notmatch 'rel="next"') 'desk explicit published filter finds archived news'
        $filteredDesk=Page "/Editorial?q=Archive&author=$queueAuthor&status=Draft" $editor
        Check ($filteredDesk.Content -match 'Archive queue draft 1' -and $filteredDesk.Content -match 'Archive queue draft 2' -and $filteredDesk.Content -notmatch 'Archive lab 5') 'desk explicit draft filter finds active work'
        $filteredDesk=Page "/Editorial/PublishedNews?q=Archive" $editor
        Check (([regex]::Matches($filteredDesk.Content, '<article class="desk-row editorial-queue-item">')).Count -eq 8) 'news archive filters published news on server'
        Check ((Page '/Editorial/PublishedNews?q=Archive&p=999' $editor).Content -match 'Archive lab') 'news archive clamps out-of-range pagination'
        $filteredDesk=Page "/Editorial?q=Archive&author=$queueAuthor&status=Published&p=2" $editor
        Check ($filteredDesk.Content -notmatch 'rel="next"') 'out-of-range published desk page is clamped'
        $filteredDesk=Page "/Editorial?q=Archive&author=$queueAuthor&status=Published" $editor
        # Published-only results fit one page; queue pagination is exercised below with draft fixtures.
        Check ((Page "/Editorial?q=Peer&author=$queueAuthor" $author).Content -notmatch 'Peer review fixture') 'author queue stays scoped to own work'
        $assigned=Page "/Editorial/Intake?q=Peer&status=Accepted&reviewer=$reviewer" $editor
        Check ($assigned.Content -match 'Peer review fixture' -and $assigned.Content -match 'Phase Reviewer') 'intake combines title status and reviewer'
        Check ((Page '/Editorial/Intake?q=Peer&reviewer=unassigned' $editor).Content -notmatch 'Peer review fixture') 'unassigned filter excludes assigned article'
        foreach ($index in 1..11) {
            $null=Form '/submit' $anonymous (Page '/submit' $anonymous) @{
                Name='Queue writer'; Email='queue@example.test'; Title="Queue manuscript $index";
                Summary='Queue test summary'; Body='Queue test body'
            }
        }
        $intakeQueue=Page '/Editorial/Intake?q=Queue&status=Received&reviewer=unassigned' $editor
        Check (([regex]::Matches($intakeQueue.Content, '<article class="listed editorial-queue-item">')).Count -eq 10) 'intake queue paginates filtered results'
        $intakeNext=[regex]::Match($intakeQueue.Content, 'rel="next"[^>]*href="([^"]+)"|href="([^"]+)" rel="next"')
        $intakeNextUrl=[Net.WebUtility]::HtmlDecode($intakeNext.Groups[1].Value+$intakeNext.Groups[2].Value)
        Check ($intakeNextUrl -match 'q=Queue' -and $intakeNextUrl -match 'status=Received' -and $intakeNextUrl -match 'reviewer=unassigned' -and $intakeNextUrl -match 'p=2') 'intake pagination preserves all filters'
        Check (([regex]::Matches((Page $intakeNextUrl $editor).Content, '<article class="listed editorial-queue-item">')).Count -eq 1) 'intake next page has the remaining match'
        Check ((Page '/Editorial/Intake?q=Queue&reviewer=unassigned' $reviewSession).Content -notmatch 'Queue manuscript') 'reviewer cannot enumerate unassigned submissions'
        $otherDesk = Page '/Editorial' $newSession
        Check ((Page '/Editorial/Desk/Edit/16' $newSession).StatusCode -eq 403) 'author cannot open another author draft by ID'
        $foreignEdit = Form '/Editorial/Desk/Edit/16' $newSession $otherDesk @{
            Title='Unauthorized replacement'; Summary='Changes by another author'; Body='Forbidden changes'
        }
        Check ($foreignEdit.StatusCode -eq 403 -and (Page '/Editorial/Desk/Edit/16' $author).Content -match 'Archive queue draft 1') 'author cannot modify another author draft by ID'
        $zoneCulture = [Globalization.CultureInfo]::InvariantCulture
        $tomorrow = (Get-Date).AddDays(1).ToString("yyyy-MM-dd'T'HH:mm", $zoneCulture)
        $later = (Get-Date).AddDays(2).ToString("yyyy-MM-dd'T'HH:mm", $zoneCulture)
        $past = (Get-Date).AddDays(-1).ToString("yyyy-MM-dd'T'HH:mm", $zoneCulture)
        $newsEdit = '/Editorial/Schedule/Edit/16?kind=News'
        $newsSave = '/Editorial/Schedule/Save/16?kind=News'
        Check ((Page $newsEdit $editor).StatusCode -eq 400) 'draft news cannot be scheduled'
        foreach ($id in 16..17) {
            $null=Form "/Editorial/Desk/Change/$id" $author (Page '/Editorial' $author) @{transition='Submit'}
            $null=Form "/Editorial/Desk/Change/$id" $editor (Page '/Editorial' $editor) @{transition='Approve'}
        }
        Check ((Page $newsEdit $author).StatusCode -eq 403) 'author cannot open schedule'
        Check ((Page $newsEdit $reviewSession).StatusCode -eq 403) 'reviewer cannot open schedule'
        $scheduleForm = Page $newsEdit $editor
        Check ($scheduleForm.Content -match 'type="datetime-local"') 'editor can open schedule form'
        $deniedSave = Form $newsSave $author (Page '/Editorial' $author) @{localTime=$tomorrow}
        Check ($deniedSave.StatusCode -eq 403) 'author cannot alter schedule'
        $invalidSchedule = Form $newsSave $editor $scheduleForm @{localTime='invalid'}
        Check ($invalidSchedule.StatusCode -eq 400) 'invalid schedule date rejected'
        $earlySchedule = Form $newsSave $editor $scheduleForm @{localTime='0001-01-01T00:00'}
        Check ($earlySchedule.StatusCode -eq 200 -and [Net.WebUtility]::HtmlDecode($earlySchedule.Content) -match 'زمان انتشار باید در آینده باشد') 'earliest supported date is rejected without overflow'
        $pastSchedule = Form $newsSave $editor $scheduleForm @{localTime=$past}
        Check ([Net.WebUtility]::HtmlDecode($pastSchedule.Content) -match 'زمان انتشار باید در آینده باشد') 'past schedule rejected'
        $null = Form $newsSave $editor $scheduleForm @{localTime=$tomorrow}
        $scheduled = Page $newsEdit $editor
        Check ($scheduled.Content -match [regex]::Escape($tomorrow) -and (Page '/read/16' $anonymous).StatusCode -eq 404) 'future news is saved and hidden'
        $null = Form $newsSave $editor $scheduled @{localTime=$later}
        $rescheduled = Page $newsEdit $editor
        Check ($rescheduled.Content -match [regex]::Escape($later)) 'editor can reschedule news'
        $null = Form '/Editorial/Schedule/Cancel/16?kind=News' $editor $rescheduled @{}
        Check ((Page $newsEdit $editor).Content -notmatch 'Schedule/Cancel' -and (Page '/read/16' $anonymous).StatusCode -eq 404) 'cancelled news remains private'
        $null = Form '/Editorial/Schedule/Save/17?kind=News' $editor (Page '/Editorial/Schedule/Edit/17?kind=News' $editor) @{localTime=$tomorrow}
        $null = Form '/Editorial/Desk/CreateIssue' $editor (Page '/Editorial/Desk/CreateIssue' $editor) @{Number=4;Title='Scheduled issue fixture'}
        $issueEdit='/Editorial/Schedule/Edit/4?kind=Issue'
        $issueSave='/Editorial/Schedule/Save/4?kind=Issue'
        $incomplete = Form $issueSave $editor (Page '/Editorial' $editor) @{localTime=$tomorrow}
        Check ($incomplete.StatusCode -eq 400) 'empty issue cannot be scheduled'
        $article=@{Title='Scheduled article fixture';Summary='Issue scheduling';Body='Private until scheduled release';Kind='Article';IssueId=4}
        $null=Form '/Editorial/Desk/Create' $author (Page '/Editorial/Desk/Create' $author) $article
        $unapproved = Form $issueSave $editor (Page '/Editorial' $editor) @{localTime=$tomorrow}
        Check ($unapproved.StatusCode -eq 400) 'issue with an unapproved article cannot be scheduled'
        $null=Form '/Editorial/Desk/Change/18' $author (Page '/Editorial' $author) @{transition='Submit'}
        $null=Form '/Editorial/Desk/Change/18' $editor (Page '/Editorial' $editor) @{transition='Approve'}
        $null=Form $issueSave $editor (Page $issueEdit $editor) @{localTime=$tomorrow}
        Check ((Page $issueEdit $editor).Content -match [regex]::Escape($tomorrow)) 'approved issue can be scheduled'
        Check ((Page '/issues/4' $anonymous).StatusCode -eq 404 -and (Page '/read/18' $anonymous).StatusCode -eq 404) 'scheduled issue and article remain private before release'
        $extra = Form '/Editorial/Desk/Create' $author (Page '/Editorial/Desk/Create' $author) $article
        Check ($extra.Content -match 'validation-summary-errors') 'cannot add new drafts to scheduled issue'
        $scheduledReport=Page $reportPath $editor
        Check ($scheduledReport.Content -match 'id="report-scheduled-news">1</dd>' -and $scheduledReport.Content -match 'id="report-scheduled-issues">1</dd>' -and $scheduledReport.Content -match 'Scheduled issue fixture' -and $scheduledReport.Content -match 'Archive queue draft 2') 'report counts both release types and links scheduled items'
        Check ($scheduledReport.Content -match 'href="/issues"' -and $scheduledReport.Content -match 'status=Assigned') 'report links to real archive and filtered queue'
        Stop-Process -Id $server.Id
        $server.WaitForExit()
        Invoke-TestSql $db "UPDATE Publications SET ScheduledAt=DATEADD(minute,-1,SYSDATETIMEOFFSET()) WHERE Id=17 AND ScheduledAt IS NOT NULL; UPDATE Issues SET ScheduledAt=DATEADD(minute,-1,SYSDATETIMEOFFSET()) WHERE Id=4 AND ScheduledAt IS NOT NULL;"
        $server=Start-Process dotnet -ArgumentList ('"'+$dll+'"') -PassThru -WindowStyle Hidden -RedirectStandardOutput "$scratch/restart.out" -RedirectStandardError "$scratch/restart.err"
        $released=$false
        for($attempt=0;$attempt -lt 50;$attempt++){
            try {
                $released=(Page '/read/17' $anonymous).StatusCode -eq 200 -and (Page '/issues/4' $anonymous).StatusCode -eq 200
                if($released){break}
            } catch [System.Net.Http.HttpRequestException] { }
            Start-Sleep -Milliseconds 300
        }
        $releasedReport=Page $reportPath $editor
        Check ($releasedReport.Content -match 'id="report-published-issues">4</dd>' -and $releasedReport.Content -match 'id="report-scheduled-issues">0</dd>' -and $releasedReport.Content -match 'id="report-scheduled-news">0</dd>') 'report reflects completed scheduled releases'
        Check ($released -and (Page '/read/18' $anonymous).StatusCode -eq 200) 'worker releases overdue news and complete issue after restart'
        Check ((Page '/read/16' $anonymous).StatusCode -eq 404) 'cancelled news remains private after worker restart'
        Check ((Page '/news?q=Archive+queue+draft+2' $anonymous).Content -match 'Archive queue draft 2') 'scheduled news appears in public search'
        Invoke-TestSql $db "WITH numbers AS (SELECT TOP (101) ROW_NUMBER() OVER (ORDER BY object_id) AS n FROM sys.all_objects) INSERT dbo.ContactMessages (Name, Email, Subject, Body, Received, ReadAt, TrackingToken) SELECT 'Inbox visitor', 'inbox@example.test', CONCAT('Inbox fixture ', n, '.'), 'Test text', SYSDATETIMEOFFSET(), CASE WHEN n > 1 THEN SYSDATETIMEOFFSET() END, NEWID() FROM numbers ORDER BY n;"
        $inboxPath='/Editorial/Intake/Messages'
        $firstInbox=Page $inboxPath $editor
        Check (([regex]::Matches($firstInbox.Content, '<article class="listed editorial-message">')).Count -eq 10 -and $firstInbox.Content -match 'rel="next"' -and $firstInbox.Content -notmatch 'rel="prev"') 'inbox shows ten messages and a next page'
        $unreadIndex=$firstInbox.Content.IndexOf('Inbox fixture 1.')
        $newestIndex=$firstInbox.Content.IndexOf('Inbox fixture 101.')
        Check ($unreadIndex -ge 0 -and $newestIndex -gt $unreadIndex) 'unread messages stay ahead of newer read messages'
        $lastInbox=Page "${inboxPath}?p=11" $editor
        Check (([regex]::Matches($lastInbox.Content, '<article class="listed editorial-message">')).Count -eq 2 -and $lastInbox.Content -match 'Local contact check' -and $lastInbox.Content -match 'rel="prev"' -and $lastInbox.Content -notmatch 'rel="next"') 'inbox reaches messages beyond the former hundred-message limit'
        $clampedInbox=Page "${inboxPath}?p=999" $editor
        Check ($clampedInbox.Content -match 'صفحه 11 از 11') 'inbox clamps out-of-range pages'
        Check ((Page "${inboxPath}?p=invalid" $editor).StatusCode -eq 400 -and (Page "${inboxPath}?p=11" $author).StatusCode -eq 403) 'inbox rejects malformed pages and preserves editor access'
        $replyLink=[regex]::Match($lastInbox.Content, 'action="(/Editorial/Intake/Reply/\d+\?p=11)"').Groups[1].Value
        Check ($replyLink.Length -gt 0) 'reply form carries the inbox page'
        $replyFromLast=Form $replyLink $editor $lastInbox @{Text='Reply on page eleven'}
        Check ($replyFromLast.BaseResponse.RequestMessage.RequestUri.Query -eq '?p=11' -and $replyFromLast.Content -match 'Reply on page eleven') 'reply keeps the editor on the current inbox page'

        Invoke-TestSql $db "WITH nextUnread AS (SELECT TOP (12) ReadAt FROM dbo.ContactMessages WHERE Subject LIKE 'Inbox fixture %' AND RepliedAt IS NULL ORDER BY Id DESC) UPDATE nextUnread SET ReadAt=NULL;"
        $secondInbox=Page "${inboxPath}?p=2" $editor
        $readLink=[regex]::Match($secondInbox.Content, 'action="(/Editorial/Intake/MarkRead/\d+\?p=2)"').Groups[1].Value
        Check ($readLink.Length -gt 0) 'mark-read form carries the inbox page'
        $readFromSecond=Form $readLink $editor $secondInbox @{}
        Check ($readFromSecond.BaseResponse.RequestMessage.RequestUri.Query -eq '?p=2' -and !$readFromSecond.Content.Contains($readLink)) 'marking a message read keeps the current inbox page'

        if ($VerifyRecovery) {
            $databaseScript=Join-Path $root 'scripts/JournalDatabase.ps1'
            $recoveryBackup=& $databaseScript -BackupDatabase $db
            Check ($recoveryBackup.Verified -and $recoveryBackup.Path.EndsWith('.bak')) 'backup checksum verification'
            $restored=& $databaseScript -RestoreFrom $recoveryBackup.Path -TargetDatabase $restoreTestDatabase
            Check ($restored.Verified -and $restored.Database -eq $restoreTestDatabase) 'restore and DBCC verification'

            $existingTargetRejected=$false
            try {
                $null=& $databaseScript -RestoreFrom $recoveryBackup.Path -TargetDatabase $restoreTestDatabase 2>$null
            } catch [System.Management.Automation.NativeCommandExitException] {
                $existingTargetRejected=$true
            }
            Check $existingTargetRejected 'restore refuses an existing target'

            $sourcePhoto=Page '/Editorial/Desk/Photo/1' $editor
            $sourcePdf=Page '/issues/1/pdf' $anonymous
            Stop-Process -Id $server.Id
            $server.WaitForExit()
            $env:ConnectionStrings__Journal="Server=$SqlServer;Database=$restoreTestDatabase;Integrated Security=True;TrustServerCertificate=True"
            $server=Start-Process dotnet -ArgumentList ('"'+$dll+'"') -PassThru -WindowStyle Hidden -RedirectStandardOutput "$scratch/restored.out" -RedirectStandardError "$scratch/restored.err"
            $reader=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
            $copyReady=$false
            for($attempt=0;$attempt -lt 50;$attempt++){
                try {
                    $copyReady=(Page '/' $reader).StatusCode -eq 200
                    if($copyReady){break}
                } catch [System.Net.Http.HttpRequestException] { }
                Start-Sleep -Milliseconds 300
            }
            Check $copyReady 'website boots against restored database'
            $restoredEditor=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
            $login=Form '/account/login' $restoredEditor (Page '/account/login' $restoredEditor) @{UserName='check-editor';Password=$pass}
            Check ($login.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/Editorial' -and (Page $reportPath $restoredEditor).StatusCode -eq 200) 'restored Identity account retains editor permissions'
            Check ((Page $contactTrack $reader).Content -match 'Local reply &lt;strong&gt;fixture&lt;/strong&gt;') 'restored contact tracking and reply'
            Check ((Page $review $restoredEditor).Content -match 'id="round-history"') 'restored manuscript review history'
            $restoredPhoto=Page '/Editorial/Desk/Photo/1' $restoredEditor
            $restoredPdf=Page '/issues/1/pdf' $reader
            Check ($sourcePhoto.StatusCode -eq 200 -and $restoredPhoto.StatusCode -eq 200 -and
                [Convert]::ToBase64String($sourcePhoto.RawContentStream.ToArray()) -ceq [Convert]::ToBase64String($restoredPhoto.RawContentStream.ToArray())) 'restored photo matches original bytes'
            Check ($sourcePdf.StatusCode -eq 200 -and $restoredPdf.StatusCode -eq 200 -and
                [Convert]::ToBase64String($sourcePdf.RawContentStream.ToArray()) -ceq [Convert]::ToBase64String($restoredPdf.RawContentStream.ToArray())) 'restored PDF matches original bytes'
        }
    } finally { if(!$server.HasExited){Stop-Process -Id $server.Id} }
} finally {
    Pop-Location
    if ($VerifyRecovery -and $restoreTestDatabase -match '\AMedicalJournal_Restore_Check_[a-f0-9]{32}\z') {
        Invoke-TestSql master "IF DB_ID(N'$restoreTestDatabase') IS NOT NULL BEGIN ALTER DATABASE [$restoreTestDatabase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$restoreTestDatabase]; END;"
    }
    if ($recoveryBackup -and (Split-Path -Leaf $recoveryBackup.Path) -like "${db}_*.bak") {
        Remove-Item -LiteralPath $recoveryBackup.Path
    }
    if($db -match '^MedicalJournal_Check_[0-9a-f]{32}$'){
        Invoke-TestSql master "IF DB_ID(N'$db') IS NOT NULL BEGIN ALTER DATABASE [$db] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$db]; END;"
    }
}
