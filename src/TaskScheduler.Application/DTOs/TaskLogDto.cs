using System.ComponentModel.DataAnnotations;

namespace TaskScheduler.Application.DTOs;

/// <summary>
/// 任务日志查询结果DTO
/// </summary>
public class TaskLogQueryDto
{
    /// <summary>
    /// 日志ID
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// 任务ID
    /// </summary>
    public Guid TaskId { get; set; }

    /// <summary>
    /// 任务名称
    /// </summary>
    public string TaskName { get; set; } = string.Empty;

    /// <summary>
    /// 任务组
    /// </summary>
    public string TaskGroup { get; set; } = "DEFAULT";

    /// <summary>
    /// 执行实例ID
    /// </summary>
    public string? InstanceId { get; set; }

    /// <summary>
    /// 执行主机名
    /// </summary>
    public string? HostName { get; set; }

    /// <summary>
    /// 执行开始时间
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// 执行结束时间
    /// </summary>
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// 执行耗时（毫秒）
    /// </summary>
    public long? ElapsedMilliseconds { get; set; }

    /// <summary>
    /// 执行耗时格式化（秒）
    /// </summary>
    public string ElapsedTimeFormatted => ElapsedMilliseconds.HasValue
        ? $"{ElapsedMilliseconds.Value / 1000.0:F3}秒"
        : "-";

    /// <summary>
    /// 执行状态：0=执行中，1=成功，2=失败，3=已取消
    /// </summary>
    public int ExecuteStatus { get; set; }

    /// <summary>
    /// 执行状态名称
    /// </summary>
    public string ExecuteStatusName => ExecuteStatus switch
    {
        0 => "执行中",
        1 => "成功",
        2 => "失败",
        3 => "已取消",
        _ => "未知"
    };

    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// 是否为重试执行
    /// </summary>
    public bool IsRetry { get; set; }

    /// <summary>
    /// 执行结果消息
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// 异常堆栈信息
    /// </summary>
    public string? ExceptionDetail { get; set; }

    /// <summary>
    /// 任务参数快照
    /// </summary>
    public string? TaskParamsSnapshot { get; set; }

    /// <summary>
    /// 触发器类型
    /// </summary>
    public int TriggerType { get; set; }

    /// <summary>
    /// Cron表达式
    /// </summary>
    public string? CronExpression { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; }
}

/// <summary>
/// 任务日志分页查询参数
/// </summary>
public class TaskLogQueryParamDto
{
    /// <summary>
    /// 页码
    /// </summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>
    /// 每页数量
    /// </summary>
    public int PageSize { get; set; } = 20;

    /// <summary>
    /// 任务ID
    /// </summary>
    public Guid? TaskId { get; set; }

    /// <summary>
    /// 任务名称关键字
    /// </summary>
    public string? TaskName { get; set; }

    /// <summary>
    /// 执行状态
    /// </summary>
    public int? ExecuteStatus { get; set; }

    /// <summary>
    /// 开始时间
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 结束时间
    /// </summary>
    public DateTime? EndTime { get; set; }
}

/// <summary>
/// 任务执行统计DTO
/// </summary>
public class TaskStatisticsDto
{
    /// <summary>
    /// 任务总数
    /// </summary>
    public int TotalTaskCount { get; set; }

    /// <summary>
    /// 运行中任务数
    /// </summary>
    public int RunningTaskCount { get; set; }

    /// <summary>
    /// 已停止任务数
    /// </summary>
    public int StoppedTaskCount { get; set; }

    /// <summary>
    /// 今日执行次数
    /// </summary>
    public long TodayExecuteCount { get; set; }

    /// <summary>
    /// 今日成功次数
    /// </summary>
    public long TodaySuccessCount { get; set; }

    /// <summary>
    /// 今日失败次数
    /// </summary>
    public long TodayFailCount { get; set; }

    /// <summary>
    /// 今日成功率
    /// </summary>
    public double TodaySuccessRate => TodayExecuteCount > 0
        ? Math.Round((double)TodaySuccessCount / TodayExecuteCount * 100, 2)
        : 0;

    /// <summary>
    /// 活跃节点数
    /// </summary>
    public int ActiveNodeCount { get; set; }
}
