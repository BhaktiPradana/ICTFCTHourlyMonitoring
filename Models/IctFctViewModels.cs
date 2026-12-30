namespace ICTFCTHourlyMonitoring.Models
{
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }

    public class IctFctHourlyReport
    {
        public string Operation { get; set; } = string.Empty;
        public List<HourlyProduction> Data { get; set; } = new();
    }

    public class HourlyProduction
    {
        public int Hour { get; set; }
        public string HourRange { get; set; } = string.Empty;
        public int Count { get; set; }
        public string Rwo { get; set; } = string.Empty;
    }

    public class IctFctSummaryViewModel
    {
        public List<IctFctHourlyReport> HourlyReports { get; set; } = new();
        public List<RwoSummary> RwoSummaries { get; set; } = new();
        public List<AnnualYieldSummary> AnnualSummaries { get; set; } = new();
    }

    public class RwoSummary
    {
        public string Date { get; set; } = string.Empty;
        public string Rwo { get; set; } = string.Empty;
        public string Operation { get; set; } = string.Empty;
        public int Pass { get; set; }
        public int Fail { get; set; }
        public int FinalPass { get; set; }
        public int Total => FinalPass + Fail;
    }

    public class RwoDetailViewModel
    {
        public string SerialNumber { get; set; } = string.Empty;
        public string TimePosted { get; set; } = string.Empty;
        public string? FirstTest { get; set; }
        public string? SecondTest { get; set; }
        public string? ThirdTest { get; set; }
        public string? ModelName { get; set; }
        public string? Description { get; set; }
    }

    public class FailureDetailViewModel
    {
        public string SerialNumber { get; set; } = string.Empty;
        public string Operator { get; set; } = string.Empty;
        public string TimePosted { get; set; } = string.Empty;
        public string? Remarks { get; set; }
    }

    public class FailureRemarkEntry
    {
        public string SerialNumber { get; set; } = string.Empty;
        public string RWO { get; set; } = string.Empty;
        public string Operation { get; set; } = string.Empty;
        public string RemarkText { get; set; } = string.Empty;
        public string OperatorName { get; set; } = string.Empty;
    }

    public class AnnualYieldSummary
    {
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public double IctAvgYield { get; set; }
        public double FctAvgYield { get; set; }
    }

    public class ProjectInfo
    {
        public string ModelName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class IctFctExportRow
    {
        public string RWO { get; set; } = string.Empty;
        public int ProductionHour { get; set; }
        public int TotalOutput { get; set; }
        public int FirstTest { get; set; }
        public int SecondTest { get; set; }
        public int ThirdTest { get; set; }
        public int FailCount { get; set; }
        public string? HourlyRemarks { get; set; }
    }
}
