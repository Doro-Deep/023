using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskScheduler.Domain.Entities;

/// <summary>
/// 任务执行日志实体类
/// 记录任务的每次执行情况，包括成功、失败、重试等信息
/// </summary>
public class TaskLog
{
    /// <summary>
    /// 日志唯一标识ID
    /// </summary>
    [Key]
    public Guid Id { get; set; }

    /// <summary>
    /// 关联的任务ID
    /// </summary>
    public Guid TaskId { get; set; }

    /// <summary>
    /// 任务名称（冗余字段，方便查询）
    /// </summary>
    [MaxLength(100)]
    public string TaskName { get; set; } = string.Empty;

    /// <summary>
    /// 任务组名称（冗余字段）
    /// </summary>
    [MaxLength(50)]
    public string TaskGroup { get; set; } = "DEFAULT";

    /// <summary>
    /// 执行实例ID
    /// </summary>
    [MaxLength(100)]
    public string? InstanceId { get; set; }

    /// <summary>
    /// 执行主机名（集群环境下标识执行节点）
    /// </summary>
    [MaxLength(100)]
    public string? HostName { get; set; }

    /// <summary>
    /// 执行开始时间
    /// </summary>
    public DateTime StartTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 执行结束时间
    /// </summary>
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// 执行耗时（毫秒）
    /// </summary>
    public long? ElapsedMilliseconds { get; set; }

    /// <summary>
    /// 执行状态：0=执行中，1=成功，2=失败，3=已取消
    /// </summary>
    public int ExecuteStatus { get; set; } = 0;

    /// <summary>
    /// 重试次数（本次执行中的重试次数）
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// 是否为重试执行
    /// </summary>
    public bool IsRetry { get; set; } = false;

    /// <summary>
    /// 执行结果消息（成功信息或错误信息）
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// 异常堆栈信息（失败时记录）
    /// </summary>
    public string? ExceptionDetail { get; set; }

    /// <summary>
    /// 任务执行时的参数快照（JSON格式）
    /// </summary>
    public string? TaskParamsSnapshot { get; set; }

    /// <summary>
    /// 触发器类型：0=Cron触发器，1=简单触发器（一次性任务）
    /// </summary>
    public int TriggerType { get; set; } = 0;

    /// <summary>
    /// Cron表达式（Cron触发器时记录）
    /// </summary>
    [MaxLength(100)]
    public string? CronExpression { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 导航属性：关联的任务信息
    /// </summary>
    public virtual TaskInfo? TaskInfo { get; set; }
}
