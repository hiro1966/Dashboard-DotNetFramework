using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LiveCharts;
using LiveCharts.WinForms;
using LiveCharts.Wpf;
using HospitalDashboard.Database;
using HospitalDashboard.Models;

namespace HospitalDashboard.Forms
{
    /// <summary>
    /// メインダッシュボードフォーム
    /// </summary>
    public partial class MainDashboardForm : Form
    {
        private readonly DataSyncService _syncService;
        private readonly SQLiteDataProvider _sqliteProvider;
        private readonly int _displayPeriodDays;

        private CartesianChart _inpatientChart;
        private CartesianChart _outpatientChart;
        private Label _statusLabel;
        private Label _lastUpdateLabel;

        public MainDashboardForm()
        {
            InitializeComponent();

            _syncService = new DataSyncService();
            _sqliteProvider = new SQLiteDataProvider();
            _displayPeriodDays = int.Parse(ConfigurationManager.AppSettings["DisplayPeriodDays"] ?? "30");

            // イベント登録
            _syncService.SyncCompleted += OnSyncCompleted;
            _syncService.SyncError += OnSyncError;

            // UI初期化
            InitializeCustomComponents();

            // データ同期開始
            _syncService.Start();

            // 初回データ表示
            LoadChartData();
        }

        private void InitializeComponent()
        {
            this.Text = "病院ダッシュボード - 患者管理システム";
            this.Size = new Size(1400, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormClosing += MainDashboardForm_FormClosing;
        }

        /// <summary>
        /// カスタムコンポーネントの初期化
        /// </summary>
        private void InitializeCustomComponents()
        {
            // メインタイトル
            var titleLabel = new Label
            {
                Text = "病院患者ダッシュボード",
                Font = new Font("Yu Gothic UI", 20, FontStyle.Bold),
                Location = new Point(20, 20),
                Size = new Size(600, 40),
                ForeColor = Color.FromArgb(33, 150, 243)
            };
            this.Controls.Add(titleLabel);

            // ステータスラベル
            _statusLabel = new Label
            {
                Text = "データ同期中...",
                Font = new Font("Yu Gothic UI", 10),
                Location = new Point(20, 65),
                Size = new Size(400, 25),
                ForeColor = Color.Gray
            };
            this.Controls.Add(_statusLabel);

            // 最終更新時刻ラベル
            _lastUpdateLabel = new Label
            {
                Text = "最終更新: --",
                Font = new Font("Yu Gothic UI", 9),
                Location = new Point(20, 90),
                Size = new Size(400, 20),
                ForeColor = Color.DarkGray
            };
            this.Controls.Add(_lastUpdateLabel);

            // 手動更新ボタン
            var refreshButton = new Button
            {
                Text = "手動更新",
                Location = new Point(1250, 20),
                Size = new Size(120, 40),
                Font = new Font("Yu Gothic UI", 10),
                BackColor = Color.FromArgb(76, 175, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            refreshButton.Click += (s, e) =>
            {
                _syncService.ManualSync();
                _statusLabel.Text = "手動同期を実行中...";
            };
            this.Controls.Add(refreshButton);

            // 入院患者グラフセクション
            var inpatientTitleLabel = new Label
            {
                Text = "📊 入院患者数（科別積み上げ）",
                Font = new Font("Yu Gothic UI", 14, FontStyle.Bold),
                Location = new Point(20, 130),
                Size = new Size(400, 30)
            };
            this.Controls.Add(inpatientTitleLabel);

            _inpatientChart = new CartesianChart
            {
                Location = new Point(20, 170),
                Size = new Size(1340, 270),
                BackColor = Color.White
            };
            _inpatientChart.AxisX.Add(new Axis
            {
                Title = "日付",
                Labels = new string[] { },
                LabelsRotation = 45
            });
            _inpatientChart.AxisY.Add(new Axis
            {
                Title = "患者数",
                MinValue = 0
            });
            _inpatientChart.LegendLocation = LegendLocation.Right;
            _inpatientChart.DataClick += OnChartDataClick;
            this.Controls.Add(_inpatientChart);

            // 外来患者グラフセクション
            var outpatientTitleLabel = new Label
            {
                Text = "📊 外来患者数（科別積み上げ）",
                Font = new Font("Yu Gothic UI", 14, FontStyle.Bold),
                Location = new Point(20, 460),
                Size = new Size(400, 30)
            };
            this.Controls.Add(outpatientTitleLabel);

            _outpatientChart = new CartesianChart
            {
                Location = new Point(20, 500),
                Size = new Size(1340, 270),
                BackColor = Color.White
            };
            _outpatientChart.AxisX.Add(new Axis
            {
                Title = "日付",
                Labels = new string[] { },
                LabelsRotation = 45
            });
            _outpatientChart.AxisY.Add(new Axis
            {
                Title = "患者数",
                MinValue = 0
            });
            _outpatientChart.LegendLocation = LegendLocation.Right;
            _outpatientChart.DataClick += OnChartDataClick;
            this.Controls.Add(_outpatientChart);
        }

        /// <summary>
        /// グラフデータの読み込みと表示
        /// </summary>
        private void LoadChartData()
        {
            try
            {
                DateTime endDate = DateTime.Today;
                DateTime startDate = endDate.AddDays(-_displayPeriodDays);

                // SQLiteからデータ取得
                var dailyStats = _sqliteProvider.GetDailyStats(startDate, endDate);

                if (dailyStats.Count == 0)
                {
                    _statusLabel.Text = "データがありません。同期完了までお待ちください。";
                    return;
                }

                // 日付ラベル生成
                var dateLabels = Enumerable.Range(0, (_displayPeriodDays + 1))
                    .Select(offset => startDate.AddDays(offset).ToString("MM/dd"))
                    .ToArray();

                // 診療科リスト取得
                var departments = dailyStats.Select(x => x.Department).Distinct().OrderBy(x => x).ToList();

                // 入院患者グラフデータ生成
                var inpatientSeries = new SeriesCollection();
                foreach (var dept in departments)
                {
                    var values = new ChartValues<int>();
                    for (int i = 0; i <= _displayPeriodDays; i++)
                    {
                        var date = startDate.AddDays(i);
                        var data = dailyStats.FirstOrDefault(x => x.Date.Date == date.Date && x.Department == dept);
                        values.Add(data?.InpatientCount ?? 0);
                    }

                    inpatientSeries.Add(new StackedColumnSeries
                    {
                        Title = dept,
                        Values = values,
                        StackMode = StackMode.Values,
                        DataLabels = false
                    });
                }

                // 外来患者グラフデータ生成
                var outpatientSeries = new SeriesCollection();
                foreach (var dept in departments)
                {
                    var values = new ChartValues<int>();
                    for (int i = 0; i <= _displayPeriodDays; i++)
                    {
                        var date = startDate.AddDays(i);
                        var data = dailyStats.FirstOrDefault(x => x.Date.Date == date.Date && x.Department == dept);
                        values.Add(data?.OutpatientCount ?? 0);
                    }

                    outpatientSeries.Add(new StackedColumnSeries
                    {
                        Title = dept,
                        Values = values,
                        StackMode = StackMode.Values,
                        DataLabels = false
                    });
                }

                // グラフ更新
                _inpatientChart.Series = inpatientSeries;
                _inpatientChart.AxisX[0].Labels = dateLabels;

                _outpatientChart.Series = outpatientSeries;
                _outpatientChart.AxisX[0].Labels = dateLabels;

                _statusLabel.Text = "データ表示完了";
                _statusLabel.ForeColor = Color.Green;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"グラフ表示エラー: {ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// グラフクリックイベント（ドリルダウン）
        /// </summary>
        private void OnChartDataClick(object sender, ChartPoint chartPoint)
        {
            try
            {
                // クリックされた系列（診療科）を取得
                var series = chartPoint.SeriesView as StackedColumnSeries;
                if (series == null) return;

                string department = series.Title;

                // ドリルダウンフォームを開く
                var drillDownForm = new DrillDownForm(department, _displayPeriodDays);
                drillDownForm.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ドリルダウンエラー: {ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 同期完了イベントハンドラ
        /// </summary>
        private void OnSyncCompleted(object sender, SyncEventArgs e)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => OnSyncCompleted(sender, e)));
                return;
            }

            _statusLabel.Text = $"同期完了 ({e.RecordCount}件のレコード)";
            _statusLabel.ForeColor = Color.Green;
            _lastUpdateLabel.Text = $"最終更新: {e.SyncTime:yyyy/MM/dd HH:mm:ss}";

            // グラフ再描画
            LoadChartData();
        }

        /// <summary>
        /// 同期エラーイベントハンドラ
        /// </summary>
        private void OnSyncError(object sender, Database.ErrorEventArgs e)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => OnSyncError(sender, e)));
                return;
            }

            _statusLabel.Text = $"同期エラー: {e.ErrorMessage}";
            _statusLabel.ForeColor = Color.Red;

            MessageBox.Show(
                $"データ同期中にエラーが発生しました。\n\n{e.ErrorMessage}",
                "同期エラー",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }

        /// <summary>
        /// フォーム終了時処理
        /// </summary>
        private void MainDashboardForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _syncService.Stop();
        }
    }
}
