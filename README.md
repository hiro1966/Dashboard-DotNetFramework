# 病院ダッシュボード - 患者管理システム

Windows11用の病院患者管理ダッシュボードアプリケーションです。入院患者・外来患者の日別グラフを科別の積み上げ棒グラフで表示し、ドリルダウンで科別詳細データを確認できます。

**✨ NEW**: オフラインテスト環境用のダミーデータ機能を追加しました！Oracle不要でアプリケーションの動作確認が可能です。

---

## 📋 機能概要

### 主要機能
- **入院患者数グラフ**: 科別積み上げ棒グラフで過去1ヶ月の推移を表示
- **外来患者数グラフ**: 科別積み上げ棒グラフで過去1ヶ月の推移を表示
- **ドリルダウン**: グラフの科をクリックして科別詳細データを表示
- **自動データ同期**: 60秒周期でOracleデータベースから最新データを取得
- **手動更新**: ボタンクリックで即座にデータ更新
- **✨ テストモード**: SQLiteダミーデータでオフラインテスト可能

### 技術仕様
- **フレームワーク**: .NET Framework 4.8
- **UIフレームワーク**: Windows Forms
- **グラフライブラリ**: LiveCharts (WinForms)
- **データベース**:
  - **本番**: Oracle Database（ODBC接続）
  - **テスト**: SQLite（ダミーデータ）
  - **キャッシュ**: SQLite（集計データ）

---

## 🚀 クイックスタート

### テスト環境で試す（Oracle不要）

```bash
# 1. テストデータを生成
TestDataInitializer\bin\Debug\TestDataInitializer.exe

# 2. App.config でテストモードを有効化
<add key="UseTestMode" value="true" />

# 3. アプリケーションを起動
HospitalDashboard\bin\Debug\HospitalDashboard.exe
```

詳細は **[TEST_GUIDE.md](TEST_GUIDE.md)** を参照してください。

### 本番環境で使用

```bash
# 1. Oracle ODBCデータソースを設定

# 2. App.config で本番モードに切り替え
<add key="UseTestMode" value="false" />

# 3. Oracle接続情報を設定
<add name="OracleConnection" 
     connectionString="DSN=OracleODBC;UID=User1;PWD=Pass1;DBQ=DB1;" />

# 4. アプリケーションを起動
HospitalDashboard\bin\Debug\HospitalDashboard.exe
```

詳細は **[SETUP_GUIDE.md](SETUP_GUIDE.md)** を参照してください。

---

## 📁 プロジェクト構成

```
HospitalDashboard/
├── HospitalDashboard.sln              # Visual Studioソリューション
│
├── HospitalDashboard/                 # メインアプリケーション
│   ├── Database/
│   │   ├── OracleDataProvider.cs     # Oracle ODBC接続
│   │   ├── TestDataProvider.cs       # ★テスト用ダミーデータ
│   │   ├── SQLiteDataProvider.cs     # 集計データ管理
│   │   └── DataSyncService.cs        # データ同期（モード切替対応）
│   ├── Forms/
│   │   ├── MainDashboardForm.cs      # メイン画面
│   │   └── DrillDownForm.cs          # ドリルダウン画面
│   ├── Models/
│   │   └── PatientData.cs            # データモデル
│   └── App.config                     # 設定（テストモード切替）
│
├── TestDataInitializer/               # ★テストデータ生成ツール
│   ├── Program.cs                     # ダミーデータ生成
│   └── TestDataInitializer.csproj
│
└── ドキュメント/
    ├── README.md                      # このファイル
    ├── SETUP_GUIDE.md                 # セットアップガイド
    ├── TEST_GUIDE.md                  # ★テスト環境構築ガイド
    └── PROJECT_SUMMARY.md             # プロジェクトサマリー
```

---

## 🎯 使用方法

### メインダッシュボード

#### 画面構成
```
┌─────────────────────────────────────────────────────────────┐
│ 病院患者ダッシュボード                         [手動更新]    │
│ データ表示完了                                              │
│ 最終更新: 2025/11/04 14:30:25                              │
├─────────────────────────────────────────────────────────────┤
│ 📊 入院患者数（科別積み上げ）                                │
│  [積み上げ棒グラフ: 過去30日 × 診療科別]                     │
│   ■ 内科  ■ 外科  ■ 小児科  ■ 整形外科                      │
├─────────────────────────────────────────────────────────────┤
│ 📊 外来患者数（科別積み上げ）                                │
│  [積み上げ棒グラフ: 過去30日 × 診療科別]                     │
│   ■ 内科  ■ 外科  ■ 小児科  ■ 整形外科                      │
└─────────────────────────────────────────────────────────────┘
```

#### 基本操作
1. **グラフクリック**: 科をクリックしてドリルダウン
2. **手動更新**: 右上のボタンで即座にデータ再取得
3. **自動更新**: 60秒ごとに自動的にデータ更新

### ドリルダウン画面
```
┌─────────────────────────────────────────────────────────────┐
│ 🏥 内科 - 患者数詳細                              [閉じる]   │
│ 期間: 2025/10/05 - 2025/11/04                              │
│ 入院合計: 450名 (平均: 15.0名/日, 最大: 22名)               │
│ 外来合計: 1,200名 (平均: 40.0名/日, 最大: 58名)             │
├─────────────────────────────────────────────────────────────┤
│  [棒グラフ: 過去30日]                                        │
│   ■ 入院患者数  ■ 外来患者数                                 │
└─────────────────────────────────────────────────────────────┘
```

---

## 📊 データベース構造

### Oracle Database（本番環境）

#### TBL入院（入院患者テーブル）
| フィールド名 | 型 | 説明 |
|---|---|---|
| 入院日 | DATE | 患者の入院日 |
| 退院日 | DATE | 患者の退院日（NULLの場合は入院中） |
| 患者ID | VARCHAR | 患者の一意識別子 |
| 診療科 | VARCHAR | 診療科名（内科、外科など） |

#### TBL外来（外来患者テーブル）
| フィールド名 | 型 | 説明 |
|---|---|---|
| 患者ID | VARCHAR | 患者の一意識別子 |
| 来院日 | DATE | 来院した日付 |
| 予約時刻 | TIMESTAMP | 予約された時刻 |
| 受付時刻 | TIMESTAMP | 実際に受付した時刻 |
| 診療科 | VARCHAR | 診療科名 |
| 医師名 | VARCHAR | 担当医師名 |

### SQLite（テスト環境）

#### TestOracleData.db
- Oracleテーブルと同じ構造のダミーデータ
- 入院100件、外来1000件
- 診療科: 内科、整形外科、小児科
- 期間: 過去60日間

#### HospitalData.db（集計データキャッシュ）
- 日別・科別の集計データ
- 本番・テスト両モードで使用

---

## ⚙️ 設定（App.config）

### テストモードと本番モードの切り替え

```xml
<appSettings>
  <!-- ★ モード切替 ★ -->
  <!-- true: SQLiteダミーデータ使用（Oracle不要） -->
  <!-- false: Oracle Database使用（ODBC接続必要） -->
  <add key="UseTestMode" value="true" />
  
  <!-- データ同期間隔（秒） -->
  <add key="DataSyncIntervalSeconds" value="60" />
  
  <!-- 表示期間（日） -->
  <add key="DisplayPeriodDays" value="30" />
</appSettings>
```

### Oracle接続設定（本番モードのみ使用）

```xml
<connectionStrings>
  <add name="OracleConnection" 
       connectionString="DSN=OracleODBC;UID=User1;PWD=Pass1;DBQ=DB1;" 
       providerName="System.Data.Odbc" />
</connectionStrings>
```

---

## 🧪 テスト環境

### テストデータの生成

#### 方法1: Visual Studioで生成
```
1. TestDataInitializer プロジェクトをビルド
2. bin\Debug\TestDataInitializer.exe を実行
3. TestOracleData.db が生成される
```

#### 方法2: コマンドライン
```cmd
cd TestDataInitializer\bin\Debug
TestDataInitializer.exe
```

### テストデータの仕様
- **入院データ**: 100件（患者ID: P00001～P00100）
- **外来データ**: 1000件（患者ID: O00001～O01000）
- **診療科**: 内科、整形外科、小児科
- **期間**: 過去60日間のランダムデータ
- **入院日数**: 3～20日間
- **外来時刻**: 9:00～17:00

### テスト実行手順
詳細は **[TEST_GUIDE.md](TEST_GUIDE.md)** を参照してください。

---

## 📦 ビルドと配布

### Visual Studioでビルド
```
1. HospitalDashboard.sln を開く
2. 構成を "Release" に変更
3. ビルド → ソリューションのビルド (Ctrl+Shift+B)
4. bin\Release\ に実行ファイルが生成される
```

### 配布用ファイル
```
HospitalDashboard_Release/
├── HospitalDashboard.exe              # 実行ファイル
├── HospitalDashboard.exe.config       # 設定ファイル
├── System.Data.SQLite.dll             # SQLiteライブラリ
├── LiveCharts.dll                     # グラフライブラリ
├── LiveCharts.WinForms.dll
├── LiveCharts.Wpf.dll
└── x64/
    └── SQLite.Interop.dll             # SQLiteネイティブライブラリ
```

### 配布先の要件
- Windows 10/11 (64ビット)
- .NET Framework 4.8
- **本番環境のみ**: Oracle Client + ODBC Driver

---

## 🔧 トラブルシューティング

### テストモード

| 症状 | 原因 | 対処法 |
|-----|------|--------|
| TestOracleData.db が見つからない | ファイルが存在しない | TestDataInitializer.exe を実行 |
| グラフが表示されない | データがない | 手動更新ボタンをクリック |
| エラーメッセージが表示される | UseTestMode が false | App.config を確認 |

### 本番モード

| 症状 | 原因 | 対処法 |
|-----|------|--------|
| Oracle接続エラー | ODBC未設定 | SETUP_GUIDE.md を参照 |
| データが取得できない | テーブルが存在しない | SQLで TBL入院/TBL外来 を確認 |
| 同期エラー | 接続情報が間違い | App.config の接続文字列を確認 |

詳細は各ガイドを参照してください：
- **[SETUP_GUIDE.md](SETUP_GUIDE.md)** - セットアップとOracle設定
- **[TEST_GUIDE.md](TEST_GUIDE.md)** - テスト環境構築とトラブルシューティング

---

## 📖 ドキュメント

| ファイル | 内容 |
|---------|------|
| **README.md** | このファイル（概要と基本情報） |
| **[SETUP_GUIDE.md](SETUP_GUIDE.md)** | 詳細なセットアップ手順、Oracle ODBC設定 |
| **[TEST_GUIDE.md](TEST_GUIDE.md)** | オフラインテスト環境構築ガイド |
| **[PROJECT_SUMMARY.md](PROJECT_SUMMARY.md)** | プロジェクト完成サマリー、技術詳細 |

---

## 🎓 チュートリアル

### 初めての起動（テストモード）

#### ステップ1: テストデータを生成
```cmd
cd TestDataInitializer\bin\Debug
TestDataInitializer.exe

# 以下が表示されればOK
✓ 入院データ: 100件, 外来データ: 1000件
```

#### ステップ2: TestOracleData.db を配置
```cmd
# TestOracleData.db を HospitalDashboard.exe と同じフォルダにコピー
copy TestDataInitializer\bin\Debug\TestOracleData.db HospitalDashboard\bin\Debug\
```

#### ステップ3: App.config を確認
```xml
<add key="UseTestMode" value="true" />
```

#### ステップ4: アプリケーションを起動
```cmd
cd HospitalDashboard\bin\Debug
HospitalDashboard.exe
```

#### ステップ5: 動作確認
- 10秒待つ → グラフが表示される
- グラフをクリック → ドリルダウン画面が開く
- 手動更新ボタンをクリック → データが再取得される

---

## 📊 プロジェクト統計

```
✅ C#ファイル: 12個
✅ プロジェクト: 2個（メインアプリ + テストツール）
✅ ドキュメント: 4個
✅ 総コード行数: 1,665行
```

---

## 🆕 更新履歴

### Version 1.1.0 (2025-11-04)
- ✨ テストモード機能を追加
- ✨ TestDataProvider（SQLiteダミーデータ）を追加
- ✨ TestDataInitializer（ダミーデータ生成ツール）を追加
- 📝 TEST_GUIDE.md を追加
- 🔧 DataSyncService をモード切替対応に改修
- 🔧 App.config に UseTestMode フラグを追加

### Version 1.0.0 (2025-11-04)
- 🎉 初回リリース
- 入院・外来患者の科別積み上げ棒グラフ機能
- ドリルダウン機能
- 60秒周期の自動データ同期

---

## 💡 今後の拡張案

1. **エクスポート機能**: グラフデータをExcel/CSVに出力
2. **印刷機能**: ダッシュボードのレポート印刷
3. **アラート機能**: 患者数が閾値を超えた場合の通知
4. **医師別集計**: 外来患者を医師別に集計
5. **待ち時間分析**: 予約時刻と受付時刻の差分を分析
6. **年間推移グラフ**: 月別や年別の推移を表示

---

## 📞 サポート

問題が発生した場合は、以下の情報を添えてご連絡ください：

1. **エラーメッセージ**（スクリーンショット）
2. **実行環境**（OS、.NET Framework、Oracle Clientのバージョン）
3. **App.config の内容**（パスワードは除く）
4. **モード**（テストモード or 本番モード）
5. **発生した操作手順**

---

## 📄 ライセンス

このプロジェクトは内部使用のため作成されました。

### 使用ライブラリ
- **LiveCharts**: MIT License
- **System.Data.SQLite**: Public Domain

---

**プロジェクト開始日**: 2025-11-04  
**最終更新日**: 2025-11-04  
**バージョン**: 1.1.0  
**対応OS**: Windows 10/11 (64ビット)  
**フレームワーク**: .NET Framework 4.8
