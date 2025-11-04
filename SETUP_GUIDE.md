# 病院ダッシュボード - セットアップガイド

このガイドでは、病院ダッシュボードアプリケーションのセットアップから初回起動までの手順を詳しく説明します。

---

## 📋 目次
1. [システム要件](#システム要件)
2. [開発環境のセットアップ](#開発環境のセットアップ)
3. [Oracle ODBC設定](#oracle-odbc設定)
4. [ビルド手順](#ビルド手順)
5. [初回起動と動作確認](#初回起動と動作確認)
6. [よくある問題](#よくある問題)

---

## システム要件

### 必須環境
- **OS**: Windows 10 / Windows 11 (64ビット)
- **.NET Framework**: 4.8以上
- **Oracle Client**: 11g以上（ODBC Driverを含む）
- **Visual Studio**: 2019以降（開発時）

### 推奨スペック
- **CPU**: Intel Core i5以上
- **RAM**: 8GB以上
- **HDD**: 500MB以上の空き容量

---

## 開発環境のセットアップ

### 1. .NET Framework 4.8のインストール

#### 確認方法
```powershell
# PowerShellで実行
Get-ChildItem 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full\' | Get-ItemPropertyValue -Name Release
```
出力が `528040` 以上であれば4.8がインストール済みです。

#### インストール（必要な場合）
1. [Microsoft .NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) からダウンロード
2. `ndp48-web.exe` または `ndp48-x86-x64-allos-enu.exe` を実行
3. 再起動

### 2. Visual Studio 2019/2022のインストール

#### ワークロードの選択
- **.NET デスクトップ開発** を選択
- 個別のコンポーネント:
  - .NET Framework 4.8 SDK
  - .NET Framework 4.8 targeting pack

### 3. Oracle Clientのインストール

#### ダウンロード
[Oracle Instant Client](https://www.oracle.com/database/technologies/instant-client/downloads.html) から以下をダウンロード：
- **Instant Client Basic** (64ビット)
- **ODBC Instant Client** (64ビット)

#### インストール手順
1. ダウンロードしたZIPファイルを `C:\Oracle\instantclient_19_x` に解凍
2. 環境変数 `PATH` に `C:\Oracle\instantclient_19_x` を追加
3. `tnsnames.ora` を作成（必要に応じて）

```
# tnsnames.ora の例
DB1 =
  (DESCRIPTION =
    (ADDRESS = (PROTOCOL = TCP)(HOST = oracle-server.example.com)(PORT = 1521))
    (CONNECT_DATA =
      (SERVER = DEDICATED)
      (SERVICE_NAME = ORCL)
    )
  )
```

#### 環境変数の設定
```powershell
# PowerShellで実行（管理者権限）
[Environment]::SetEnvironmentVariable("TNS_ADMIN", "C:\Oracle\instantclient_19_x", "Machine")
[Environment]::SetEnvironmentVariable("PATH", $env:PATH + ";C:\Oracle\instantclient_19_x", "Machine")
```

---

## Oracle ODBC設定

### ODBCデータソースの作成

#### 1. ODBCアドミニストレーターの起動
```powershell
# 64ビット版を起動
odbcad32.exe
```
または、Windowsキー + R → `odbcad32.exe`

#### 2. データソースの追加
1. **「システムDSN」** タブをクリック
2. **「追加」** ボタンをクリック
3. **「Oracle in OraClient19Home1」** または類似のドライバーを選択
4. **「完了」** をクリック

#### 3. 接続情報の入力
| 項目 | 値 | 説明 |
|---|---|---|
| Data Source Name | `OracleODBC` | App.configと一致させる |
| Description | `Hospital Database` | 任意の説明 |
| TNS Service Name | `DB1` | tnsnames.oraに記載のサービス名 |
| User ID | `User1` | Oracleユーザー名 |

#### 4. 接続テスト
1. **「Test Connection」** ボタンをクリック
2. パスワードを入力
3. 「Connection successful」が表示されればOK

### トラブルシューティング

#### エラー: "Oracle library not found"
```powershell
# PATHの確認
$env:PATH -split ';' | Select-String -Pattern 'Oracle'

# 不足している場合は追加
[Environment]::SetEnvironmentVariable("PATH", $env:PATH + ";C:\Oracle\instantclient_19_x", "User")
```

#### エラー: "TNS:could not resolve the connect identifier"
1. `TNS_ADMIN` 環境変数が正しく設定されているか確認
2. `tnsnames.ora` にサービス名が記載されているか確認
3. `tnsping DB1` コマンドで接続テスト

---

## ビルド手順

### Visual Studioでのビルド

#### 1. ソリューションを開く
1. Visual Studioを起動
2. `File` → `Open` → `Project/Solution`
3. `HospitalDashboard.sln` を選択

#### 2. NuGetパッケージの復元
- 自動的に復元されない場合:
  - `Tools` → `NuGet Package Manager` → `Package Manager Console`
  - 以下を実行:
```powershell
Update-Package -reinstall
```

#### 3. ビルド構成の選択
1. ツールバーで **「Release」** を選択
2. プラットフォームは **「Any CPU」**

#### 4. ビルド実行
- メニュー: `Build` → `Build Solution` (Ctrl+Shift+B)
- 出力ウィンドウで「Build succeeded」を確認

#### 5. 出力ファイルの確認
```
HospitalDashboard\bin\Release\
├── HospitalDashboard.exe
├── HospitalDashboard.exe.config
├── System.Data.SQLite.dll
├── LiveCharts.dll
├── LiveCharts.WinForms.dll
├── LiveCharts.Wpf.dll
└── x64\
    └── SQLite.Interop.dll
```

### コマンドラインでのビルド

#### MSBuildを使用
```cmd
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" ^
  HospitalDashboard.sln ^
  /p:Configuration=Release ^
  /p:Platform="Any CPU"
```

---

## 初回起動と動作確認

### 1. 設定ファイルの編集
`HospitalDashboard\bin\Release\HospitalDashboard.exe.config` を編集：

```xml
<connectionStrings>
  <add name="OracleConnection" 
       connectionString="DSN=OracleODBC;UID=実際のユーザー名;PWD=実際のパスワード;DBQ=DB1;" 
       providerName="System.Data.Odbc" />
</connectionStrings>
```

### 2. アプリケーションの起動
```cmd
cd HospitalDashboard\bin\Release
HospitalDashboard.exe
```

### 3. 初回起動時の動作
1. SQLiteデータベース `HospitalData.db` が自動作成される
2. 「データ同期中...」と表示される
3. 60秒以内に最初のデータ取得が完了
4. グラフが表示される

### 4. 動作確認チェックリスト
- [ ] アプリケーションが起動する
- [ ] ステータスが「同期完了」になる
- [ ] 入院患者グラフが表示される
- [ ] 外来患者グラフが表示される
- [ ] グラフをクリックしてドリルダウンが開く
- [ ] 手動更新ボタンが機能する
- [ ] 60秒後に自動更新される

---

## よくある問題

### Q1: 「Oracle入院患者データ取得エラー」が表示される

**原因**:
- Oracle ODBCデータソースの設定が正しくない
- Oracleサーバーに接続できない
- テーブルが存在しない

**解決方法**:
```sql
-- SQL*Plusで接続確認
sqlplus User1/Pass1@DB1

-- テーブル存在確認
SELECT COUNT(*) FROM TBL入院;
SELECT COUNT(*) FROM TBL外来;
```

### Q2: 「LiveCharts.dll が見つかりません」エラー

**原因**: NuGetパッケージが正しく復元されていない

**解決方法**:
```powershell
# Package Manager Console
Update-Package -reinstall -ProjectName HospitalDashboard
```

### Q3: グラフが表示されない

**原因**: データが存在しない、または同期に失敗

**解決方法**:
1. 手動更新ボタンをクリック
2. ステータスメッセージを確認
3. SQLiteデータを確認:
```cmd
sqlite3.exe HospitalData.db
sqlite> SELECT COUNT(*) FROM DailyDepartmentStats;
```

### Q4: 「System.Data.SQLite.dll が読み込めません」エラー

**原因**: ネイティブバイナリ（SQLite.Interop.dll）が見つからない

**解決方法**:
1. `x64\SQLite.Interop.dll` が存在するか確認
2. 不足している場合はNuGetから再取得:
```powershell
Install-Package System.Data.SQLite.Core -Version 1.0.118.0
```

### Q5: ドリルダウンで「科別データが取得できません」エラー

**原因**: 該当科のデータがSQLiteに存在しない

**解決方法**:
1. メイン画面で手動更新を実行
2. SQLiteデータを確認:
```sql
sqlite> SELECT DISTINCT Department FROM DailyDepartmentStats;
```

---

## 配布用パッケージの作成

### 1. 配布フォルダの準備
```cmd
mkdir HospitalDashboard_Release
xcopy /S /I HospitalDashboard\bin\Release HospitalDashboard_Release
```

### 2. 不要ファイルの削除
```cmd
cd HospitalDashboard_Release
del *.pdb
del *.xml
del HospitalData.db
```

### 3. セットアップ手順書の追加
- `README.md`
- `SETUP_GUIDE.md`（このファイル）
- Oracle ODBC設定手順

### 4. ZIPファイルの作成
```powershell
Compress-Archive -Path HospitalDashboard_Release -DestinationPath HospitalDashboard_v1.0.0.zip
```

---

## サポート情報

### ログの確認
アプリケーションはエラーログを出力しません。エラーはメッセージボックスで表示されます。

### デバッグモードでの起動
```cmd
# Visual Studioでデバッグ実行
F5キー
```

### 連絡先
問題が解決しない場合は、以下の情報と共にご連絡ください：
- エラーメッセージのスクリーンショット
- `HospitalDashboard.exe.config` の内容（パスワードは除く）
- Oracleバージョン
- Windowsバージョン

---

## 次のステップ

セットアップが完了したら、[README.md](README.md) で以下を確認してください：
- 使用方法
- データベース構造
- 設定のカスタマイズ

---

**最終更新**: 2025-11-04
