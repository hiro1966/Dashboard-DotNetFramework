# 病院ダッシュボード - オフラインテスト環境構築ガイド

インターネットに接続されていないカルテネットワークでの実運用前に、インターネット接続環境でテストを行うためのガイドです。

---

## 📋 目次
1. [概要](#概要)
2. [テストモードの仕組み](#テストモードの仕組み)
3. [テスト環境セットアップ](#テスト環境セットアップ)
4. [テストデータの生成](#テストデータの生成)
5. [テスト実行手順](#テスト実行手順)
6. [本番環境への切り替え](#本番環境への切り替え)
7. [トラブルシューティング](#トラブルシューティング)

---

## 概要

### テストモードとは
Oracle Databaseに接続できない環境でも、SQLiteを使用したダミーデータでアプリケーションの動作確認ができる機能です。

### テストデータの仕様
- **入院データ**: 100件
- **外来データ**: 1000件
- **診療科**: 内科、整形外科、小児科
- **期間**: 過去60日間のランダムデータ
- **患者ID**: 入院 P00001～P00100、外来 O00001～O01000

---

## テストモードの仕組み

### データフロー

#### 本番モード（Oracle使用）
```
Oracle Database (TBL入院/TBL外来)
    ↓ ODBC接続
OracleDataProvider
    ↓ データ取得
DataSyncService（60秒周期）
    ↓ 集計
SQLite (HospitalData.db)
    ↓
ダッシュボード表示
```

#### テストモード（SQLiteダミーデータ使用）
```
SQLite (TestOracleData.db) ← ダミーデータ
    ↓ 直接アクセス
TestDataProvider
    ↓ データ取得
DataSyncService（60秒周期）
    ↓ 集計
SQLite (HospitalData.db)
    ↓
ダッシュボード表示
```

### 切り替え方法
`App.config` の `UseTestMode` フラグで切り替えます。

```xml
<!-- テストモード -->
<add key="UseTestMode" value="true" />

<!-- 本番モード -->
<add key="UseTestMode" value="false" />
```

---

## テスト環境セットアップ

### 前提条件
- Windows 10/11
- .NET Framework 4.8
- Visual Studio 2019以降（開発環境の場合）
- **Oracle Clientは不要**（テストモードでは使用しない）

### プロジェクト構成
```
HospitalDashboard/
├── HospitalDashboard/               # メインアプリケーション
│   ├── Database/
│   │   ├── OracleDataProvider.cs   # Oracle接続（本番用）
│   │   ├── TestDataProvider.cs     # テストデータ提供（テスト用）★NEW
│   │   ├── SQLiteDataProvider.cs   # 集計データ管理
│   │   └── DataSyncService.cs      # 同期サービス（モード切替対応）★UPDATED
│   └── App.config                   # UseTestMode設定★UPDATED
│
└── TestDataInitializer/              # テストデータ初期化ツール★NEW
    ├── Program.cs                   # ダミーデータ生成
    └── TestDataInitializer.csproj
```

---

## テストデータの生成

### 方法1: Visual Studioで生成（推奨）

#### 1. ソリューションを開く
```
1. Visual Studioを起動
2. HospitalDashboard.sln を開く
3. ソリューションエクスプローラーで "TestDataInitializer" を確認
```

#### 2. TestDataInitializerをビルド
```
1. ソリューションエクスプローラーで "TestDataInitializer" を右クリック
2. 「ビルド」を選択
3. bin\Debug\TestDataInitializer.exe が生成される
```

#### 3. テストデータを生成
```
1. bin\Debug\TestDataInitializer.exe を実行
2. コンソールに以下が表示される:

======================================
病院ダッシュボード - テストデータ初期化
======================================

[1/3] テストデータベースを初期化しています...
✓ データベース初期化完了

[2/3] ダミーデータを生成しています...
  - 入院データ: 100件
  - 外来データ: 1000件
  - 診療科: 内科、整形外科、小児科
  - 期間: 過去60日間

✓ ダミーデータ生成完了

[3/3] 生成されたデータを確認しています...
✓ 入院データ: 100件, 外来データ: 1000件

======================================
✅ テストデータの初期化が完了しました！
======================================

生成されたファイル: TestOracleData.db
```

#### 4. 生成されたファイルを確認
```
TestDataInitializer\bin\Debug\
└── TestOracleData.db  ← これを HospitalDashboard.exe と同じフォルダにコピー
```

### 方法2: コマンドラインで生成

```cmd
cd TestDataInitializer\bin\Debug
TestDataInitializer.exe
```

### 生成されるダミーデータの詳細

#### TBL入院（100件）
| フィールド | 内容 |
|---|---|
| 患者ID | P00001 ～ P00100 |
| 入院日 | 過去60日間のランダム日付 |
| 退院日 | 70%は退院済み、30%は入院中（NULL） |
| 診療科 | 内科/整形外科/小児科からランダム |

#### TBL外来（1000件）
| フィールド | 内容 |
|---|---|
| 患者ID | O00001 ～ O01000 |
| 来院日 | 過去60日間のランダム日付 |
| 予約時刻 | 9:00～16:00のランダム時刻 |
| 受付時刻 | 予約時刻±30分のランダム時刻 |
| 診療科 | 内科/整形外科/小児科からランダム |
| 医師名 | 8名の医師からランダム |

---

## テスト実行手順

### ステップ1: App.configの設定

`HospitalDashboard\App.config` を編集：

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <startup>
    <supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8" />
  </startup>
  <connectionStrings>
    <!-- Oracle接続（テストモードでは使用されない） -->
    <add name="OracleConnection" 
         connectionString="DSN=OracleODBC;UID=User1;PWD=Pass1;DBQ=DB1;" 
         providerName="System.Data.Odbc" />
    
    <!-- SQLite ローカルデータベース -->
    <add name="SQLiteConnection" 
         connectionString="Data Source=HospitalData.db;Version=3;" 
         providerName="System.Data.SQLite" />
  </connectionStrings>
  <appSettings>
    <!-- ★ ここをtrueに設定 ★ -->
    <add key="UseTestMode" value="true" />
    
    <!-- データ同期間隔（秒） - テスト用に短縮可能 -->
    <add key="DataSyncIntervalSeconds" value="10" />
    
    <!-- 表示期間（日） -->
    <add key="DisplayPeriodDays" value="30" />
  </appSettings>
</configuration>
```

### ステップ2: TestOracleData.dbの配置

```
HospitalDashboard\bin\Debug\  または  bin\Release\
├── HospitalDashboard.exe
├── HospitalDashboard.exe.config
├── TestOracleData.db          ← ここに配置
└── HospitalData.db            ← 自動生成される
```

### ステップ3: アプリケーションの起動

```cmd
cd HospitalDashboard\bin\Debug
HospitalDashboard.exe
```

### ステップ4: 動作確認

#### 確認ポイント
1. **起動直後**
   - 「データ同期中...」と表示される
   - エラーメッセージが表示されない

2. **10秒後（初回同期完了）**
   - ステータスが「同期完了 (XXX件のレコード)」に変わる
   - 入院患者グラフが表示される
   - 外来患者グラフが表示される
   - 3つの診療科（内科、整形外科、小児科）が表示される

3. **グラフの内容**
   - X軸: 過去30日間の日付
   - Y軸: 患者数
   - 積み上げ棒グラフで科別に色分け

4. **ドリルダウン機能**
   - グラフの任意の科をクリック
   - 科別詳細画面が開く
   - 入院・外来患者数の推移が表示される
   - 統計情報（合計、平均、最大）が表示される

5. **自動更新**
   - 10秒ごとに「最終更新」時刻が更新される
   - グラフが再描画される

---

## 本番環境への切り替え

テストが完了したら、本番環境（Oracle使用）に切り替えます。

### 切り替え手順

#### 1. App.configの編集
```xml
<appSettings>
  <!-- テストモードを無効化 -->
  <add key="UseTestMode" value="false" />
  
  <!-- 同期間隔を本番設定に戻す -->
  <add key="DataSyncIntervalSeconds" value="60" />
  
  <add key="DisplayPeriodDays" value="30" />
</appSettings>
```

#### 2. Oracle接続情報の設定
```xml
<connectionStrings>
  <!-- 実際のOracle接続情報に変更 -->
  <add name="OracleConnection" 
       connectionString="DSN=OracleODBC;UID=実際のユーザー;PWD=実際のパスワード;DBQ=実際のDB;" 
       providerName="System.Data.Odbc" />
  
  <add name="SQLiteConnection" 
       connectionString="Data Source=HospitalData.db;Version=3;" 
       providerName="System.Data.SQLite" />
</connectionStrings>
```

#### 3. Oracle ODBCデータソースの設定
- SETUP_GUIDE.mdの「Oracle ODBC設定」を参照
- データソース名「OracleODBC」を作成

#### 4. 動作確認
```
1. HospitalDashboard.exe を起動
2. Oracleからデータが取得されることを確認
3. 実際の入院・外来データが表示されることを確認
```

---

## トラブルシューティング

### Q1: TestOracleData.db が見つからないエラー

**症状**:
```
データ同期エラー: Could not find file 'TestOracleData.db'
```

**対処法**:
1. TestDataInitializer.exe を実行してデータベースを生成
2. TestOracleData.db を HospitalDashboard.exe と同じフォルダにコピー
3. アプリケーションを再起動

### Q2: グラフにデータが表示されない

**症状**: グラフエリアが空白

**対処法**:
```sql
-- TestOracleData.db の内容確認
sqlite3.exe TestOracleData.db
sqlite> SELECT COUNT(*) FROM TBL入院;
sqlite> SELECT COUNT(*) FROM TBL外来;
```

- 結果が0件の場合: TestDataInitializer.exe を再実行
- 結果が100件/1000件の場合: 
  - 手動更新ボタンをクリック
  - App.config の DisplayPeriodDays を 60 に変更

### Q3: 「同期完了」になるがグラフが表示されない

**症状**: ステータスは正常だがグラフが空

**原因**: HospitalData.db に集計データが保存されていない

**対処法**:
```cmd
1. HospitalData.db を削除
2. アプリケーションを再起動
3. 10秒待って初回同期を完了させる
```

### Q4: テストモードと本番モードを間違えた

**症状**: 
- テストモードで起動したのにOracle接続エラー
- 本番モードで起動したのにダミーデータが表示される

**対処法**:
```
1. App.config の UseTestMode を確認
2. 正しい値に修正
3. アプリケーションを再起動（重要！）
```

### Q5: ダミーデータの期間が合わない

**症状**: グラフに表示される期間が想定と違う

**対処法**:
- TestDataInitializer.exe を再実行（最新の60日間で再生成）
- または App.config の DisplayPeriodDays を調整

---

## テストシナリオ例

### 基本動作テスト

#### シナリオ1: 起動とデータ表示
```
1. アプリケーションを起動
2. 10秒以内にグラフが表示されることを確認
3. 3つの診療科が表示されることを確認
4. 入院・外来両方のグラフが表示されることを確認
```

#### シナリオ2: ドリルダウン機能
```
1. 入院患者グラフの「内科」をクリック
2. 科別詳細画面が開くことを確認
3. 統計情報が表示されることを確認
4. グラフが表示されることを確認
5. 「閉じる」ボタンで元の画面に戻ることを確認
```

#### シナリオ3: 自動更新
```
1. アプリケーションを起動
2. 最終更新時刻をメモ
3. 10秒待つ
4. 最終更新時刻が更新されることを確認
5. ステータスが「同期完了」になることを確認
```

#### シナリオ4: 手動更新
```
1. アプリケーションを起動
2. 「手動更新」ボタンをクリック
3. ステータスが「手動同期を実行中...」に変わることを確認
4. 数秒後に「同期完了」になることを確認
5. 最終更新時刻が更新されることを確認
```

### 長時間動作テスト

```
1. アプリケーションを起動
2. 10分間放置
3. 自動更新が継続していることを確認（10秒 × 60回）
4. メモリリークがないことを確認（タスクマネージャー）
5. エラーが発生していないことを確認
```

---

## 本番環境配布前のチェックリスト

### アプリケーション設定
- [ ] App.config の UseTestMode が false になっている
- [ ] Oracle接続情報が正しい
- [ ] DataSyncIntervalSeconds が 60 になっている
- [ ] DisplayPeriodDays が 30 になっている

### ファイル構成
- [ ] TestOracleData.db を削除している
- [ ] 必要なDLL（LiveCharts、SQLite等）が含まれている
- [ ] README.md、SETUP_GUIDE.md が含まれている

### 動作確認
- [ ] テストモードで動作確認済み
- [ ] ドリルダウン機能動作確認済み
- [ ] 自動更新機能動作確認済み
- [ ] 手動更新機能動作確認済み
- [ ] Oracle接続テスト済み（本番環境で）

---

## サンプルデータの確認方法

### SQLiteでデータを確認

```cmd
# SQLiteコマンドラインツールを使用
sqlite3.exe TestOracleData.db

# 入院データの確認
sqlite> SELECT * FROM TBL入院 LIMIT 10;

# 外来データの確認
sqlite> SELECT * FROM TBL外来 LIMIT 10;

# 診療科別の件数
sqlite> SELECT 診療科, COUNT(*) FROM TBL入院 GROUP BY 診療科;
sqlite> SELECT 診療科, COUNT(*) FROM TBL外来 GROUP BY 診療科;

# 日別の件数
sqlite> SELECT 入院日, COUNT(*) FROM TBL入院 GROUP BY 入院日 ORDER BY 入院日;
sqlite> SELECT 来院日, COUNT(*) FROM TBL外来 GROUP BY 来院日 ORDER BY 来院日;

# 終了
sqlite> .quit
```

---

## まとめ

### テストモードのメリット
1. **インターネット接続環境でテスト可能**
2. **Oracle不要で動作確認できる**
3. **再現性のあるテストデータ**
4. **簡単に本番モードに切り替え可能**

### 次のステップ
1. テストモードで十分にテスト
2. 本番環境でOracle接続テスト
3. 実データでの動作確認
4. 本番運用開始

---

**最終更新**: 2025-11-04  
**バージョン**: 1.0.0
