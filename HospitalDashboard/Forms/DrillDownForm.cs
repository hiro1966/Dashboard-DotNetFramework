using System;
using System.Configuration;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LiveCharts;
using LiveCharts.WinForms;
using LiveCharts.Wpf;
using HospitalDashboard.Database;

namespace HospitalDashboard.Forms
{
    /// <summary>
    /// ドリルダウン（科別詳細）フォーム
    /// </summary>
    public partial class DrillDownForm : Form
    {
        private readonly string _department;
        private readonly int _displayPeriodDays;
        private readonly SQLiteDataProvider _sqliteProvider;

        private CartesianChart _detailChart;
        private Label _titleLabel;
        private Label _summaryLabel;

        public DrillDownForm(string department, int displayPeriodDays)
        {
            _department = department;
            _displayPeriodDays = displayPeriodDays;
            _sqliteProvider = new SQLiteDataProvider();

            InitializeComponent();
            InitializeCustomComponents();
            LoadDetailData();
        }

        private void InitializeComponent()
        {
            this.Text = $"{_department} - 詳細データ";
            this.Size = new Size(1200, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.WhiteSmoke;
        }

        /// <summary>
        /// カスタムコンポーネントの初期化
        /// </summary>
        private void InitializeCustomComponents()
        {
            // タイトルラベル
            _titleLabel = new Label
            {
                Text = $"🏥 {_department} - 患者数詳細",
                Font = new Font("Yu Gothic UI", 18, FontStyle.Bold),
                Location = new Point(30, 30),
                Size = new Size(800, 40),
                ForeColor = Color.FromArgb(33, 150, 243)
            };
            this.Controls.Add(_titleLabel);

            // サマリーラベル
            _summaryLabel = new Label
            {
                Text = "集計中...",
                Font = new Font("Yu Gothic UI", 11),
                Location = new Point(30, 75),
                Size = new Size(1100, 30),
                ForeColor = Color.Gray
            };
            this.Controls.Add(_summaryLabel);

            // 詳細グラフ
            _detailChart = new CartesianChart
            {
                Location = new Point(30, 120),
                Size = new Size(1130, 500),
                BackColor = Color.White
            };
            _detailChart.AxisX.Add(new Axis
            {
                Title = "日付",
                Labels = new string[] { },
                LabelsRotation = 45
            });
            _detailChart.AxisY.Add(new Axis
            {
                Title = "患者数",
                MinValue = 0
            });
            _detailChart.LegendLocation = LegendLocation.Top;
            this.Controls.Add(_detailChart);

            // 閉じるボタン
            var closeButton = new Button
            {
                Text = "閉じる",
                Location = new Point(1040, 30),
                Size = new Size(120, 40),
                Font = new Font("Yu Gothic UI", 10),
                BackColor = Color.FromArgb(96, 125, 139),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            closeButton.Click += (s, e) => this.Close();
            this.Controls.Add(closeButton);
        }

        /// <summary>
        /// 詳細データの読み込みと表示
        /// </summary>
        private void LoadDetailData()
        {
            try
            {
                DateTime endDate = DateTime.Today;
                DateTime startDate = endDate.AddDays(-_displayPeriodDays);

                // 科別データ取得
                var departmentStats = _sqliteProvider.GetDailyStatsByDepartment(startDate, endDate, _department);

                if (departmentStats.Count == 0)
                {
                    _summaryLabel.Text = "データがありません。";
                    return;
                }

                // 統計計算
                int totalInpatients = departmentStats.Sum(x => x.InpatientCount);
                int totalOutpatients = departmentStats.Sum(x => x.OutpatientCount);
                double avgInpatients = departmentStats.Average(x => x.InpatientCount);
                double avgOutpatients = departmentStats.Average(x => x.OutpatientCount);
                int maxInpatients = departmentStats.Max(x => x.InpatientCount);
                int maxOutpatients = departmentStats.Max(x => x.OutpatientCount);

                _summaryLabel.Text = $"期間: {startDate:yyyy/MM/dd} - {endDate:yyyy/MM/dd} | " +
                                     $"入院合計: {totalInpatients}名 (平均: {avgInpatients:F1}名/日, 最大: {maxInpatients}名) | " +
                                     $"外来合計: {totalOutpatients}名 (平均: {avgOutpatients:F1}名/日, 最大: {maxOutpatients}名)";

                // 日付ラベル生成
                var dateLabels = Enumerable.Range(0, (_displayPeriodDays + 1))
                    .Select(offset => startDate.AddDays(offset).ToString("MM/dd"))
                    .ToArray();

                // 入院患者データ
                var inpatientValues = new ChartValues<int>();
                // 外来患者データ
                var outpatientValues = new ChartValues<int>();

                for (int i = 0; i <= _displayPeriodDays; i++)
                {
                    var date = startDate.AddDays(i);
                    var data = departmentStats.FirstOrDefault(x => x.Date.Date == date.Date);

                    inpatientValues.Add(data?.InpatientCount ?? 0);
                    outpatientValues.Add(data?.OutpatientCount ?? 0);
                }

                // グラフ系列作成
                var series = new SeriesCollection
                {
                    new ColumnSeries
                    {
                        Title = "入院患者数",
                        Values = inpatientValues,
                        Fill = System.Windows.Media.Brushes.SteelBlue,
                        DataLabels = false
                    },
                    new ColumnSeries
                    {
                        Title = "外来患者数",
                        Values = outpatientValues,
                        Fill = System.Windows.Media.Brushes.LightCoral,
                        DataLabels = false
                    }
                };

                // グラフ更新
                _detailChart.Series = series;
                _detailChart.AxisX[0].Labels = dateLabels;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"詳細データ読み込みエラー: {ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
