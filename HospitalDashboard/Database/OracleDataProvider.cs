using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Odbc;
using HospitalDashboard.Models;

namespace HospitalDashboard.Database
{
    /// <summary>
    /// Oracle データベースアクセスプロバイダー（ODBC接続）
    /// </summary>
    public class OracleDataProvider
    {
        private readonly string _connectionString;

        public OracleDataProvider()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["OracleConnection"].ConnectionString;
        }

        /// <summary>
        /// 指定期間の入院患者データを取得
        /// </summary>
        public List<InpatientData> GetInpatientData(DateTime startDate, DateTime endDate)
        {
            var result = new List<InpatientData>();

            try
            {
                using (var connection = new OdbcConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 入院日, 退院日, 患者ID, 診療科
                        FROM TBL入院
                        WHERE 入院日 >= ? AND 入院日 <= ?
                        ORDER BY 入院日";

                    using (var command = new OdbcCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@StartDate", startDate);
                        command.Parameters.AddWithValue("@EndDate", endDate);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                result.Add(new InpatientData
                                {
                                    AdmissionDate = reader.GetDateTime(0),
                                    DischargeDate = reader.IsDBNull(1) ? (DateTime?)null : reader.GetDateTime(1),
                                    PatientID = reader.GetString(2),
                                    Department = reader.GetString(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Oracle入院患者データ取得エラー: {ex.Message}", ex);
            }

            return result;
        }

        /// <summary>
        /// 指定期間の外来患者データを取得
        /// </summary>
        public List<OutpatientData> GetOutpatientData(DateTime startDate, DateTime endDate)
        {
            var result = new List<OutpatientData>();

            try
            {
                using (var connection = new OdbcConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 患者ID, 来院日, 予約時刻, 受付時刻, 診療科, 医師名
                        FROM TBL外来
                        WHERE 来院日 >= ? AND 来院日 <= ?
                        ORDER BY 来院日";

                    using (var command = new OdbcCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@StartDate", startDate);
                        command.Parameters.AddWithValue("@EndDate", endDate);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                result.Add(new OutpatientData
                                {
                                    PatientID = reader.GetString(0),
                                    VisitDate = reader.GetDateTime(1),
                                    AppointmentTime = reader.IsDBNull(2) ? (TimeSpan?)null : reader.GetTimeSpan(2),
                                    ReceptionTime = reader.IsDBNull(3) ? (TimeSpan?)null : reader.GetTimeSpan(3),
                                    Department = reader.GetString(4),
                                    DoctorName = reader.GetString(5)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Oracle外来患者データ取得エラー: {ex.Message}", ex);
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
                using (var connection = new OdbcConnection(_connectionString))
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
    }
}
