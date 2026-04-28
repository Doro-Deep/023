using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace TaskScheduler.Application.Jobs;

/// <summary>
/// 示例任务类集合
/// 提供各种类型的示例任务，用于测试和演示
/// </summary>
public class SampleJobs
{
    private readonly ILogger<SampleJobs> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public SampleJobs(ILogger<SampleJobs> logger)
    {
        _logger = logger;
    }

    #region 简单任务示例

    /// <summary>
    /// 简单测试任务 - 输出Hello World
    /// 无参数，无返回值
    /// </summary>
    public void HelloWorld()
    {
        _logger.LogInformation("=================================");
        _logger.LogInformation("Hello World! 任务执行成功!");
        _logger.LogInformation("执行时间: {Time}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        _logger.LogInformation("=================================");
    }

    /// <summary>
    /// 简单测试任务 - 异步版本
    /// </summary>
    public async Task HelloWorldAsync()
    {
        await Task.Delay(100);
        _logger.LogInformation("=================================");
        _logger.LogInformation("Hello World! 异步任务执行成功!");
        _logger.LogInformation("执行时间: {Time}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        _logger.LogInformation("=================================");
    }

    #endregion

    #region 带参数的任务示例

    /// <summary>
    /// 带参数的任务示例
    /// </summary>
    /// <param name="name">名称</param>
    /// <param name="count">次数</param>
    public void TaskWithParameters(string name, int count)
    {
        _logger.LogInformation("开始执行带参数的任务");
        _logger.LogInformation("参数: name={Name}, count={Count}", name, count);

        for (int i = 1; i <= count; i++)
        {
            _logger.LogInformation("[{Current}/{Total}] Hello, {Name}!", i, count, name);
            Thread.Sleep(1000);
        }

        _logger.LogInformation("带参数的任务执行完成");
    }

    /// <summary>
    /// 带JSON参数的任务示例
    /// </summary>
    /// <param name="jsonParams">JSON格式的参数字符串</param>
    public void TaskWithJsonParams(string jsonParams)
    {
        _logger.LogInformation("开始执行带JSON参数的任务");
        _logger.LogInformation("原始参数: {Params}", jsonParams);

        try
        {
            var paramsDict = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonParams);
            if (paramsDict != null)
            {
                foreach (var kvp in paramsDict)
                {
                    _logger.LogInformation("参数: {Key} = {Value}", kvp.Key, kvp.Value);
                }
            }

            _logger.LogInformation("带JSON参数的任务执行完成");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "解析JSON参数失败");
            throw;
        }
    }

    #endregion

    #region 有返回值的任务示例

    /// <summary>
    /// 有返回值的任务示例
    /// </summary>
    /// <returns>返回字符串</returns>
    public string TaskWithReturnValue()
    {
        _logger.LogInformation("执行有返回值的任务");

        var result = $"任务执行成功，时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
        _logger.LogInformation("返回结果: {Result}", result);

        return result;
    }

    /// <summary>
    /// 有返回值的异步任务示例
    /// </summary>
    public async Task<string> TaskWithReturnValueAsync()
    {
        await Task.Delay(500);
        _logger.LogInformation("执行有返回值的异步任务");

        var result = $"异步任务执行成功，时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
        _logger.LogInformation("返回结果: {Result}", result);

        return result;
    }

    #endregion

    #region 失败重试任务示例

    /// <summary>
    /// 模拟偶尔失败的任务
    /// 用于测试失败重试机制
    /// </summary>
    /// <param name="failUntil">第几次执行才成功</param>
    private static int _executionCount = 0;

    public void TaskWithRandomFailure(int failUntil = 3)
    {
        _executionCount++;

        _logger.LogInformation("第 {Count} 次执行任务", _executionCount);

        if (_executionCount < failUntil)
        {
            var errorMsg = $"模拟失败，第 {_executionCount} 次执行失败（将在第 {failUntil} 次成功）";
            _logger.LogError(errorMsg);
            throw new InvalidOperationException(errorMsg);
        }

        _logger.LogInformation("任务执行成功！共重试了 {Count} 次", _executionCount - 1);
        _executionCount = 0;
    }

    /// <summary>
    /// 总是失败的任务
    /// 用于测试最大重试次数限制
    /// </summary>
    public void TaskAlwaysFail()
    {
        _logger.LogError("任务执行失败（这是一个总是失败的任务）");
        throw new InvalidOperationException("这是一个故意设置的失败任务，用于测试重试机制");
    }

    #endregion

    #region 耗时任务示例

    /// <summary>
    /// 模拟长时间运行的任务
    /// 用于测试任务执行状态监控
    /// </summary>
    /// <param name="seconds">执行时长（秒）</param>
    public async Task LongRunningTask(int seconds = 10)
    {
        _logger.LogInformation("开始执行长时间任务，预计耗时 {Seconds} 秒", seconds);

        for (int i = 1; i <= seconds; i++)
        {
            await Task.Delay(1000);
            _logger.LogInformation("任务执行进度: {Current}s / {Total}s ({Percent}%)",
                i, seconds, Math.Round((double)i / seconds * 100, 1));
        }

        _logger.LogInformation("长时间任务执行完成");
    }

    #endregion

    #region 数据库操作任务示例

    /// <summary>
    /// 模拟数据备份任务
    /// </summary>
    public void BackupDataTask()
    {
        _logger.LogInformation("=================================");
        _logger.LogInformation("开始执行数据备份任务");
        _logger.LogInformation("备份时间: {Time}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

        // 模拟备份过程
        var tables = new[] { "Users", "Orders", "Products", "Logs" };
        foreach (var table in tables)
        {
            _logger.LogInformation("正在备份表: {Table}", table);
            Thread.Sleep(500);
        }

        _logger.LogInformation("数据备份完成");
        _logger.LogInformation("=================================");
    }

    /// <summary>
    /// 模拟发送邮件任务
    /// </summary>
    /// <param name="to">收件人</param>
    /// <param name="subject">主题</param>
    /// <param name="body">内容</param>
    public void SendEmailTask(string to, string subject, string body)
    {
        _logger.LogInformation("=================================");
        _logger.LogInformation("开始发送邮件");
        _logger.LogInformation("收件人: {To}", to);
        _logger.LogInformation("主题: {Subject}", subject);
        _logger.LogInformation("内容: {Body}", body.Length > 100 ? body[..100] + "..." : body);

        // 模拟发送过程
        Thread.Sleep(1000);

        _logger.LogInformation("邮件发送成功");
        _logger.LogInformation("=================================");
    }

    #endregion

    #region 定时报告任务示例

    /// <summary>
    /// 生成每日报告任务
    /// </summary>
    public void GenerateDailyReportTask()
    {
        _logger.LogInformation("=================================");
        _logger.LogInformation("生成每日统计报告");
        _logger.LogInformation("报告日期: {Date}", DateTime.Today.ToString("yyyy-MM-dd"));

        // 模拟生成报告
        var reportData = new
        {
            Date = DateTime.Today,
            TotalUsers = 1250,
            NewUsersToday = 45,
            TotalOrders = 8920,
            OrdersToday = 156,
            RevenueToday = 45800.50
        };

        _logger.LogInformation("总用户数: {Users}", reportData.TotalUsers);
        _logger.LogInformation("今日新增用户: {Users}", reportData.NewUsersToday);
        _logger.LogInformation("今日订单数: {Orders}", reportData.OrdersToday);
        _logger.LogInformation("今日收入: {Revenue:C}", reportData.RevenueToday);

        _logger.LogInformation("报告生成完成");
        _logger.LogInformation("=================================");
    }

    #endregion
}
