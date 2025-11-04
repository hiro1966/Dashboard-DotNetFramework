using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SQLite;
using HospitalDashboard.Models;

namespace HospitalDashboard.Database
{
    /// <summary>
    /// テスト環境用データプロバイダー（SQLiteでOracleをエミュレート）
    /// </summary>
    public class TestDataProvider
    {
        private readonly string _connectionString;
        private readonly string _dbFilePath = "TestOracleData.db";

        public TestDataProvider()
        {
            _connectionString = $"Data Source={_dbFilePath};Version=3;";
        }

        /// <summary>
        /// テストデータベースの初期化（テーブル作成）
        /// </summary>
        public void InitializeTestDatabase()
        {
            // データベースファイルが存在しない場合は作成
            if (!System.IO.File.Exists(_dbFilePath))
            {
                SQLiteConnection.CreateFile(_dbFilePath);
            }

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                // TBL入院テーブルの作成
                string createInpatientTable = @"
                    CREATE TABLE IF NOT EXISTS TBL入院 (
                        入院日 TEXT NOT NULL,
                        退院日 TEXT,
                        患者ID TEXT NOT NULL,
                        診療科 TEXT NOT NULL
                    );
                    
                    CREATE INDEX IF NOT EXISTS idx_入院日 ON TBL入院(入院日);
                    CREATE INDEX IF NOT EXISTS idx_診療科_入院 ON TBL入院(診療科);
                ";

                // TBL外来テーブルの作成
                string createOutpatientTable = @"
                    CREATE TABLE IF NOT EXISTS TBL外来 (
                        患者ID TEXT NOT NULL,
                        来院日 TEXT NOT NULL,
                        予約時刻 TEXT,
                        受付時刻 TEXT,
                        診療科 TEXT NOT NULL,
                        医師名 TEXT
                    );
                    
                    CREATE INDEX IF NOT EXISTS idx_来院日 ON TBL外来(来院日);
                    CREATE INDEX IF NOT EXISTS idx_診療科_外来 ON TBL外来(診療科);
                ";

                using (var command = new SQLiteCommand(createInpatientTable + createOutpatientTable, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// テストダミーデータの生成
        /// </summary>
        public void GenerateTestData(int inpatientCount = 100, int outpatientCount = 1000)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                // 既存データをクリア
                using (var clearCommand = new SQLiteCommand("DELETE FROM TBL入院; DELETE FROM TBL外来;", connection))
                {
                    clearCommand.ExecuteNonQuery();
                }

                var random = new Random(12345); // 固定シード値で再現性を確保
                var departments = new[] { "内科", "整形外科", "小児科" };
                var doctors = new[]
                {
                    "山田 太郎", "佐藤 花子", "鈴木 一郎", "田中 美咲",
                    "伊藤 健太", "渡辺 由美", "高橋 誠", "中村 あゆみ"
                };

                DateTime endDate = DateTime.Today;
                DateTime startDate = endDate.AddDays(-60); // 60日分のデータ

                using (var transaction = connection.BeginTransaction())
                {
                    // 入院データ生成（100件）
                    for (int i = 0; i < inpatientCount; i++)
                    {
                        string patientId = $"P{(i + 1):D5}"; // P00001 ~ P00100
                        string department = departments[random.Next(departments.Length)];
                        DateTime admissionDate = startDate.AddDays(random.Next(60));
                        
                        // 70%の患者は退院済み、30%は入院中
                        DateTime? dischargeDate = null;
                        if (random.NextDouble() < 0.7)
                        {
                            int stayDays = random.Next(3, 21); // 3〜20日間入院
                            dischargeDate = admissionDate.AddDays(stayDays);
                            
                            // 退院日が未来にならないように調整
                            if (dischargeDate > endDate)
                            {
                                dischargeDate = endDate.AddDays(-random.Next(1, 5));
                            }
                        }

                        string insertSql = @"
                            INSERT INTO TBL入院 (入院日, 退院日, 患者ID, 診療科)
                            VALUES (@AdmissionDate, @DischargeDate, @PatientID, @Department)
                        ";

                        using (var command = new SQLiteCommand(insertSql, connection, transaction))
                        {
                            command.Parameters.AddWithValue("@AdmissionDate", admissionDate.ToString("yyyy-MM-dd"));
                            command.Parameters.AddWithValue("@DischargeDate", 
                                dischargeDate.HasValue ? dischargeDate.Value.ToString("yyyy-MM-dd") : (object)DBNull.Value);
                            command.Parameters.AddWithValue("@PatientID", patientId);
                            command.Parameters.AddWithValue("@Department", department);
                            command.ExecuteNonQuery();
                        }
                    }

                    // 外来データ生成（1000件）
                    for (int i = 0; i < outpatientCount; i++)
                    {
                        string patientId = $"O{(i + 1):D5}"; // O00001 ~ O01000
                        string department = departments[random.Next(departments.Length)];
                        string doctor = doctors[random.Next(doctors.Length)];
                        
                        DateTime visitDate = startDate.AddDays(random.Next(60));
                        
                        // 予約時刻（9:00〜16:00）
                        TimeSpan appointmentTime = new TimeSpan(9 + random.Next(8), random.Next(4) * 15, 0);
                        
                        // 受付時刻（予約時刻の-15分〜+30分）
                        TimeSpan receptionTime = appointmentTime.Add(TimeSpan.FromMinutes(random.Next(-15, 31)));
                        
                        // 受付時刻が営業時間外にならないように調整
                        if (receptionTime.TotalHours < 8) receptionTime = new TimeSpan(8, 0, 0);
                        if (receptionTime.TotalHours > 17) receptionTime = new TimeSpan(17, 0, 0);

                        string insertSql = @"
                            INSERT INTO TBL外来 (患者ID, 来院日, 予約時刻, 受付時刻, 診療科, 医師名)
                            VALUES (@PatientID, @VisitDate, @AppointmentTime, @ReceptionTime, @Department, @DoctorName)
                        ";

                        using (var command = new SQLiteCommand(insertSql, connection, transaction))
                        {
                            command.Parameters.AddWithValue("@PatientID", patientId);
                            command.Parameters.AddWithValue("@VisitDate", visitDate.ToString("yyyy-MM-dd"));
                            command.Parameters.AddWithValue("@AppointmentTime", appointmentTime.ToString(@"hh\:mm\:ss"));
                            command.Parameters.AddWithValue("@ReceptionTime", receptionTime.ToString(@"hh\:mm\:ss"));
                            command.Parameters.AddWithValue("@Department", department);
                            command.Parameters.AddWithValue("@DoctorName", doctor);
                            command.ExecuteNonQuery();
                        }
                    }

                    transaction.Commit();
                }
            }
        }

        /// <summary>
        /// 指定期間の入院患者データを取得（OracleDataProviderと同じインターフェース）
        /// </summary>
        public List<InpatientData> GetInpatientData(DateTime startDate, DateTime endDate)
        {
            var result = new List<InpatientData>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string query = @"
                    SELECT 入院日, 退院日, 患者ID, 診療科
                    FROM TBL入院
                    WHERE 入院日 >= @StartDate AND 入院日 <= @EndDate
                    ORDER BY 入院日
                ";

                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd"));

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new InpatientData
                            {
                                AdmissionDate = DateTime.Parse(reader.GetString(0)),
                                DischargeDate = reader.IsDBNull(1) ? (DateTime?)null : DateTime.Parse(reader.GetString(1)),
                                PatientID = reader.GetString(2),
                                Department = reader.GetString(3)
                            });
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 指定期間の外来患者データを取得（OracleDataProviderと同じインターフェース）
        /// </summary>
        public List<OutpatientData> GetOutpatientData(DateTime startDate, DateTime endDate)
        {
            var result = new List<OutpatientData>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string query = @"
                    SELECT 患者ID, 来院日, 予約時刻, 受付時刻, 診療科, 医師名
                    FROM TBL外来
                    WHERE 来院日 >= @StartDate AND 来院日 <= @EndDate
                    ORDER BY 来院日
                ";

                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd"));

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new OutpatientData
                            {
                                PatientID = reader.GetString(0),
                                VisitDate = DateTime.Parse(reader.GetString(1)),
                                AppointmentTime = reader.IsDBNull(2) ? (TimeSpan?)null : TimeSpan.Parse(reader.GetString(2)),
                                ReceptionTime = reader.IsDBNull(3) ? (TimeSpan?)null : TimeSpan.Parse(reader.GetString(3)),
                                Department = reader.GetString(4),
                                DoctorName = reader.GetString(5)
                            });
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 接続テスト
        /// </summary>
        public bool TestConnection()
        {
            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// データベースの統計情報を取得
        /// </summary>
        public string GetStatistics()
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                int inpatientCount = 0;
                int outpatientCount = 0;

                using (var command = new SQLiteCommand("SELECT COUNT(*) FROM TBL入院", connection))
                {
                    inpatientCount = Convert.ToInt32(command.ExecuteScalar());
                }

                using (var command = new SQLiteCommand("SELECT COUNT(*) FROM TBL外来", connection))
                {
                    outpatientCount = Convert.ToInt32(command.ExecuteScalar());
                }

                return $"入院データ: {inpatientCount}件, 外来データ: {outpatientCount}件";
            }
        }
    }
}
