using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SQLite;
using System.IO;
using HospitalDashboard.Models;

namespace HospitalDashboard.Database
{
    /// <summary>
    /// SQLite ローカルデータベースアクセスプロバイダー
    /// </summary>
    public class SQLiteDataProvider
    {
        private readonly string _connectionString;
        private readonly string _dbFilePath;

        public SQLiteDataProvider()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["SQLiteConnection"].ConnectionString;
            // データベースファイルのパスを取得
            var builder = new SQLiteConnectionStringBuilder(_connectionString);
            _dbFilePath = builder.DataSource;
        }

        /// <summary>
        /// データベースの初期化
        /// </summary>
        public void Initialize()
        {
            bool isNewDatabase = !File.Exists(_dbFilePath);

            if (isNewDatabase)
            {
                SQLiteConnection.CreateFile(_dbFilePath);
            }

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                // 日別科別集計テーブル作成
                string createTableQuery = @"
                    CREATE TABLE IF NOT EXISTS DailyDepartmentStats (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Date TEXT NOT NULL,
                        Department TEXT NOT NULL,
                        InpatientCount INTEGER NOT NULL DEFAULT 0,
                        OutpatientCount INTEGER NOT NULL DEFAULT 0,
                        LastUpdated TEXT NOT NULL,
                        UNIQUE(Date, Department)
                    );
                    
                    CREATE INDEX IF NOT EXISTS idx_date ON DailyDepartmentStats(Date);
                    CREATE INDEX IF NOT EXISTS idx_department ON DailyDepartmentStats(Department);
                ";

                using (var command = new SQLiteCommand(createTableQuery, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 日別科別統計データを保存（UPSERT）
        /// </summary>
        public void SaveDailyStats(List<DailyDepartmentData> dataList)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string upsertQuery = @"
                            INSERT INTO DailyDepartmentStats (Date, Department, InpatientCount, OutpatientCount, LastUpdated)
                            VALUES (@Date, @Department, @InpatientCount, @OutpatientCount, @LastUpdated)
                            ON CONFLICT(Date, Department) 
                            DO UPDATE SET 
                                InpatientCount = excluded.InpatientCount,
                                OutpatientCount = excluded.OutpatientCount,
                                LastUpdated = excluded.LastUpdated
                        ";

                        foreach (var data in dataList)
                        {
                            using (var command = new SQLiteCommand(upsertQuery, connection, transaction))
                            {
                                command.Parameters.AddWithValue("@Date", data.Date.ToString("yyyy-MM-dd"));
                                command.Parameters.AddWithValue("@Department", data.Department);
                                command.Parameters.AddWithValue("@InpatientCount", data.InpatientCount);
                                command.Parameters.AddWithValue("@OutpatientCount", data.OutpatientCount);
                                command.Parameters.AddWithValue("@LastUpdated", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                                command.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// 指定期間の日別科別統計を取得
        /// </summary>
        public List<DailyDepartmentData> GetDailyStats(DateTime startDate, DateTime endDate)
        {
            var result = new List<DailyDepartmentData>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string query = @"
                    SELECT Date, Department, InpatientCount, OutpatientCount
                    FROM DailyDepartmentStats
                    WHERE Date >= @StartDate AND Date <= @EndDate
                    ORDER BY Date, Department
                ";

                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd"));

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new DailyDepartmentData
                            {
                                Date = DateTime.Parse(reader.GetString(0)),
                                Department = reader.GetString(1),
                                InpatientCount = reader.GetInt32(2),
                                OutpatientCount = reader.GetInt32(3)
                            });
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 特定の科の日別統計を取得
        /// </summary>
        public List<DailyDepartmentData> GetDailyStatsByDepartment(DateTime startDate, DateTime endDate, string department)
        {
            var result = new List<DailyDepartmentData>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string query = @"
                    SELECT Date, Department, InpatientCount, OutpatientCount
                    FROM DailyDepartmentStats
                    WHERE Date >= @StartDate AND Date <= @EndDate AND Department = @Department
                    ORDER BY Date
                ";

                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@Department", department);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new DailyDepartmentData
                            {
                                Date = DateTime.Parse(reader.GetString(0)),
                                Department = reader.GetString(1),
                                InpatientCount = reader.GetInt32(2),
                                OutpatientCount = reader.GetInt32(3)
                            });
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 全診療科リストを取得
        /// </summary>
        public List<string> GetAllDepartments()
        {
            var result = new List<string>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string query = "SELECT DISTINCT Department FROM DailyDepartmentStats ORDER BY Department";

                using (var command = new SQLiteCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.Add(reader.GetString(0));
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 古いデータの削除
        /// </summary>
        public void DeleteOldData(DateTime beforeDate)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string deleteQuery = "DELETE FROM DailyDepartmentStats WHERE Date < @BeforeDate";

                using (var command = new SQLiteCommand(deleteQuery, connection))
                {
                    command.Parameters.AddWithValue("@BeforeDate", beforeDate.ToString("yyyy-MM-dd"));
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
