; ============================================================
; TodoApp インストーラー作成スクリプト
; 開発者：Arinori Notsu
; 使用ツール：Inno Setup 7
; ============================================================


; ============================================================
; アプリケーション基本情報
; ============================================================

#define MyAppName "TodoApp"
#define MyAppPublisher "Arinori Notsu"
#define MyAppExeName "TodoApp.exe"

; GitHub Actionsからバージョンを指定できるようにする
#ifndef MyAppVersion
    #define MyAppVersion "1.0.0"
#endif


; ============================================================
; ファイルパス設定
; ============================================================

; 発行済みアプリケーションの保存先
#ifndef MyPublishDir
    #define MyPublishDir "..\TodoApp\bin\Release\net10.0-windows\win-x64\publish"
#endif

; アプリケーションアイコン
#define MyAppIcon "..\TodoApp\Assets\Icons\TodoApp.ico"


; ============================================================
; インストーラー基本設定
; ============================================================

[Setup]

; アプリケーション固有の識別子
; バージョンアップ時も変更しないこと
AppId={{87E57C30-8C7B-4F24-AEA3-CC9F67393687}

; アプリケーション名
AppName={#MyAppName}

; アプリケーションバージョン
AppVersion={#MyAppVersion}

; アプリケーション名とバージョン
AppVerName={#MyAppName} {#MyAppVersion}

; 開発者名
AppPublisher={#MyAppPublisher}

; 著作権情報
AppCopyright=Copyright (C) 2026 {#MyAppPublisher}


; ============================================================
; インストール先設定
; ============================================================

; ユーザーごとのプログラム保存先
DefaultDirName={localappdata}\Programs\{#MyAppName}

; スタートメニューのフォルダ名
DefaultGroupName={#MyAppName}

; 前回のインストール先を使用
UsePreviousAppDir=yes

; 前回のタスク選択状態を使用
UsePreviousTasks=yes

; 管理者権限を要求しない
PrivilegesRequired=lowest

; 64bit版インストーラー
SetupArchitecture=x64

; x64互換環境のみ許可
ArchitecturesAllowed=x64compatible

; 64bitインストールモードを使用
ArchitecturesInstallIn64BitMode=x64compatible


; ============================================================
; インストーラーの画面設定
; ============================================================

; モダンなウィザードを使用
WizardStyle=modern

; ようこそ画面を表示
DisableWelcomePage=no

; インストール先の選択画面を表示
DisableDirPage=no

; スタートメニューのフォルダ選択画面を省略
DisableProgramGroupPage=yes

; インストール準備完了画面を表示
DisableReadyPage=no

; インストール完了画面を表示
DisableFinishedPage=no

; インストーラーのアイコン
SetupIconFile={#MyAppIcon}


; ============================================================
; インストーラー出力設定
; ============================================================

; インストーラーの出力先
OutputDir=Output

; 生成するインストーラーのファイル名
OutputBaseFilename={#MyAppName}-Setup-{#MyAppVersion}

; 圧縮方式
Compression=lzma2

; ファイルをまとめて圧縮
SolidCompression=yes

; インストーラーの製品情報
VersionInfoVersion={#MyAppVersion}.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Setup
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}.0
VersionInfoCopyright=Copyright (C) 2026 {#MyAppPublisher}


; ============================================================
; アンインストール設定
; ============================================================

; アンインストールを有効化
Uninstallable=yes

; アンインストール画面に表示する名前
UninstallDisplayName={#MyAppName}

; アンインストール画面に表示するアイコン
UninstallDisplayIcon={app}\{#MyAppExeName}


; ============================================================
; 更新・再起動に関する設定
; ============================================================

; 更新時に使用中のアプリケーションを確認
CloseApplications=yes

; インストール後の自動再起動を無効化
RestartApplications=no


; ============================================================
; 使用言語
; ============================================================

[Languages]

Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"


; ============================================================
; インストール時の選択項目
; ============================================================

[Tasks]

; デスクトップショートカットの作成
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked


; ============================================================
; インストール対象ファイル
; ============================================================

[Files]

; 発行フォルダ内のファイルをまとめてインストール
; デバッグ情報・ログ・ユーザーデータは除外
Source: "{#MyPublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,*.log,todos.json,todos.json.*,*.tmp"; Flags: ignoreversion recursesubdirs createallsubdirs


; ============================================================
; ショートカット設定
; ============================================================

[Icons]

; スタートメニュー
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"

; デスクトップ
Name: "{userdesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon


; ============================================================
; インストール完了後の処理
; ============================================================

[Run]

; インストール完了後にアプリを起動する
Filename: "{app}\{#MyAppExeName}"; Description: "{#MyAppName} を起動する"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent