using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TaskScheduler.Infrastructure.Data;

namespace TaskScheduler.API.Hubs;

/// <summary>
/// 任务监控Hub
/// 提供任务执行状态的实时推送功能
/// 使用SignalR实现WebSocket通信
/// </summary>
public class TaskMonitorHub : Hub
{
    private readonly TaskSchedulerDbContext _dbContext;
    private readonly ILogger<TaskMonitorHub> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public TaskMonitorHub(
        TaskSchedulerDbContext dbContext,
        ILogger<TaskMonitorHub> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// 客户端连接时触发
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("客户端连接到监控Hub: ConnectionId={ConnectionId}", Context.ConnectionId);

        // 发送初始统计数据
        await SendStatisticsAsync();

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// 客户端断开连接时触发
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("客户端断开连接: ConnectionId={ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// 获取实时统计数据
    /// </summary>
    public async Task GetStatistics()
    {
        await SendStatisticsAsync();
    }

    /// <summary>
    /// 获取任务列表
    /// </summary>
    public async Task GetTaskList()
    {
        var tasks = await _dbContext.Tasks
            .OrderByDescending(t => t.CreateTime)
            .Take(100)
            .Select(t => new
            {
                t.Id,
                t.TaskName,
                t.TaskGroup,
                t.CronExpression,
                t.TaskType,
                t.Status,
                t.LastExecuteTime,
                t.NextExecuteTime,
                t.TotalExecuteCount,
                t.SuccessCount,
                t.FailCount,
                t.Priority
            })
            .ToListAsync();

        await Clients.Caller.SendAsync("TaskListReceived", tasks);
    }

    /// <summary>
    /// 获取最近执行日志
    /// </summary>
    /// <param name="count">返回条数</param>
    public async Task GetRecentLogs(int count = 50)
    {
        var logs = await _dbContext.TaskLogs
            .OrderByDescending(l => l.StartTime)
            .Take(count)
            .Select(l => new
            {
                l.Id,
                l.TaskId,
                l.TaskName,
                l.TaskGroup,
                l.HostName,
                l.StartTime,
                l.EndTime,
                l.ElapsedMilliseconds,
                l.ExecuteStatus,
                l.RetryCount,
                l.Message
            })
            .ToListAsync();

        await Clients.Caller.SendAsync("RecentLogsReceived", logs);
    }

    /// <summary>
    /// 订阅任务执行通知
    /// 客户端调用此方法后，会收到所有任务的执行通知
    /// </summary>
    public async Task SubscribeTaskNotifications()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "TaskMonitor");
        _logger.LogInformation("客户端订阅任务通知: ConnectionId={ConnectionId}", Context.ConnectionId);
    }

    /// <summary>
    /// 取消订阅任务执行通知
    /// </summary>
    public async Task UnsubscribeTaskNotifications()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "TaskMonitor");
        _logger.LogInformation("客户端取消订阅任务通知: ConnectionId={ConnectionId}", Context.ConnectionId);
    }

    /// <summary>
    /// 发送统计数据
    /// </summary>
    private async Task SendStatisticsAsync()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var stats = new
        {
            TotalTaskCount = await _dbContext.Tasks.CountAsync(),
            RunningTaskCount = await _dbContext.Tasks.CountAsync(t => t.Status == 1),
            StoppedTaskCount = await _dbContext.Tasks.CountAsync(t => t.Status == 0),
            PausedTaskCount = await _dbContext.Tasks.CountAsync(t => t.Status == 2),
            ActiveNodeCount = await _dbContext.ClusterNodes.CountAsync(n => n.Status == 1),
            TodayTotal = await _dbContext.TaskLogs.CountAsync(l => l.StartTime >= today && l.StartTime < tomorrow),
            TodaySuccess = await _dbContext.TaskLogs.CountAsync(l =>
                l.StartTime >= today && l.StartTime < tomorrow && l.ExecuteStatus == 1),
            TodayFail = await _dbContext.TaskLogs.CountAsync(l =>
                l.StartTime >= today && l.StartTime < tomorrow && l.ExecuteStatus == 2)
        };

        await Clients.Caller.SendAsync("StatisticsReceived", stats);
    }
}

/// <summary>
/// 任务监控通知服务
/// 用于从其他地方发送通知到所有订阅的客户端
/// </summary>
public interface ITaskMonitorNotifier
{
    /// <summary>
    /// 发送任务执行开始通知
    /// </summary>
    Task NotifyTaskStartAsync(Guid taskId, string taskName, string instanceId);

    /// <summary>
    /// 发送任务执行完成通知
    /// </summary>
    Task NotifyTaskCompleteAsync(Guid taskId, string taskName, bool success, long elapsedMs);

    /// <summary>
    /// 发送任务执行失败通知
    /// </summary>
    Task NotifyTaskFailedAsync(Guid taskId, string taskName, string errorMessage);

    /// <summary>
    /// 发送统计更新通知
    /// </summary>
    Task NotifyStatisticsUpdateAsync();
}

/// <summary>
/// 任务监控通知服务实现
/// </summary>
public class TaskMonitorNotifier : ITaskMonitorNotifier
{
    private readonly IHubContext<TaskMonitorHub> _hubContext;
    private readonly ILogger<TaskMonitorNotifier> _logger;

    public TaskMonitorNotifier(
        IHubContext<TaskMonitorHub> hubContext,
        ILogger<TaskMonitorNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyTaskStartAsync(Guid taskId, string taskName, string instanceId)
    {
        _logger.LogDebug("发送任务开始通知: TaskId={TaskId}, TaskName={TaskName}", taskId, taskName);

        await _hubContext.Clients.Group("TaskMonitor").SendAsync("TaskStarted", new
        {
            TaskId = taskId,
            TaskName = taskName,
            InstanceId = instanceId,
            StartTime = DateTime.Now
        });
    }

    public async Task NotifyTaskCompleteAsync(Guid taskId, string taskName, bool success, long elapsedMs)
    {
        _logger.LogDebug("发送任务完成通知: TaskId={TaskId}, Success={Success}", taskId, success);

        await _hubContext.Clients.Group("TaskMonitor").SendAsync("TaskCompleted", new
        {
            TaskId = taskId,
            TaskName = taskName,
            Success = success,
            ElapsedMs = elapsedMs,
            EndTime = DateTime.Now
        });
    }

    public async Task NotifyTaskFailedAsync(Guid taskId, string taskName, string errorMessage)
    {
        _logger.LogDebug("发送任务失败通知: TaskId={TaskId}", taskId);

        await _hubContext.Clients.Group("TaskMonitor").SendAsync("TaskFailed", new
        {
            TaskId = taskId,
            TaskName = taskName,
            ErrorMessage = errorMessage,
            Time = DateTime.Now
        });
    }

    public async Task NotifyStatisticsUpdateAsync()
    {
        await _hubContext.Clients.Group("TaskMonitor").SendAsync("StatisticsUpdated");
    }
}
