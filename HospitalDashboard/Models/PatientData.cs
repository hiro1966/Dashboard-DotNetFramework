using System;

namespace HospitalDashboard.Models
{
    /// <summary>
    /// 入院患者データモデル
    /// </summary>
    public class InpatientData
    {
        public DateTime AdmissionDate { get; set; }     // 入院日
        public DateTime? DischargeDate { get; set; }    // 退院日（nullの場合は入院中）
        public string PatientID { get; set; }           // 患者ID
        public string Department { get; set; }          // 診療科
    }

    /// <summary>
    /// 外来患者データモデル
    /// </summary>
    public class OutpatientData
    {
        public string PatientID { get; set; }           // 患者ID
        public DateTime VisitDate { get; set; }         // 来院日
        public TimeSpan? AppointmentTime { get; set; }  // 予約時刻
        public TimeSpan? ReceptionTime { get; set; }    // 受付時刻
        public string Department { get; set; }          // 診療科
        public string DoctorName { get; set; }          // 医師名
    }

    /// <summary>
    /// 日別科別集計データ
    /// </summary>
    public class DailyDepartmentData
    {
        public DateTime Date { get; set; }              // 日付
        public string Department { get; set; }          // 診療科
        public int InpatientCount { get; set; }         // 入院患者数
        public int OutpatientCount { get; set; }        // 外来患者数
    }

    /// <summary>
    /// グラフ表示用データ
    /// </summary>
    public class ChartDataPoint
    {
        public DateTime Date { get; set; }
        public string Department { get; set; }
        public int Count { get; set; }
    }
}
