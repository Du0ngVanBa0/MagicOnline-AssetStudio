@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0.."

set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe

if not exist "%CSC%" (
    echo [LOI] Khong tim thay .NET Framework 4.x csc.exe!
    if "%NO_PAUSE%"=="" pause
    exit /b 1
)

echo Dang bien dich MagicOnline-AssetStudio.exe ...
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:"StudioSrc\app_icon.ico" /out:"MagicOnline-AssetStudio.exe" ^
    /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll ^
    "StudioSrc\Program.cs" ^
    "StudioSrc\L10n.cs" ^
    "StudioSrc\TamgCrypto.cs" ^
    "StudioSrc\AssetCatalog.cs" ^
    "StudioSrc\DropLookupData.cs" ^
    "StudioSrc\HeroInfoData.cs" ^
    "StudioSrc\HeroInfoView.cs" ^
    "StudioSrc\SkinGalleryDialog.cs" ^
    "StudioSrc\NotificationManager.cs" ^
    "StudioSrc\ModernControls.cs" ^
    "StudioSrc\ImageEditorControl.cs" ^
    "StudioSrc\AudioHelper.cs" ^
    "StudioSrc\ApkBuilder.cs" ^
    "StudioSrc\UpdateManager.cs" ^
    "StudioSrc\MainForm.cs"

if errorlevel 1 (
    echo [LOI] Bien dich that bai!
    if "%NO_PAUSE%"=="" pause
    exit /b 1
)

echo Bien dich THANH CONG: MagicOnline-AssetStudio.exe
if "%NO_PAUSE%"=="" pause
