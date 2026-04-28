using System.Reflection;
using Quartz;
using TaskScheduler.Domain.Entities;
using TaskScheduler.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace TaskScheduler.Scheduler.Jobs;

/// <summary>
/// 通用任务执行Job
/// 实现Quartz.NET的IJob接口，负责执行具体的任务逻辑
/// 支持反射调用目标方法、失败重试、日志记录等功能
/// </summary>
[DisallowConcurrentExecution]
public class GenericJob : IJob
{
    private readonly ILogger<GenericJob> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly string _instanceId;
    private readonly string _hostName;

    /// <summary>
    /// 构造函数
    /// </summary>
    public GenericJob(
        ILogger<GenericJob> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _instanceId = Guid.NewGuid().ToString();
        _hostName = Environment.MachineName;
    }

    /// <summary>
    /// 执行任务
    /// </summary>
    /// <param name="context">任务执行上下文</param>
    public async Task Execute(IJobExecutionContext context)
    {
        var taskId = Guid.Empty;
        TaskLog? taskLog = null;
        var startTime = DateTime.Now;

        try
        {
            // 从JobDataMap中获取任务信息
            var jobDataMap = context.JobDetail.JobDataMap;
            taskId = Guid.Parse(jobDataMap.GetString("TaskId") ?? Guid.Empty.ToString());
            var taskName = jobDataMap.GetString("TaskName") ?? string.Empty;
            var taskGroup = jobDataMap.GetString("TaskGroup") ?? "DEFAULT";
            var targetClass = jobDataMap.GetString("TargetClass") ?? string.Empty;
            var targetMethod = jobDataMap.GetString("TargetMethod") ?? string.Empty;
            var taskParams = jobDataMap.GetString("TaskParams");
            var enableRetry = jobDataMap.GetBoolean("EnableRetry");
            var maxRetryCount = jobDataMap.GetIntValueFromString("MaxRetryCount");
            var retryIntervalSeconds = jobDataMap.GetIntValueFromString("RetryIntervalSeconds");
            var isClusterTask = jobDataMap.GetBooleanValueFromString("IsClusterTask");

            _logger.LogInformation("开始执行任务: TaskId={TaskId}, TaskName={TaskName}, Group={TaskGroup}",
                taskId, taskName, taskGroup);

            // 创建作用域，获取DbContext
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<TaskSchedulerDbContext>();

            // 获取任务信息
            var taskInfo = await dbContext.Tasks.FindAsync(taskId);
            if (taskInfo == null)
            {
                _logger.LogWarning("任务不存在: TaskId={TaskId}", taskId);
                return;
            }

            // 集群任务：尝试获取分布式锁
            if (isClusterTask)
            {
                var lockAcquired = await TryAcquireDistributedLock(dbContext, taskId, taskName);
                if (!lockAcquired)
                {
                    _logger.LogInformation("任务{TaskName}已被其他节点占用，跳过本次执行", taskName);
                    return;
                }
            }

            // 创建执行日志
            taskLog = new TaskLog
            {
                Id = Guid.NewGuid(),
                TaskId = taskId,
                TaskName = taskName,
                TaskGroup = taskGroup,
                InstanceId = _instanceId,
                HostName = _hostName,
                StartTime = startTime,
                ExecuteStatus = 0,
                RetryCount = 0,
                IsRetry = false,
                TaskParamsSnapshot = taskParams,
                TriggerType = taskInfo.TaskType,
                CronExpression = taskInfo.CronExpression,
                CreateTime = DateTime.Now
            };
            dbContext.TaskLogs.Add(taskLog);
            await dbContext.SaveChangesAsync();

            // 执行任务（支持重试）
            var executionResult = await ExecuteWithRetryAsync(
                targetClass,
                targetMethod,
                taskParams,
                enableRetry,
                maxRetryCount,
                retryIntervalSeconds,
                dbContext,
                taskLog);

            // 更新任务统计
            await UpdateTaskStatistics(dbContext, taskId, executionResult.Success, startTime);

            // 更新执行日志
            taskLog.EndTime = DateTime.Now;
            taskLog.ElapsedMilliseconds = (long)(DateTime.Now - startTime).TotalMilliseconds;
            taskLog.ExecuteStatus = executionResult.Success ? 1 : 2;
            taskLog.Message = executionResult.Message;
            taskLog.ExceptionDetail = executionResult.ExceptionDetail;
            taskLog.RetryCount = executionResult.RetryCount;

            await dbContext.SaveChangesAsync();

            // 释放分布式锁
            if (isClusterTask)
            {
                await ReleaseDistributedLock(dbContext, taskId);
            }

            _logger.LogInformation("任务执行完成: TaskId={TaskId}, Success={Success}, Elapsed={Elapsed}ms",
                taskId, executionResult.Success, taskLog.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "任务执行异常: TaskId={TaskId}", taskId);

            // 尝试更新日志
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<TaskSchedulerDbContext>();

                if (taskLog != null)
                {
                    taskLog.EndTime = DateTime.Now;
                    taskLog.ElapsedMilliseconds = (long)(DateTime.Now - startTime).TotalMilliseconds;
                    taskLog.ExecuteStatus = 2;
                    taskLog.Message = "任务执行发生异常";
                    taskLog.ExceptionDetail = ex.ToString();
                    dbContext.Update(taskLog);
                }

                // 更新任务统计
                await UpdateTaskStatistics(dbContext, taskId, false, startTime);
                await dbContext.SaveChangesAsync();
            }
            catch (Exception logEx)
            {
                _logger.LogError(logEx, "更新任务日志失败");
            }
        }
    }

    /// <summary>
    /// 带重试机制的任务执行
    /// </summary>
    private async Task<ExecutionResult> ExecuteWithRetryAsync(
        string targetClass,
        string targetMethod,
        string? taskParams,
        bool enableRetry,
        int maxRetryCount,
        int retryIntervalSeconds,
        TaskSchedulerDbContext dbContext,
        TaskLog taskLog)
    {
        var retryCount = 0;
        Exception? lastException = null;

        while (true)
        {
            try
            {
                // 反射调用目标方法
                var result = await InvokeTargetMethodAsync(targetClass, targetMethod, taskParams);
                return new ExecutionResult
                {
                    Success = true,
                    Message = string.IsNullOrEmpty(result) ? "执行成功" : result,
                    RetryCount = retryCount
                };
            }
            catch (Exception ex)
            {
                lastException = ex;
                _logger.LogWarning(ex, "任务执行失败，第{RetryCount}次尝试", retryCount + 1);

                // 检查是否需要重试
                if (!enableRetry || retryCount >= maxRetryCount)
                {
                    return new ExecutionResult
                    {
                        Success = false,
                        Message = $"执行失败: {ex.Message}",
                        ExceptionDetail = ex.ToString(),
                        RetryCount = retryCount
                    };
                }

                // 等待重试间隔
                retryCount++;
                taskLog.RetryCount = retryCount;
                taskLog.IsRetry = true;
                await dbContext.SaveChangesAsync();

                await Task.Delay(retryIntervalSeconds * 1000);
            }
        }
    }

    /// <summary>
    /// 反射调用目标方法
    /// </summary>
    private async Task<string?> InvokeTargetMethodAsync(string targetClass, string targetMethod, string? taskParams)
    {
        // 解析目标类型
        var type = Type.GetType(targetClass);
        if (type == null)
        {
            throw new InvalidOperationException($"找不到类型: {targetClass}");
        }

        // 解析参数
        var parameters = ParseParameters(taskParams);

        // 获取方法
        var method = type.GetMethod(targetMethod, parameters.Select(p => p.GetType()).ToArray());
        if (method == null)
        {
            throw new InvalidOperationException($"找不到方法: {targetMethod} in {targetClass}");
        }

        // 创建实例（从依赖注入容器获取或直接创建）
        object? instance;
        try
        {
            instance = _serviceProvider.GetService(type);
        }
        catch
        {
            instance = Activator.CreateInstance(type);
        }

        if (instance == null)
        {
            throw new InvalidOperationException($"无法创建类型实例: {targetClass}");
        }

        // 调用方法
        var result = method.Invoke(instance, parameters.ToArray());

        // 处理异步方法
        if (result is Task task)
        {
            await task;

            // 获取Task<T>的结果
            var taskType = task.GetType();
            if (taskType.IsGenericType)
            {
                var resultProperty = taskType.GetProperty("Result");
                var taskResult = resultProperty?.GetValue(task);
                return taskResult?.ToString();
            }
            return null;
        }

        return result?.ToString();
    }

    /// <summary>
    /// 解析参数
    /// </summary>
    private List<object> ParseParameters(string? taskParams)
    {
        var parameters = new List<object>();

        if (string.IsNullOrEmpty(taskParams))
            return parameters;

        try
        {
            // 解析JSON数组参数
            var jsonParams = JsonConvert.DeserializeObject<List<object>>(taskParams);
            if (jsonParams != null)
            {
                parameters.AddRange(jsonParams);
            }
        }
        catch
        {
            // 如果不是JSON数组，作为单个字符串参数
            parameters.Add(taskParams);
        }

        return parameters;
    }

    /// <summary>
    /// 尝试获取分布式锁
    /// </summary>
    private async Task<bool> TryAcquireDistributedLock(TaskSchedulerDbContext dbContext, Guid taskId, string taskName)
    {
        try
        {
            var now = DateTime.Now;
            var existingLock = await dbContext.TaskLocks.FindAsync(taskId);

            if (existingLock == null)
            {
                // 创建新锁
                var newLock = new TaskLock
                {
                    TaskId = taskId,
                    LockName = taskName,
                    OwnerNodeId = null,
                    OwnerNodeName = _hostName,
                    LockTime = now,
                    ExpireTime = now.AddMinutes(30),
                    Version = 1,
                    Status = 1,
                    HoldCount = 1,
                    UpdateTime = now
                };
                dbContext.TaskLocks.Add(newLock);
                await dbContext.SaveChangesAsync();
                return true;
            }

            // 检查锁是否过期或未被持有
            if (existingLock.Status == 0 || existingLock.ExpireTime < now)
            {
                existingLock.OwnerNodeName = _hostName;
                existingLock.LockTime = now;
                existingLock.ExpireTime = now.AddMinutes(30);
                existingLock.Version++;
                existingLock.Status = 1;
                existingLock.HoldCount = 1;
                existingLock.UpdateTime = now;

                await dbContext.SaveChangesAsync();
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取分布式锁失败");
            return false;
        }
    }

    /// <summary>
    /// 释放分布式锁
    /// </summary>
    private async Task ReleaseDistributedLock(TaskSchedulerDbContext dbContext, Guid taskId)
    {
        try
        {
            var taskLock = await dbContext.TaskLocks.FindAsync(taskId);
            if (taskLock != null && taskLock.OwnerNodeName == _hostName)
            {
                taskLock.Status = 0;
                taskLock.HoldCount = 0;
                taskLock.UpdateTime = DateTime.Now;
                await dbContext.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "释放分布式锁失败");
        }
    }

    /// <summary>
    /// 更新任务统计信息
    /// </summary>
    private async Task UpdateTaskStatistics(TaskSchedulerDbContext dbContext, Guid taskId, bool success, DateTime executeTime)
    {
        if (taskId == Guid.Empty)
            return;

        var taskInfo = await dbContext.Tasks.FindAsync(taskId);
        if (taskInfo == null)
            return;

        taskInfo.TotalExecuteCount++;
        taskInfo.LastExecuteTime = executeTime;

        if (success)
        {
            taskInfo.SuccessCount++;
        }
        else
        {
            taskInfo.FailCount++;
        }

        taskInfo.UpdateTime = DateTime.Now;
        dbContext.Update(taskInfo);
    }
}

/// <summary>
/// 执行结果
/// </summary>
internal class ExecutionResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? ExceptionDetail { get; set; }
    public int RetryCount { get; set; }
}
