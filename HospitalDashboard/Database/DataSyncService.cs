using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HospitalDashboard.Models;

namespace HospitalDashboard.Database
{
    /// <summary>
    /// OracleからSQLiteへのデータ同期サービス
    /// </summary>
    public class DataSyncService
    {
        private readonly OracleDataProvider _oracleProvider;
        private readonly TestDataProvider _testDataProvider;
        private readonly SQLiteDataProvider _sqliteProvider;
        private readonly int _syncIntervalSeconds;
        private readonly int _displayPeriodDays;
        private readonly bool _useTestMode;
        private Timer _syncTimer;
        private bool _isRunning;

        public event EventHandler<SyncEventArgs> SyncCompleted;
        public event EventHandler<ErrorEventArgs> SyncError;

        public DataSyncService()
        {
            // テストモードの確認
            _useTestMode = bool.Parse(ConfigurationManager.AppSettings["UseTestMode"] ?? "false");

            if (_useTestMode)
            {
                _testDataProvider = new TestDataProvider();
            }
            else
            {
                _oracleProvider = new OracleDataProvider();
            }

            _sqliteProvider = new SQLiteDataProvider();

            // 設定ファイルから同期間隔と表示期間を取得
            _syncIntervalSeconds = int.Parse(ConfigurationManager.AppSettings["DataSyncIntervalSeconds"] ?? "60");
            _displayPeriodDays = int.Parse(ConfigurationManager.AppSettings["DisplayPeriodDays"] ?? "30");

            // SQLiteデータベースの初期化
            _sqliteProvider.Initialize();
        }

        /// <summary>
        /// 同期サービスの開始
        /// </summary>
        public void Start()
        {
            if (_isRunning)
                return;

            _isRunning = true;

            // 初回同期を即座に実行
            Task.Run(() => SyncData());

            // タイマーで定期同期
            _syncTimer = new Timer(
                callback: _ => SyncData(),
                state: null,
                dueTime: TimeSpan.FromSeconds(_syncIntervalSeconds),
                period: TimeSpan.FromSeconds(_syncIntervalSeconds)
            );
        }

        /// <summary>
        /// 同期サービスの停止
        /// </summary>
        public void Stop()
        {
            _isRunning = false;
            _syncTimer?.Dispose();
        }

        /// <summary>
        /// データ同期処理
        /// </summary>
        private void SyncData()
        {
            try
            {
                DateTime endDate = DateTime.Today;
                DateTime startDate = endDate.AddDays(-_displayPeriodDays);

                // 生データ取得（テストモードまたはOracle）
                List<InpatientData> inpatientData;
                List<OutpatientData> outpatientData;

                if (_useTestMode)
                {
                    inpatientData = _testDataProvider.GetInpatientData(startDate, endDate);
                    outpatientData = _testDataProvider.GetOutpatientData(startDate, endDate);
                }
                else
                {
                    inpatientData = _oracleProvider.GetInpatientData(startDate, endDate);
                    outpatientData = _oracleProvider.GetOutpatientData(startDate, endDate);
                }

                // 日別・科別に集計
                var aggregatedData = AggregateData(inpatientData, outpatientData, startDate, endDate);

                // SQLiteに保存
                _sqliteProvider.SaveDailyStats(aggregatedData);

                // 古いデータを削除（表示期間外）
                _sqliteProvider.DeleteOldData(startDate.AddDays(-7)); // 7日間の余裕を持たせる

                // 同期完了イベント発火
                SyncCompleted?.Invoke(this, new SyncEventArgs
                {
                    SyncTime = DateTime.Now,
                    RecordCount = aggregatedData.Count,
                    Success = true
                });
            }
            catch (Exception ex)
            {
                // エラーイベント発火
                SyncError?.Invoke(this, new ErrorEventArgs
                {
                    ErrorTime = DateTime.Now,
                    ErrorMessage = ex.Message,
                    Exception = ex
                });
            }
        }

        /// <summary>
        /// 生データを日別・科別に集計
        /// </summary>
        private List<DailyDepartmentData> AggregateData(
            List<InpatientData> inpatientData,
            List<OutpatientData> outpatientData,
            DateTime startDate,
            DateTime endDate)
        {
            var result = new List<DailyDepartmentData>();

            // 日付範囲を生成
            var dateRange = Enumerable.Range(0, (endDate - startDate).Days + 1)
                .Select(offset => startDate.AddDays(offset))
                .ToList();

            // 全診療科を取得（入院と外来の両方から）
            var departments = inpatientData.Select(x => x.Department)
                .Union(outpatientData.Select(x => x.Department))
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            // 各日付・各診療科の組み合わせで集計
            foreach (var date in dateRange)
            {
                foreach (var dept in departments)
                {
                    // 入院患者数：指定日に入院中の患者数
                    int inpatientCount = inpatientData.Count(x =>
                        x.Department == dept &&
                        x.AdmissionDate <= date &&
                        (x.DischargeDate == null || x.DischargeDate >= date)
                    );

                    // 外来患者数：指定日に来院した患者数
                    int outpatientCount = outpatientData.Count(x =>
                        x.Department == dept &&
                        x.VisitDate.Date == date.Date
                    );

                    // データがある場合のみ追加
                    if (inpatientCount > 0 || outpatientCount > 0)
                    {
                        result.Add(new DailyDepartmentData
                        {
                            Date = date,
                            Department = dept,
                            InpatientCount = inpatientCount,
                            OutpatientCount = outpatientCount
                        });
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// データソース接続テスト（Oracleまたはテストデータ）
        /// </summary>
        public bool TestOracleConnection()
        {
            if (_useTestMode)
            {
                return _testDataProvider.TestConnection();
            }
            else
            {
                return _oracleProvider.TestConnection();
            }
        }

        /// <summary>
        /// 手動同期実行
        /// </summary>
        public void ManualSync()
        {
            Task.Run(() => SyncData());
        }
    }

    /// <summary>
    /// 同期完了イベント引数
    /// </summary>
    public class SyncEventArgs : EventArgs
    {
        public DateTime SyncTime { get; set; }
        public int RecordCount { get; set; }
        public bool Success { get; set; }
    }

    /// <summary>
    /// エラーイベント引数
    /// </summary>
    public class ErrorEventArgs : EventArgs
    {
        public DateTime ErrorTime { get; set; }
        public string ErrorMessage { get; set; }
        public Exception Exception { get; set; }
    }
}
