using System;
using HospitalDashboard.Database;

namespace TestDataInitializer
{
    /// <summary>
    /// テストデータ初期化プログラム
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("======================================");
            Console.WriteLine("病院ダッシュボード - テストデータ初期化");
            Console.WriteLine("======================================");
            Console.WriteLine();

            try
            {
                var testProvider = new TestDataProvider();

                Console.WriteLine("[1/3] テストデータベースを初期化しています...");
                testProvider.InitializeTestDatabase();
                Console.WriteLine("✓ データベース初期化完了");
                Console.WriteLine();

                Console.WriteLine("[2/3] ダミーデータを生成しています...");
                Console.WriteLine("  - 入院データ: 100件");
                Console.WriteLine("  - 外来データ: 1000件");
                Console.WriteLine("  - 診療科: 内科、整形外科、小児科");
                Console.WriteLine("  - 期間: 過去60日間");
                Console.WriteLine();

                testProvider.GenerateTestData(inpatientCount: 100, outpatientCount: 1000);
                Console.WriteLine("✓ ダミーデータ生成完了");
                Console.WriteLine();

                Console.WriteLine("[3/3] 生成されたデータを確認しています...");
                string stats = testProvider.GetStatistics();
                Console.WriteLine($"✓ {stats}");
                Console.WriteLine();

                Console.WriteLine("======================================");
                Console.WriteLine("✅ テストデータの初期化が完了しました！");
                Console.WriteLine("======================================");
                Console.WriteLine();
                Console.WriteLine("生成されたファイル: TestOracleData.db");
                Console.WriteLine();
                Console.WriteLine("次のステップ:");
                Console.WriteLine("1. HospitalDashboard の App.config で UseTestMode を true に設定");
                Console.WriteLine("2. HospitalDashboard.exe を実行");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine("❌ エラーが発生しました:");
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                Console.WriteLine(ex.StackTrace);
            }

            Console.WriteLine("何かキーを押して終了...");
            Console.ReadKey();
        }
    }
}
