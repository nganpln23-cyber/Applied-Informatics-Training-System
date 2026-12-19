namespace AppliedInformaticsTraining.Tests.Infrastructure;

/// <summary>Accounts and data of TEST_CASES.md section 3. Ids are filled in by <see cref="AppFixture"/> after seeding.</summary>
public static class TestData
{
    /// <summary>Test-only password of every account of the test database (not used anywhere else).</summary>
    public const string Password = "Test@12345";

    public const string Admin = "admin01";
    public const string Gv01 = "gv01", Gv02 = "gv02", Gv03 = "gv03";
    public const string Hv01 = "hv01", Hv02 = "hv02", Hv03 = "hv03", Hv04 = "hv04", Hv05 = "hv05";

    public static readonly Dictionary<string, string> UserIds = new();
    public static string Id(string userName) => UserIds[userName];

    public static int MH01, MH02, CD01, CD02, CD03;
    public static int L01, L02, L03;
    public static int E01;
    /// <summary>Question created by gv03 (TC-QB-014).</summary>
    public static int QuestionOfGv03;
    /// <summary>Multiple-choice question of CD01 with correct options A and C (TC-PRC-004, TC-EXM-010).</summary>
    public static int MultiQuestion;
    public static int[] MultiQuestionOptions = [];
    /// <summary>Unpublished questions (TC-QB-016).</summary>
    public static List<int> Unpublished = [];

    /// <summary>Practical exercises of gv01 (assigned to L01) and gv03 (assigned to L02).</summary>
    public static int PeWord, PeExcel, PePpt, PeL02, PeUnassigned;
    public static int SetL01, SetL02, AssignL01, AssignL02;
}
