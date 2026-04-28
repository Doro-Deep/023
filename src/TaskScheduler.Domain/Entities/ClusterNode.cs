using System.ComponentModel.DataAnnotations;

namespace TaskScheduler.Domain.Entities;

/// <summary>
/// 集群节点实体类
/// 用于管理分布式部署的各节点信息，实现集群任务冲突规避
/// </summary>
public class ClusterNode
{
    /// <summary>
    /// 节点唯一标识ID
    /// </summary>
    [Key]
    public Guid Id { get; set; }

    /// <summary>
    /// 节点名称（主机名或自定义名称）
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string NodeName { get; set; } = string.Empty;

    /// <summary>
    /// 节点IP地址
    /// </summary>
    [MaxLength(50)]
    public string? NodeIp { get; set; }

    /// <summary>
    /// 节点端口号
    /// </summary>
    public int Port { get; set; } = 80;

    /// <summary>
    /// 节点状态：0=离线，1=在线，2=繁忙，3=维护中
    /// </summary>
    public int Status { get; set; } = 0;

    /// <summary>
    /// 节点负载（0-100）
    /// </summary>
    public int Load { get; set; } = 0;

    /// <summary>
    /// 当前执行的任务数量
    /// </summary>
    public int CurrentTaskCount { get; set; } = 0;

    /// <summary>
    /// 最大并发任务数
    /// </summary>
    public int MaxConcurrentTasks { get; set; } = 10;

    /// <summary>
    /// 上次心跳时间
    /// </summary>
    public DateTime? LastHeartbeatTime { get; set; }

    /// <summary>
    /// 心跳间隔（秒）
    /// </summary>
    public int HeartbeatIntervalSeconds { get; set; } = 30;

    /// <summary>
    /// 节点启动时间
    /// </summary>
    public DateTime? StartupTime { get; set; }

    /// <summary>
    /// 节点描述
    /// </summary>
    [MaxLength(200)]
    public string? Description { get; set; }

    /// <summary>
    /// 节点权重（用于负载均衡）
    /// </summary>
    public int Weight { get; set; } = 1;

    /// <summary>
    /// 是否为主节点
    /// </summary>
    public bool IsMaster { get; set; } = false;

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 更新时间
    /// </summary>
    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
