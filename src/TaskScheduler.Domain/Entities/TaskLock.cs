using System.ComponentModel.DataAnnotations;

namespace TaskScheduler.Domain.Entities;

/// <summary>
/// 任务锁实体类
/// 用于实现分布式锁，避免集群环境下同一任务被多个节点同时执行
/// 采用数据库级别的乐观锁机制
/// </summary>
public class TaskLock
{
    /// <summary>
    /// 锁唯一标识ID（与任务ID相同）
    /// </summary>
    [Key]
    public Guid TaskId { get; set; }

    /// <summary>
    /// 锁名称（任务名称）
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string LockName { get; set; } = string.Empty;

    /// <summary>
    /// 持有锁的节点ID
    /// </summary>
    public Guid? OwnerNodeId { get; set; }

    /// <summary>
    /// 持有锁的节点名称
    /// </summary>
    [MaxLength(100)]
    public string? OwnerNodeName { get; set; }

    /// <summary>
    /// 锁获取时间
    /// </summary>
    public DateTime? LockTime { get; set; }

    /// <summary>
    /// 锁过期时间
    /// </summary>
    public DateTime? ExpireTime { get; set; }

    /// <summary>
    /// 锁版本号（用于乐观锁）
    /// </summary>
    public int Version { get; set; } = 0;

    /// <summary>
    /// 锁状态：0=未锁定，1=已锁定
    /// </summary>
    public int Status { get; set; } = 0;

    /// <summary>
    /// 锁持有次数（重入锁支持）
    /// </summary>
    public int HoldCount { get; set; } = 0;

    /// <summary>
    /// 最后更新时间
    /// </summary>
    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
