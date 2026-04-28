using System.ComponentModel.DataAnnotations;

namespace TaskScheduler.Application.DTOs;

/// <summary>
/// 任务信息创建DTO
/// 用于创建任务时的数据传输
/// </summary>
public class CreateTaskInfoDto
{
    /// <summary>
    /// 任务名称
    /// </summary>
    [Required(ErrorMessage = "任务名称不能为空")]
    [MaxLength(100, ErrorMessage = "任务名称长度不能超过100个字符")]
    public string TaskName { get; set; } = string.Empty;

    /// <summary>
    /// 任务组名称
    /// </summary>
    [MaxLength(50, ErrorMessage = "任务组名称长度不能超过50个字符")]
    public string TaskGroup { get; set; } = "DEFAULT";

    /// <summary>
    /// Cron表达式（用于周期性任务）
    /// </summary>
    [MaxLength(100, ErrorMessage = "Cron表达式长度不能超过100个字符")]
    public string? CronExpression { get; set; }

    /// <summary>
    /// 任务类型：0=周期性任务(Cron)，1=一次性延时任务
    /// </summary>
    [Range(0, 1, ErrorMessage = "任务类型只能是0或1")]
    public int TaskType { get; set; } = 0;

    /// <summary>
    /// 延迟执行时间（秒），仅对一次性延时任务有效
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "延迟时间必须大于0")]
    public int? DelaySeconds { get; set; }

    /// <summary>
    /// 任务执行的目标类名
    /// </summary>
    [Required(ErrorMessage = "目标类名不能为空")]
    [MaxLength(200, ErrorMessage = "目标类名长度不能超过200个字符")]
    public string TargetClass { get; set; } = string.Empty;

    /// <summary>
    /// 任务执行的目标方法名
    /// </summary>
    [Required(ErrorMessage = "目标方法名不能为空")]
    [MaxLength(100, ErrorMessage = "目标方法名长度不能超过100个字符")]
    public string TargetMethod { get; set; } = string.Empty;

    /// <summary>
    /// 任务参数（JSON格式）
    /// </summary>
    public string? TaskParams { get; set; }

    /// <summary>
    /// 任务描述
    /// </summary>
    [MaxLength(500, ErrorMessage = "任务描述长度不能超过500个字符")]
    public string? Description { get; set; }

    /// <summary>
    /// 是否启用失败重试
    /// </summary>
    public bool EnableRetry { get; set; } = false;

    /// <summary>
    /// 最大重试次数
    /// </summary>
    [Range(0, 100, ErrorMessage = "重试次数范围为0-100")]
    public int MaxRetryCount { get; set; } = 3;

    /// <summary>
    /// 重试间隔时间（秒）
    /// </summary>
    [Range(1, 86400, ErrorMessage = "重试间隔时间范围为1-86400秒")]
    public int RetryIntervalSeconds { get; set; } = 60;

    /// <summary>
    /// 任务优先级（1-10，值越大优先级越高）
    /// </summary>
    [Range(1, 10, ErrorMessage = "优先级范围为1-10")]
    public int Priority { get; set; } = 5;

    /// <summary>
    /// 是否为集群任务
    /// </summary>
    public bool IsClusterTask { get; set; } = false;
}

/// <summary>
/// 任务信息更新DTO
/// 用于更新任务时的数据传输
/// </summary>
public class UpdateTaskInfoDto
{
    /// <summary>
    /// 任务名称
    /// </summary>
    [MaxLength(100, ErrorMessage = "任务名称长度不能超过100个字符")]
    public string? TaskName { get; set; }

    /// <summary>
    /// 任务组名称
    /// </summary>
    [MaxLength(50, ErrorMessage = "任务组名称长度不能超过50个字符")]
    public string? TaskGroup { get; set; }

    /// <summary>
    /// Cron表达式（用于周期性任务）
    /// </summary>
    [MaxLength(100, ErrorMessage = "Cron表达式长度不能超过100个字符")]
    public string? CronExpression { get; set; }

    /// <summary>
    /// 延迟执行时间（秒）
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "延迟时间必须大于0")]
    public int? DelaySeconds { get; set; }

    /// <summary>
    /// 任务执行的目标类名
    /// </summary>
    [MaxLength(200, ErrorMessage = "目标类名长度不能超过200个字符")]
    public string? TargetClass { get; set; }

    /// <summary>
    /// 任务执行的目标方法名
    /// </summary>
    [MaxLength(100, ErrorMessage = "目标方法名长度不能超过100个字符")]
    public string? TargetMethod { get; set; }

    /// <summary>
    /// 任务参数（JSON格式）
    /// </summary>
    public string? TaskParams { get; set; }

    /// <summary>
    /// 任务描述
    /// </summary>
    [MaxLength(500, ErrorMessage = "任务描述长度不能超过500个字符")]
    public string? Description { get; set; }

    /// <summary>
    /// 是否启用失败重试
    /// </summary>
    public bool? EnableRetry { get; set; }

    /// <summary>
    /// 最大重试次数
    /// </summary>
    [Range(0, 100, ErrorMessage = "重试次数范围为0-100")]
    public int? MaxRetryCount { get; set; }

    /// <summary>
    /// 重试间隔时间（秒）
    /// </summary>
    [Range(1, 86400, ErrorMessage = "重试间隔时间范围为1-86400秒")]
    public int? RetryIntervalSeconds { get; set; }

    /// <summary>
    /// 任务优先级
    /// </summary>
    [Range(1, 10, ErrorMessage = "优先级范围为1-10")]
    public int? Priority { get; set; }

    /// <summary>
    /// 是否为集群任务
    /// </summary>
    public bool? IsClusterTask { get; set; }
}

/// <summary>
/// 任务信息查询结果DTO
/// 用于返回任务信息给前端
/// </summary>
public class TaskInfoQueryDto
{
    /// <summary>
    /// 任务唯一标识ID
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// 任务名称
    /// </summary>
    public string TaskName { get; set; } = string.Empty;

    /// <summary>
    /// 任务组名称
    /// </summary>
    public string TaskGroup { get; set; } = "DEFAULT";

    /// <summary>
    /// Cron表达式
    /// </summary>
    public string? CronExpression { get; set; }

    /// <summary>
    /// 任务类型：0=周期性任务，1=一次性延时任务
    /// </summary>
    public int TaskType { get; set; }

    /// <summary>
    /// 任务类型名称
    /// </summary>
    public string TaskTypeName => TaskType == 0 ? "周期性任务" : "一次性任务";

    /// <summary>
    /// 延迟执行时间（秒）
    /// </summary>
    public int? DelaySeconds { get; set; }

    /// <summary>
    /// 目标类名
    /// </summary>
    public string TargetClass { get; set; } = string.Empty;

    /// <summary>
    /// 目标方法名
    /// </summary>
    public string TargetMethod { get; set; } = string.Empty;

    /// <summary>
    /// 任务参数
    /// </summary>
    public string? TaskParams { get; set; }

    /// <summary>
    /// 任务描述
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 任务状态：0=停止，1=运行中，2=暂停
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 任务状态名称
    /// </summary>
    public string StatusName => Status switch
    {
        0 => "已停止",
        1 => "运行中",
        2 => "已暂停",
        _ => "未知"
    };

    /// <summary>
    /// 是否启用失败重试
    /// </summary>
    public bool EnableRetry { get; set; }

    /// <summary>
    /// 最大重试次数
    /// </summary>
    public int MaxRetryCount { get; set; }

    /// <summary>
    /// 重试间隔时间（秒）
    /// </summary>
    public int RetryIntervalSeconds { get; set; }

    /// <summary>
    /// 任务优先级
    /// </summary>
    public int Priority { get; set; }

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
    public long TotalExecuteCount { get; set; }

    /// <summary>
    /// 成功执行次数
    /// </summary>
    public long SuccessCount { get; set; }

    /// <summary>
    /// 失败执行次数
    /// </summary>
    public long FailCount { get; set; }

    /// <summary>
    /// 成功率
    /// </summary>
    public double SuccessRate => TotalExecuteCount > 0
        ? Math.Round((double)SuccessCount / TotalExecuteCount * 100, 2)
        : 0;

    /// <summary>
    /// 是否为集群任务
    /// </summary>
    public bool IsClusterTask { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// 更新时间
    /// </summary>
    public DateTime UpdateTime { get; set; }
}

/// <summary>
/// 任务分页查询参数
/// </summary>
public class TaskQueryParamDto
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
    /// 任务名称关键字
    /// </summary>
    public string? TaskName { get; set; }

    /// <summary>
    /// 任务组
    /// </summary>
    public string? TaskGroup { get; set; }

    /// <summary>
    /// 任务状态
    /// </summary>
    public int? Status { get; set; }

    /// <summary>
    /// 任务类型
    /// </summary>
    public int? TaskType { get; set; }
}
