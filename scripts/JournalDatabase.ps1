#Requires -Version 7.0
[CmdletBinding(DefaultParameterSetName = 'Backup')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Backup')]
    [ValidatePattern('\A[A-Za-z][A-Za-z0-9_]{0,79}\z')]
    [string]$BackupDatabase,

    [Parameter(ParameterSetName = 'Backup')]
    [string]$BackupDirectory,

    [Parameter(Mandatory, ParameterSetName = 'Restore')]
    [string]$RestoreFrom,

    [Parameter(ParameterSetName = 'Restore')]
    [ValidatePattern('\AMedicalJournal_Restore_[A-Za-z0-9_]{1,60}\z')]
    [string]$TargetDatabase = ('MedicalJournal_Restore_' + [guid]::NewGuid().ToString('N')),

    [ValidatePattern('\Alocalhost(?:\\[A-Za-z][A-Za-z0-9_]{0,15})?\z')]
    [string]$Server = 'localhost'
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

function SqlLiteral([string]$Value) {
    "N'" + $Value.Replace("'", "''") + "'"
}

function Invoke-JournalSql([string]$Query) {
    & sqlcmd -S $Server -d master -E -C -b -I -x -r 1 -h -1 -W -w 65535 -s '|' -Q "SET NOCOUNT ON; $Query"
}

function LocalPath([string]$Value) {
    if ($Value -notmatch '\A[A-Za-z]:[\\/]' -or $Value.Substring(2).Contains(':') -or
        $Value.IndexOfAny([IO.Path]::GetInvalidPathChars()) -ge 0 -or $Value -match '[*?\r\n]') {
        throw 'Use an absolute local Windows drive path.'
    }

    [IO.Path]::GetFullPath($Value)
}

function InstancePath([string]$Property) {
    $value = Invoke-JournalSql "SELECT CONVERT(nvarchar(4000), SERVERPROPERTY('$Property'));"
    LocalPath ("$value".Trim())
}

if ($PSCmdlet.ParameterSetName -eq 'Backup') {
    $folder = if ($BackupDirectory) { LocalPath $BackupDirectory } else { InstancePath 'InstanceDefaultBackupPath' }
    $stamp = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')
    $filePath = Join-Path $folder "${BackupDatabase}_${stamp}_$([guid]::NewGuid().ToString('N')).bak"
    $disk = SqlLiteral $filePath
    $source = SqlLiteral $BackupDatabase
    $null = Invoke-JournalSql @"
IF DB_ID($source) IS NULL OR OBJECT_ID($source + N'.dbo.Publications', N'U') IS NULL
    THROW 50000, 'Source is not an accessible journal database.', 1;
BACKUP DATABASE [$BackupDatabase] TO DISK = $disk WITH COPY_ONLY, CHECKSUM;
RESTORE VERIFYONLY FROM DISK = $disk WITH CHECKSUM;
"@
    [pscustomobject]@{ Database = $BackupDatabase; Path = $filePath; Verified = $true }
    return
}

$filePath = LocalPath $RestoreFrom
if ([IO.Path]::GetExtension($filePath) -ne '.bak') { throw 'Select a .bak file.' }
$disk = SqlLiteral $filePath
$target = SqlLiteral $TargetDatabase
$guard = "IF DB_ID($target) IS NOT NULL THROW 50001, 'The restore target already exists.', 1;"
$layout = Invoke-JournalSql "$guard RESTORE FILELISTONLY FROM DISK = $disk WITH FILE = 1;"
$dataFolder = InstancePath 'InstanceDefaultDataPath'
$logFolder = InstancePath 'InstanceDefaultLogPath'
$fileId = [guid]::NewGuid().ToString('N')
$fileNumber = 0
$moves = foreach ($line in $layout) {
    if ([string]::IsNullOrWhiteSpace($line)) { continue }
    $fields = $line.Split('|')
    if ($fields.Count -lt 3 -or $fields[2] -notin 'D', 'L') {
        throw 'The backup contains an unsupported SQL Server file layout.'
    }

    $isLog = $fields[2] -eq 'L'
    $folder = if ($isLog) { $logFolder } else { $dataFolder }
    $extension = if ($isLog) { '.ldf' } else { '.mdf' }
    $fileNumber++
    $destination = Join-Path $folder "$TargetDatabase-$fileId-$fileNumber$extension"
    "MOVE $(SqlLiteral $fields[0]) TO $(SqlLiteral $destination)"
}
if (!$moves) { throw 'No database files were found in the backup.' }

$null = Invoke-JournalSql @"
DECLARE @lockResult int;
EXEC @lockResult = sys.sp_getapplock @Resource = $target, @LockMode = 'Exclusive',
    @LockOwner = 'Session', @LockTimeout = 0;
IF @lockResult < 0 THROW 50002, 'Another restore is already using that target.', 1;
$guard
RESTORE DATABASE [$TargetDatabase] FROM DISK = $disk WITH FILE = 1, CHECKSUM, $($moves -join ', ');
DBCC CHECKDB ([$TargetDatabase]) WITH NO_INFOMSGS, ALL_ERRORMSGS;
IF OBJECT_ID($target + N'.dbo.Publications', N'U') IS NULL
    THROW 50003, 'The restored database does not contain journal publications.', 1;
"@
[pscustomobject]@{ Database = $TargetDatabase; Path = $filePath; Verified = $true }
