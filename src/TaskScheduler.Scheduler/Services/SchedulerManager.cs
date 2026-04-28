using Quartz;
using Quartz.Impl;
using Quartz.Impl.Matchers;
using TaskScheduler.Domain.Entities;
using TaskScheduler.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TaskScheduler.Scheduler.Jobs;

namespace TaskScheduler.Scheduler.Services;

/// <summary>
/// 调度管理器实现类
/// 基于Quartz.NET实现任务调度功能
/// </summary>
public class SchedulerManager : ISchedulerManager
{
    private readonly ILogger<SchedulerManager> _logger;
    private readonly IServiceProvider _serviceProvider;
    private IScheduler? _scheduler;
    private readonly string _instanceName;

    /// <summary>
    /// 构造函数
    /// </summary>
    public SchedulerManager(
        ILogger<SchedulerManager> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _instanceName = $"Scheduler_{Environment.MachineName}_{Guid.NewGuid():N}";
    }

    /// <summary>
    /// 初始化调度器
    /// </summary>
    public async Task InitializeAsync()
    {
        _logger.LogInformation("初始化调度器: {InstanceName}", _instanceName);

        // 创建调度器工厂
        var properties = new System.Collections.Specialized.NameValueCollection
        {
            { "quartz.scheduler.instanceName", _instanceName },
            { "quartz.threadPool.type", "Quartz.Simpl.SimpleThreadPool, Quartz" },
            { "quartz.threadPool.threadCount", "10" },
            { "quartz.threadPool.threadPriority", "Normal" },
            { "quartz.jobStore.type", "Quartz.Simpl.RAMJobStore, Quartz" }
        };

        var factory = new StdSchedulerFactory(properties);
        _scheduler = await factory.GetScheduler();

        // 使用自定义JobFactory，支持依赖注入
        _scheduler.JobFactory = new MicrosoftDependencyInjectionJobFactory(_serviceProvider);

        _logger.LogInformation("调度器初始化完成");
    }

    /// <summary>
    /// 启动调度器
    /// </summary>
    public async Task StartAsync()
    {
        if (_scheduler == null)
        {
            await InitializeAsync();
        }

        if (_scheduler != null && !_scheduler.IsStarted)
        {
            _logger.LogInformation("启动调度器");
            await _scheduler.Start();
            _logger.LogInformation("调度器已启动");
        }
    }

    /// <summary>
    /// 停止调度器
    /// </summary>
    public async Task StopAsync()
    {
        if (_scheduler != null && !_scheduler.IsShutdown)
        {
            _logger.LogInformation("停止调度器");
            await _scheduler.Shutdown(true);
            _logger.LogInformation("调度器已停止");
        }
    }

    /// <summary>
    /// 添加任务
    /// </summary>
    /// <param name="taskInfo">任务信息</param>
    public async Task AddJobAsync(TaskInfo taskInfo)
    {
        if (_scheduler == null)
        {
            await InitializeAsync();
            await StartAsync();
        }

        if (_scheduler == null)
            throw new InvalidOperationException("调度器未初始化");

        var jobKey = new JobKey(taskInfo.Id.ToString(), taskInfo.TaskGroup);

        // 检查任务是否已存在
        if (await _scheduler.CheckExists(jobKey))
        {
            _logger.LogWarning("任务已存在: {JobKey}", jobKey);
            return;
        }

        // 创建JobDetail
        var jobDataMap = new JobDataMap
        {
            { "TaskId", taskInfo.Id.ToString() },
            { "TaskName", taskInfo.TaskName },
            { "TaskGroup", taskInfo.TaskGroup },
            { "TargetClass", taskInfo.TargetClass },
            { "TargetMethod", taskInfo.TargetMethod },
            { "TaskParams", taskInfo.TaskParams ?? string.Empty },
            { "EnableRetry", taskInfo.EnableRetry.ToString() },
            { "MaxRetryCount", taskInfo.MaxRetryCount.ToString() },
            { "RetryIntervalSeconds", taskInfo.RetryIntervalSeconds.ToString() },
            { "IsClusterTask", taskInfo.IsClusterTask.ToString() }
        };

        var jobDetail = JobBuilder.Create<GenericJob>()
            .WithIdentity(jobKey)
            .WithDescription(taskInfo.Description ?? taskInfo.TaskName)
            .SetJobData(jobDataMap)
            .StoreDurably()
            .RequestRecovery()
            .Build();

        // 创建触发器
        ITrigger trigger;

        if (taskInfo.TaskType == 0)
        {
            // 周期性任务（Cron表达式）
            if (string.IsNullOrEmpty(taskInfo.CronExpression))
            {
                throw new InvalidOperationException("周期性任务必须配置Cron表达式");
            }

            trigger = TriggerBuilder.Create()
                .WithIdentity($"{taskInfo.Id}_Trigger", taskInfo.TaskGroup)
                .WithCronSchedule(taskInfo.CronExpression)
                .WithPriority(taskInfo.Priority)
                .Build();
        }
        else
        {
            // 一次性延时任务
            var delaySeconds = taskInfo.DelaySeconds ?? 5;
            trigger = TriggerBuilder.Create()
                .WithIdentity($"{taskInfo.Id}_Trigger", taskInfo.TaskGroup)
                .StartAt(DateTime.Now.AddSeconds(delaySeconds))
                .WithPriority(taskInfo.Priority)
                .Build();
        }

        // 调度任务
        await _scheduler.ScheduleJob(jobDetail, trigger);

        _logger.LogInformation("任务已添加: TaskId={TaskId}, TaskName={TaskName}, Type={TaskType}",
            taskInfo.Id, taskInfo.TaskName, taskInfo.TaskType);
    }

    /// <summary>
    /// 更新任务
    /// </summary>
    /// <param name="taskInfo">任务信息</param>
    public async Task UpdateJobAsync(TaskInfo taskInfo)
    {
        if (_scheduler == null)
            return;

        var jobKey = new JobKey(taskInfo.Id.ToString(), taskInfo.TaskGroup);

        // 检查任务是否存在
        if (!await _scheduler.CheckExists(jobKey))
        {
            _logger.LogWarning("任务不存在，无法更新: {JobKey}", jobKey);
            return;
        }

        // 获取任务当前状态
        var triggers = await _scheduler.GetTriggersOfJob(jobKey);
        var trigger = triggers.FirstOrDefault();

        // 先删除旧任务
        await _scheduler.DeleteJob(jobKey);

        // 添加更新后的任务
        await AddJobAsync(taskInfo);

        // 如果原任务是暂停状态，保持暂停
        if (trigger != null)
        {
            var triggerState = await _scheduler.GetTriggerState(trigger.Key);
            if (triggerState == TriggerState.Paused)
            {
                await _scheduler.PauseJob(jobKey);
            }
        }

        _logger.LogInformation("任务已更新: TaskId={TaskId}, TaskName={TaskName}",
            taskInfo.Id, taskInfo.TaskName);
    }

    /// <summary>
    /// 删除任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    public async Task DeleteJobAsync(Guid taskId, string taskGroup)
    {
        if (_scheduler == null)
            return;

        var jobKey = new JobKey(taskId.ToString(), taskGroup);

        if (await _scheduler.CheckExists(jobKey))
        {
            await _scheduler.DeleteJob(jobKey);
            _logger.LogInformation("任务已删除: TaskId={TaskId}, Group={Group}", taskId, taskGroup);
        }
    }

    /// <summary>
    /// 暂停任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    public async Task PauseJobAsync(Guid taskId, string taskGroup)
    {
        if (_scheduler == null)
            return;

        var jobKey = new JobKey(taskId.ToString(), taskGroup);

        if (await _scheduler.CheckExists(jobKey))
        {
            await _scheduler.PauseJob(jobKey);
            _logger.LogInformation("任务已暂停: TaskId={TaskId}, Group={Group}", taskId, taskGroup);
        }
    }

    /// <summary>
    /// 恢复任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    public async Task ResumeJobAsync(Guid taskId, string taskGroup)
    {
        if (_scheduler == null)
            return;

        var jobKey = new JobKey(taskId.ToString(), taskGroup);

        if (await _scheduler.CheckExists(jobKey))
        {
            await _scheduler.ResumeJob(jobKey);
            _logger.LogInformation("任务已恢复: TaskId={TaskId}, Group={Group}", taskId, taskGroup);
        }
    }

    /// <summary>
    /// 立即执行一次任务
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    public async Task TriggerJobAsync(Guid taskId, string taskGroup)
    {
        if (_scheduler == null)
            return;

        var jobKey = new JobKey(taskId.ToString(), taskGroup);

        if (await _scheduler.CheckExists(jobKey))
        {
            await _scheduler.TriggerJob(jobKey);
            _logger.LogInformation("任务已触发立即执行: TaskId={TaskId}, Group={Group}", taskId, taskGroup);
        }
    }

    /// <summary>
    /// 检查任务是否存在
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    /// <returns>是否存在</returns>
    public async Task<bool> CheckExistsAsync(Guid taskId, string taskGroup)
    {
        if (_scheduler == null)
            return false;

        var jobKey = new JobKey(taskId.ToString(), taskGroup);
        return await _scheduler.CheckExists(jobKey);
    }

    /// <summary>
    /// 获取任务下次执行时间
    /// </summary>
    /// <param name="taskId">任务ID</param>
    /// <param name="taskGroup">任务组</param>
    /// <returns>下次执行时间</returns>
    public async Task<DateTime?> GetNextFireTimeAsync(Guid taskId, string taskGroup)
    {
        if (_scheduler == null)
            return null;

        var jobKey = new JobKey(taskId.ToString(), taskGroup);
        var triggers = await _scheduler.GetTriggersOfJob(jobKey);

        foreach (var trigger in triggers)
        {
            if (trigger.GetNextFireTimeUtc() != null)
            {
                return trigger.GetNextFireTimeUtc()?.LocalDateTime;
            }
        }

        return null;
    }

    /// <summary>
    /// 获取Cron表达式的下几次执行时间
    /// </summary>
    /// <param name="cronExpression">Cron表达式</param>
    /// <param name="count">获取次数</param>
    /// <returns>执行时间列表</returns>
    public List<DateTime> GetNextFireTimes(string cronExpression, int count = 5)
    {
        var times = new List<DateTime>();

        if (!ValidateCronExpression(cronExpression))
            return times;

        var cron = new CronExpression(cronExpression);
        var nextTimeUtc = DateTime.UtcNow;

        for (var i = 0; i < count; i++)
        {
            var fireTimeUtc = cron.GetTimeAfter(nextTimeUtc);
            if (fireTimeUtc == null)
                break;

            times.Add(fireTimeUtc.Value.LocalDateTime);
            nextTimeUtc = fireTimeUtc.Value.AddSeconds(1);
        }

        return times;
    }

    /// <summary>
    /// 验证Cron表达式是否有效
    /// </summary>
    /// <param name="cronExpression">Cron表达式</param>
    /// <returns>是否有效</returns>
    public bool ValidateCronExpression(string cronExpression)
    {
        return CronExpression.IsValidExpression(cronExpression);
    }

    /// <summary>
    /// 重新加载所有数据库中的任务
    /// 系统启动时调用
    /// </summary>
    public async Task ReloadAllJobsAsync()
    {
        _logger.LogInformation("开始从数据库加载所有任务...");

        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TaskSchedulerDbContext>();

        // 获取所有运行状态的任务
        var runningTasks = await dbContext.Tasks
            .Where(t => t.Status == 1)
            .ToListAsync();

        var loadedCount = 0;
        foreach (var task in runningTasks)
        {
            try
            {
                await AddJobAsync(task);
                loadedCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载任务失败: TaskId={TaskId}, TaskName={TaskName}",
                    task.Id, task.TaskName);
            }
        }

        _logger.LogInformation("任务加载完成，共加载 {Count} 个任务", loadedCount);
    }
}

/// <summary>
/// 支持依赖注入的Job工厂
/// </summary>
public class MicrosoftDependencyInjectionJobFactory : IJobFactory
{
    private readonly IServiceProvider _serviceProvider;

    public MicrosoftDependencyInjectionJobFactory(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public IJob NewJob(TriggerFiredBundle bundle, IScheduler scheduler)
    {
        var jobType = bundle.JobDetail.JobType;
        return (IJob)_serviceProvider.GetRequiredService(jobType);
    }

    public void ReturnJob(IJob job)
    {
        if (job is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}
