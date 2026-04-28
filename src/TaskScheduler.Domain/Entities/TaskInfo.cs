using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskScheduler.Domain.Entities;

/// <summary>
/// 任务信息实体类
/// 存储定时任务的基本配置信息
/// </summary>
public class TaskInfo
{
    /// <summary>
    /// 任务唯一标识ID
    /// </summary>
    [Key]
    public Guid Id { get; set; }

    /// <summary>
    /// 任务名称
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TaskName { get; set; } = string.Empty;

    /// <summary>
    /// 任务组名称
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string TaskGroup { get; set; } = "DEFAULT";

    /// <summary>
    /// Cron表达式（用于周期性任务）
    /// </summary>
    [MaxLength(100)]
    public string? CronExpression { get; set; }

    /// <summary>
    /// 任务类型：0=周期性任务(Cron)，1=一次性延时任务
    /// </summary>
    public int TaskType { get; set; } = 0;

    /// <summary>
    /// 延迟执行时间（秒），仅对一次性延时任务有效
    /// </summary>
    public int? DelaySeconds { get; set; }

    /// <summary>
    /// 任务执行的目标类名
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string TargetClass { get; set; } = string.Empty;

    /// <summary>
    /// 任务执行的目标方法名
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string TargetMethod { get; set; } = string.Empty;

    /// <summary>
    /// 任务参数（JSON格式）
    /// </summary>
    public string? TaskParams { get; set; }

    /// <summary>
    /// 任务描述
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// 任务状态：0=停止，1=运行中，2=暂停
    /// </summary>
    public int Status { get; set; } = 0;

    /// <summary>
    /// 是否启用失败重试
    /// </summary>
    public bool EnableRetry { get; set; } = false;

    /// <summary>
    /// 最大重试次数
    /// </summary>
    public int MaxRetryCount { get; set; } = 3;

    /// <summary>
    /// 重试间隔时间（秒）
    /// </summary>
    public int RetryIntervalSeconds { get; set; } = 60;

    /// <summary>
    /// 任务优先级
    /// </summary>
    public int Priority { get; set; } = 5;

    /// <summary>
    /// 上次执行时间
    /// </summary>
    public DateTime? LastExecuteTime { get; set; }

    /// <summary>
    /// 下次执行时间
    /// </summary>
    public DateTime? NextExecuteTime { get; set; }

    /// <summary>
    /// 总共执行次数
    /// </summary>
    public long TotalExecuteCount { get; set; } = 0;

    /// <summary>
    /// 成功执行次数
    /// </summary>
    public long SuccessCount { get; set; } = 0;

    /// <summary>
    /// 失败执行次数
    /// </summary>
    public long FailCount { get; set; } = 0;

    /// <summary>
    /// 是否为集群任务
    /// </summary>
    public bool IsClusterTask { get; set; } = false;

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 更新时间
    /// </summary>
    public DateTime UpdateTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 创建人ID
    /// </summary>
    public Guid? CreateUserId { get; set; }

    /// <summary>
    /// 导航属性：任务执行日志列表
    /// </summary>
    public virtual ICollection<TaskLog> TaskLogs { get; set; } = new List<TaskLog>();
}
