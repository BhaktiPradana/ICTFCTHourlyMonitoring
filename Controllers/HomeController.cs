using Dapper;
using ICTFCTHourlyMonitoring.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Diagnostics;

namespace ICTFCTHourlyMonitoring.Controllers
{
    public class HomeController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<HomeController> _logger;

        private const string OperationCaseExpr =
            "CASE WHEN OPERATION = 'Post EOL Test' THEN 'FCT' WHEN OPERATION = 'ICT Test' THEN 'ICT' ELSE OPERATION END";

        public HomeController(IConfiguration configuration, ILogger<HomeController> logger)
        {
            _connectionString = configuration.GetConnectionString("ICTFCTConnection")
                ?? throw new InvalidOperationException("Connection string 'ICTFCTConnection' is not configured.");
            _logger = logger;
        }

        public IActionResult Index() => View();

        [HttpGet]
        public async Task<IActionResult> GetDailyTracking()
        {
            string sqlHourly = $@"
                SELECT
                    {OperationCaseExpr} AS OpGroup,
                    RWO,
                    DATEPART(HOUR, TIMEPOSTED) AS ProductionHour,
                    COUNT(DISTINCT SERIALNUMBER) AS TotalOutput
                FROM ICTFCT
                WHERE CAST(TIMEPOSTED AS DATE) = CAST(GETDATE() AS DATE)
                  AND OPERATION IN ('ICT Test', 'Post EOL Test')
                  AND STATUS IN (-1, 10)
                GROUP BY {OperationCaseExpr}, RWO, DATEPART(HOUR, TIMEPOSTED)
                ORDER BY OpGroup, ProductionHour";

            // FPY = passed on 1st test (STATUS = -1); TrueFail = latest status is FAIL (10) and never passed
            string sqlSummary = $@"
                WITH BaseData AS (
                    SELECT
                        FORMAT(TIMEPOSTED, 'yyyy-MM-dd') AS [Date],
                        RWO,
                        {OperationCaseExpr} AS Operation,
                        SERIALNUMBER,
                        STATUS,
                        ROW_NUMBER() OVER (PARTITION BY SERIALNUMBER, RWO, {OperationCaseExpr} ORDER BY TIMEPOSTED ASC) AS GlobalTestOrderAsc,
                        ROW_NUMBER() OVER (PARTITION BY SERIALNUMBER, RWO, {OperationCaseExpr} ORDER BY TIMEPOSTED DESC) AS GlobalTestOrderDesc
                    FROM ICTFCT
                    WHERE OPERATION IN ('ICT Test', 'Post EOL Test')
                ),
                SerialMetrics AS (
                    SELECT
                        [Date], RWO, Operation, SERIALNUMBER,
                        MAX(CASE WHEN GlobalTestOrderAsc = 1 AND STATUS = -1 THEN 1 ELSE 0 END) AS isFPYPass,
                        MAX(CASE WHEN STATUS = -1 THEN 1 ELSE 0 END) AS isFinalPass,
                        CASE WHEN MAX(CASE WHEN GlobalTestOrderDesc = 1 AND STATUS = 10 THEN 1 ELSE 0 END) = 1
                                  AND MAX(CASE WHEN STATUS = -1 THEN 1 ELSE 0 END) = 0
                             THEN 1 ELSE 0 END AS isTrueFail
                    FROM BaseData
                    GROUP BY [Date], RWO, Operation, SERIALNUMBER
                )
                SELECT
                    [Date], RWO, Operation,
                    SUM(isFPYPass) AS Pass,
                    SUM(isTrueFail) AS Fail,
                    SUM(isFinalPass) AS FinalPass
                FROM SerialMetrics
                GROUP BY [Date], RWO, Operation
                ORDER BY CAST([Date] AS DATE) DESC, RWO ASC";

            string sqlAnnual = $@"
                WITH MonthlyRwoMetrics AS (
                    SELECT
                        {OperationCaseExpr} AS Operation,
                        RWO,
                        MONTH(TIMEPOSTED) AS ProductionMonth,
                        CAST(COUNT(DISTINCT CASE WHEN STATUS = -1 THEN SERIALNUMBER END) AS FLOAT) /
                        NULLIF(COUNT(DISTINCT SERIALNUMBER), 0) * 100 AS RwoYield
                    FROM ICTFCT
                    WHERE TIMEPOSTED >= DATEADD(YEAR, -1, GETDATE())
                      AND OPERATION IN ('ICT Test', 'Post EOL Test')
                    GROUP BY {OperationCaseExpr}, RWO, MONTH(TIMEPOSTED)
                )
                SELECT
                    ProductionMonth AS [Month],
                    DATENAME(MONTH, DATEADD(MONTH, ProductionMonth, -1)) AS MonthName,
                    ISNULL(AVG(CASE WHEN Operation = 'ICT' THEN RwoYield END), 0) AS IctAvgYield,
                    ISNULL(AVG(CASE WHEN Operation = 'FCT' THEN RwoYield END), 0) AS FctAvgYield
                FROM MonthlyRwoMetrics
                GROUP BY ProductionMonth
                ORDER BY ProductionMonth ASC";

            try
            {
                using var connection = new SqlConnection(_connectionString);
                var hourlyRaw = await connection.QueryAsync<dynamic>(sqlHourly);
                var summaryRaw = await connection.QueryAsync<RwoSummary>(sqlSummary);
                var annualRaw = await connection.QueryAsync<AnnualYieldSummary>(sqlAnnual);

                var viewModel = new IctFctSummaryViewModel
                {
                    HourlyReports = hourlyRaw
                        .GroupBy(x => (string)x.OpGroup)
                        .Select(g => new IctFctHourlyReport
                        {
                            Operation = g.Key,
                            Data = g.Select(d => new HourlyProduction
                            {
                                Rwo = (string)d.RWO,
                                Hour = (int)d.ProductionHour,
                                HourRange = $"{(int)d.ProductionHour:D2}:00 - {((int)d.ProductionHour + 1):D2}:00",
                                Count = (int)d.TotalOutput
                            }).ToList()
                        }).ToList(),
                    RwoSummaries = summaryRaw.ToList(),
                    AnnualSummaries = annualRaw.ToList()
                };

                return Json(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fetch daily ICT/FCT tracking data");
                return StatusCode(500, new { message = "Failed to load tracking data." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetRwoDetail(string rwo, string operation, string date)
        {
            if (string.IsNullOrWhiteSpace(rwo) || string.IsNullOrWhiteSpace(operation) || !DateTime.TryParse(date, out var parsedDate))
                return BadRequest(new { message = "Invalid query parameters." });

            const string sql = @"
                WITH RankedData AS (
                    SELECT
                        t.SERIALNUMBER, t.TIMEPOSTED, t.STATUS,
                        pm.ModelName, pm.Description,
                        ROW_NUMBER() OVER (PARTITION BY t.SERIALNUMBER ORDER BY t.TIMEPOSTED ASC) AS TestOrder
                    FROM ICTFCT t
                    LEFT JOIN ProjectModels pm ON
                        REPLACE(t.SERIALNUMBER, '-', '') LIKE '%' + REPLACE(pm.ModelName, '-', '') + '%'
                    WHERE t.RWO = @RWO
                      AND (CASE WHEN t.OPERATION = 'Post EOL Test' THEN 'FCT' WHEN t.OPERATION = 'ICT Test' THEN 'ICT' ELSE t.OPERATION END) = @Op
                )
                SELECT
                    SERIALNUMBER,
                    ModelName,
                    Description,
                    FORMAT(MAX(TIMEPOSTED), 'yyyy-MM-dd HH:mm:ss') AS TimePosted,
                    MAX(CASE WHEN TestOrder = 1 THEN CASE WHEN STATUS = -1 THEN 'PASS' WHEN STATUS = 10 THEN 'FAIL' ELSE 'OTHER' END END) AS FirstTest,
                    MAX(CASE WHEN TestOrder = 2 THEN CASE WHEN STATUS = -1 THEN 'PASS' WHEN STATUS = 10 THEN 'FAIL' ELSE 'OTHER' END END) AS SecondTest,
                    MAX(CASE WHEN TestOrder = 3 THEN CASE WHEN STATUS = -1 THEN 'PASS' WHEN STATUS = 10 THEN 'FAIL' ELSE 'OTHER' END END) AS ThirdTest
                FROM RankedData
                WHERE SERIALNUMBER IN (SELECT SERIALNUMBER FROM ICTFCT WHERE RWO = @RWO AND CAST(TIMEPOSTED AS DATE) = CAST(@Date AS DATE))
                GROUP BY SERIALNUMBER, ModelName, Description
                ORDER BY TimePosted DESC";

            try
            {
                using var connection = new SqlConnection(_connectionString);
                var details = await connection.QueryAsync<RwoDetailViewModel>(sql, new { RWO = rwo, Op = operation, Date = parsedDate.Date });
                return Json(details);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load RWO detail for {RWO}", rwo);
                return StatusCode(500, new { message = "Failed to load RWO details." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetFailureDetails(string rwo, string operation, string date)
        {
            if (string.IsNullOrWhiteSpace(rwo) || string.IsNullOrWhiteSpace(operation) || !DateTime.TryParse(date, out var parsedDate))
                return BadRequest(new { message = "Invalid query parameters." });

            const string sql = @"
                WITH GlobalSerialHistory AS (
                    SELECT
                        SERIALNUMBER, OPERATOR, TIMEPOSTED, STATUS, RWO,
                        MAX(CASE WHEN STATUS = -1 THEN 1 ELSE 0 END) OVER (PARTITION BY SERIALNUMBER, RWO) AS EverPassed,
                        ROW_NUMBER() OVER (PARTITION BY SERIALNUMBER, RWO ORDER BY TIMEPOSTED DESC) AS LatestOrder
                    FROM ICTFCT
                    WHERE RWO = @RWO
                      AND (CASE WHEN OPERATION = 'Post EOL Test' THEN 'FCT' WHEN OPERATION = 'ICT Test' THEN 'ICT' ELSE OPERATION END) = @Op
                )
                SELECT
                    ls.SERIALNUMBER,
                    ls.OPERATOR,
                    FORMAT(ls.TIMEPOSTED, 'yyyy-MM-dd HH:mm:ss') AS TimePosted,
                    rem.RemarkText AS Remarks
                FROM GlobalSerialHistory ls
                LEFT JOIN FailureRemarks rem
                    ON ls.SERIALNUMBER = rem.SerialNumber
                   AND ls.RWO = rem.RWO
                   AND rem.Operation = @Op
                WHERE ls.LatestOrder = 1
                  AND ls.STATUS = 10
                  AND ls.EverPassed = 0
                  AND CAST(ls.TIMEPOSTED AS DATE) = CAST(@Date AS DATE)
                ORDER BY ls.TIMEPOSTED DESC";

            try
            {
                using var connection = new SqlConnection(_connectionString);
                var failures = await connection.QueryAsync<FailureDetailViewModel>(sql, new { RWO = rwo, Op = operation, Date = parsedDate.Date });
                return Json(failures);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load failure details for {RWO}", rwo);
                return StatusCode(500, new { message = "Failed to load failure details." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveFailureRemark([FromBody] FailureRemarkEntry entry)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.SerialNumber) || string.IsNullOrWhiteSpace(entry.RWO) || string.IsNullOrWhiteSpace(entry.Operation))
                return BadRequest(new { message = "SerialNumber, RWO, and Operation are required." });

            const string sql = @"
                IF EXISTS (SELECT 1 FROM FailureRemarks WHERE SerialNumber = @SerialNumber AND RWO = @RWO AND Operation = @Operation)
                BEGIN
                    UPDATE FailureRemarks
                    SET RemarkText = @RemarkText, UpdatedAt = GETDATE(), OperatorName = @OperatorName
                    WHERE SerialNumber = @SerialNumber AND RWO = @RWO AND Operation = @Operation
                END
                ELSE
                BEGIN
                    INSERT INTO FailureRemarks (SerialNumber, RWO, Operation, RemarkText, OperatorName)
                    VALUES (@SerialNumber, @RWO, @Operation, @RemarkText, @OperatorName)
                END";

            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.ExecuteAsync(sql, entry);
                return Ok(new { message = "Remark saved successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save failure remark for {SN}", entry.SerialNumber);
                return StatusCode(500, new { message = "Failed to save remark." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetExportData(string operation, string date)
        {
            if (string.IsNullOrWhiteSpace(operation) || !DateTime.TryParse(date, out var parsedDate))
                return BadRequest(new { message = "Invalid export parameters." });

            string sql = $@"
                WITH RawData AS (
                    SELECT
                        SERIALNUMBER,
                        RWO,
                        TIMEPOSTED,
                        STATUS,
                        {OperationCaseExpr} AS OpGroup,
                        DATEPART(HOUR, TIMEPOSTED) AS ProductionHour,
                        ROW_NUMBER() OVER (PARTITION BY SERIALNUMBER, {OperationCaseExpr} ORDER BY TIMEPOSTED ASC) AS TestOrder,
                        MAX(CASE WHEN STATUS = -1 THEN 1 ELSE 0 END) OVER (PARTITION BY SERIALNUMBER, {OperationCaseExpr}) AS EverPassed
                    FROM ICTFCT
                    WHERE CAST(TIMEPOSTED AS DATE) = CAST(@Date AS DATE)
                      AND OPERATION IN ('ICT Test', 'Post EOL Test')
                ),
                HourlyStats AS (
                    SELECT
                        RWO,
                        ProductionHour,
                        COUNT(DISTINCT SERIALNUMBER) AS TotalOutput,
                        COUNT(DISTINCT CASE WHEN TestOrder = 1 THEN SERIALNUMBER END) AS FirstTest,
                        COUNT(DISTINCT CASE WHEN TestOrder = 2 THEN SERIALNUMBER END) AS SecondTest,
                        COUNT(DISTINCT CASE WHEN TestOrder = 3 THEN SERIALNUMBER END) AS ThirdTest,
                        COUNT(DISTINCT CASE WHEN STATUS = 10 AND EverPassed = 0 THEN SERIALNUMBER END) AS FailCount
                    FROM RawData
                    WHERE OpGroup = @Op
                    GROUP BY RWO, ProductionHour
                )
                SELECT
                    h.RWO,
                    h.ProductionHour,
                    h.TotalOutput,
                    h.FirstTest,
                    h.SecondTest,
                    h.ThirdTest,
                    h.FailCount,
                    (SELECT STRING_AGG(CAST(RemarkText AS NVARCHAR(MAX)), ' | ')
                     FROM FailureRemarks
                     WHERE Operation = @Op
                       AND RWO = h.RWO
                       AND CAST(UpdatedAt AS DATE) = CAST(@Date AS DATE)) AS HourlyRemarks
                FROM HourlyStats h
                ORDER BY h.RWO ASC, h.ProductionHour ASC";

            try
            {
                using var connection = new SqlConnection(_connectionString);
                var data = await connection.QueryAsync<IctFctExportRow>(sql, new { Op = operation, Date = parsedDate.Date });
                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to export ICT/FCT data for {Op}", operation);
                return StatusCode(500, new { message = "Failed to export data." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveProjectModel([FromBody] ProjectInfo model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.ModelName))
                return BadRequest(new { message = "Model Name is required." });

            const string sql = @"
                IF NOT EXISTS (SELECT 1 FROM ProjectModels WHERE ModelName = @ModelName)
                BEGIN
                    INSERT INTO ProjectModels (ModelName, Description) VALUES (@ModelName, @Description)
                END
                ELSE
                BEGIN
                    UPDATE ProjectModels SET Description = @Description WHERE ModelName = @ModelName
                END";

            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.ExecuteAsync(sql, model);
                return Ok(new { message = "Project Model saved successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save project model {ModelName}", model.ModelName);
                return StatusCode(500, new { message = "Failed to save project model." });
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
