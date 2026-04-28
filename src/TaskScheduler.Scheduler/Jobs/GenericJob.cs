using System.Collections.Concurrent;
using System.Data;
using System.Reflection;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Quartz;
using TaskScheduler.Domain.Entities;
using TaskScheduler.Infrastructure.Data;

namespace TaskScheduler.Scheduler.Jobs;

/// <summary>
/// 通用任务执行Job
/// 实现Quartz.NET的IJob接口，负责执行具体的任务逻辑
/// 
/// 【优化说明】
/// 1. 分布式锁：使用原生SQL + 行锁 + OUTPUT子句确保原子性
/// 2. 反射缓存：使用ConcurrentDictionary缓存Type和MethodInfo
/// 3. 重试日志：重试过程中不频繁写数据库，只在最终状态更新
/// 4. 异步方法：使用更安全的方式获取异步结果
/// </summary>
[DisallowConcurrentExecution]
public class GenericJob : IJob
{
    private readonly ILogger<GenericJob> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly string _instanceId;
    private readonly string _hostName;

    private static readonly ConcurrentDictionary<string, Type> _typeCache = new();
    private static readonly ConcurrentDictionary<(Type, string, int), MethodInfo> _methodCache = new();
    private static readonly ConcurrentDictionary<Type, Func<Task, object?>> _taskResultAccessors = new();

    public GenericJob(
        ILogger<GenericJob> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _instanceId = Guid.NewGuid().ToString();
        _hostName = Environment.MachineName;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        var taskId = Guid.Empty;
        TaskLog? taskLog = null;
        var startTime = DateTime.Now;

        try
        {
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

            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<TaskSchedulerDbContext>();

            var taskInfo = await dbContext.Tasks.FindAsync(taskId);
            if (taskInfo == null)
            {
                _logger.LogWarning("任务不存在: TaskId={TaskId}", taskId);
                return;
            }

            if (isClusterTask)
            {
                var connectionString = dbContext.Database.GetConnectionString();
                var lockAcquired = await TryAcquireDistributedLockAtomic(connectionString, taskId, taskName);
                if (!lockAcquired)
                {
                    _logger.LogInformation("任务{TaskName}已被其他节点占用，跳过本次执行", taskName);
                    return;
                }
            }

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

            var executionResult = await ExecuteWithRetryOptimized(
                targetClass,
                targetMethod,
                taskParams,
                enableRetry,
                maxRetryCount,
                retryIntervalSeconds,
                dbContext,
                taskLog);

            await UpdateTaskStatistics(dbContext, taskId, executionResult.Success, startTime);

            taskLog.EndTime = DateTime.Now;
            taskLog.ElapsedMilliseconds = (long)(DateTime.Now - startTime).TotalMilliseconds;
            taskLog.ExecuteStatus = executionResult.Success ? 1 : 2;
            taskLog.Message = executionResult.Message;
            taskLog.ExceptionDetail = executionResult.ExceptionDetail;
            taskLog.RetryCount = executionResult.RetryCount;

            await dbContext.SaveChangesAsync();

            if (isClusterTask)
            {
                var connectionString = dbContext.Database.GetConnectionString();
                await ReleaseDistributedLockAtomic(connectionString, taskId);
            }

            _logger.LogInformation("任务执行完成: TaskId={TaskId}, Success={Success}, Elapsed={Elapsed}ms",
                taskId, executionResult.Success, taskLog.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "任务执行异常: TaskId={TaskId}", taskId);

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

                await UpdateTaskStatistics(dbContext, taskId, false, startTime);
                await dbContext.SaveChangesAsync();
            }
            catch (Exception logEx)
            {
                _logger.LogError(logEx, "更新任务日志失败");
            }
        }
    }

    #region 优化1：带重试的任务执行（不频繁写数据库）

    /// <summary>
    /// 【优化后】带重试机制的任务执行
    /// 改进：重试过程中不频繁写入数据库，只在内存中记录重试次数
    /// 最终结果一次性写入
    /// </summary>
    private async Task<ExecutionResult> ExecuteWithRetryOptimized(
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
        var lastErrorMessage = string.Empty;

        while (true)
        {
            try
            {
                var result = await InvokeTargetMethodOptimized(targetClass, targetMethod, taskParams);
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
                lastErrorMessage = ex.Message;
                _logger.LogWarning(ex, "任务执行失败，第{RetryCount}次尝试", retryCount + 1);

                if (!enableRetry || retryCount >= maxRetryCount)
                {
                    return new ExecutionResult
                    {
                        Success = false,
                        Message = $"执行失败（重试{retryCount}次）: {lastErrorMessage}",
                        ExceptionDetail = lastException.ToString(),
                        RetryCount = retryCount
                    };
                }

                retryCount++;
                _logger.LogInformation("等待 {Seconds} 秒后进行第 {RetryCount} 次重试...",
                    retryIntervalSeconds, retryCount);

                await Task.Delay(retryIntervalSeconds * 1000);
            }
        }
    }

    #endregion

    #region 优化2：反射调用（带缓存）

    /// <summary>
    /// 【优化后】反射调用目标方法
    /// 改进：使用ConcurrentDictionary缓存Type和MethodInfo
    /// 避免每次执行都重新解析类型和方法
    /// </summary>
    private async Task<string?> InvokeTargetMethodOptimized(string targetClass, string targetMethod, string? taskParams)
    {
        var type = GetTypeFromCache(targetClass);
        if (type == null)
        {
            throw new InvalidOperationException($"找不到类型: {targetClass}");
        }

        var parameters = ParseParameters(taskParams);
        var paramTypes = parameters.Select(p => p.GetType()).ToArray();

        var method = GetMethodFromCache(type, targetMethod, paramTypes);
        if (method == null)
        {
            var typeNames = string.Join(", ", paramTypes.Select(t => t.Name));
            throw new InvalidOperationException($"找不到方法: {targetMethod}({typeNames}) in {targetClass}");
        }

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

        var result = method.Invoke(instance, parameters.ToArray());

        return await HandleAsyncResultOptimized(result, method);
    }

    /// <summary>
    /// 从缓存获取Type
    /// </summary>
    private Type? GetTypeFromCache(string typeName)
    {
        return _typeCache.GetOrAdd(typeName, name =>
        {
            _logger.LogDebug("缓存中不存在类型，正在解析: {TypeName}", name);

            var type = Type.GetType(name);
            if (type != null) return type;

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(name);
                if (type != null)
                {
                    _logger.LogDebug("在程序集 {AssemblyName} 中找到类型: {TypeName}",
                        assembly.GetName().Name, name);
                    return type;
                }
            }

            return null!;
        });
    }

    /// <summary>
    /// 从缓存获取MethodInfo
    /// </summary>
    private MethodInfo? GetMethodFromCache(Type type, string methodName, Type[] paramTypes)
    {
        var cacheKey = (type, methodName, paramTypes.Length);

        return _methodCache.GetOrAdd(cacheKey, _ =>
        {
            _logger.LogDebug("缓存中不存在方法，正在查找: {Type}.{Method}", type.Name, methodName);

            var method = type.GetMethod(methodName, paramTypes);
            if (method != null) return method;

            var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                .Where(m => m.Name == methodName && m.GetParameters().Length == paramTypes.Length)
                .ToList();

            if (methods.Count == 1)
            {
                return methods[0];
            }

            _logger.LogWarning("找到 {Count} 个匹配的方法，无法确定具体方法", methods.Count);
            return null!;
        });
    }

    #endregion

    #region 优化3：异步方法结果获取（更安全）

    /// <summary>
    /// 【优化后】处理异步方法结果
    /// 改进：使用缓存的委托来获取Task<T>的Result
    /// 避免重复反射获取PropertyInfo
    /// 同时确保await完成后才获取结果
    /// </summary>
    private async Task<string?> HandleAsyncResultOptimized(object? result, MethodInfo method)
    {
        if (result == null)
            return null;

        if (result is Task task)
        {
            await task;

            if (method.ReturnType.IsGenericType &&
                method.ReturnType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var resultAccessor = GetTaskResultAccessor(method.ReturnType);
                var taskResult = resultAccessor(task);
                return taskResult?.ToString();
            }

            return null;
        }

        return result.ToString();
    }

    /// <summary>
    /// 获取Task<T>结果的访问器（使用缓存）
    /// </summary>
    private static Func<Task, object?> GetTaskResultAccessor(Type taskType)
    {
        return _taskResultAccessors.GetOrAdd(taskType, type =>
        {
            var resultProperty = type.GetProperty("Result");
            if (resultProperty == null)
            {
                return _ => null;
            }

            return task => resultProperty.GetValue(task);
        });
    }

    #endregion

    #region 优化4：分布式锁（原子操作）

    /// <summary>
    /// 【优化后】原子性获取分布式锁
    /// 改进：使用原生SQL + UPDLOCK行锁 + OUTPUT子句
    /// 确保检查锁状态和更新锁状态是原子操作
    /// 避免集群环境下的竞态条件
    /// </summary>
    private async Task<bool> TryAcquireDistributedLockAtomic(string connectionString, Guid taskId, string taskName)
    {
        const string sql = @"
            SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
            
            -- 使用UPDLOCK获取更新锁，防止其他节点同时修改
            -- 使用HOLDLOCK保持锁到事务结束
            -- 使用OUTPUT返回结果，避免先查询后更新的竞态

            -- 情况1：锁记录不存在，需要插入
            IF NOT EXISTS (SELECT 1 FROM TaskLocks WITH (UPDLOCK, HOLDLOCK) WHERE TaskId = @TaskId)
            BEGIN
                INSERT INTO TaskLocks 
                    (TaskId, LockName, OwnerNodeName, LockTime, ExpireTime, Version, Status, HoldCount, UpdateTime)
                OUTPUT inserted.TaskId
                VALUES 
                    (@TaskId, @LockName, @OwnerNodeName, GETUTCDATE(), DATEADD(MINUTE, 30, GETUTCDATE()), 1, 1, 1, GETUTCDATE());
            END
            ELSE
            BEGIN
                -- 情况2：锁记录存在，但已释放或已过期
                UPDATE TaskLocks WITH (UPDLOCK, HOLDLOCK)
                SET 
                    OwnerNodeName = @OwnerNodeName,
                    LockTime = GETUTCDATE(),
                    ExpireTime = DATEADD(MINUTE, 30, GETUTCDATE()),
                    Version = Version + 1,
                    Status = 1,
                    HoldCount = 1,
                    UpdateTime = GETUTCDATE()
                OUTPUT inserted.TaskId
                WHERE 
                    TaskId = @TaskId 
                    AND (Status = 0 OR ExpireTime < GETUTCDATE());
            END
        ";

        try
        {
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);

            var parameters = new
            {
                TaskId = taskId,
                LockName = taskName,
                OwnerNodeName = _hostName
            };

            var result = await connection.QueryFirstOrDefaultAsync<Guid?>(
                sql,
                parameters,
                transaction: transaction);

            if (result.HasValue && result.Value != Guid.Empty)
            {
                transaction.Commit();
                _logger.LogInformation("成功获取分布式锁: TaskId={TaskId}, Node={Node}", taskId, _hostName);
                return true;
            }

            transaction.Rollback();
            _logger.LogInformation("无法获取分布式锁（已被其他节点占用）: TaskId={TaskId}", taskId);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取分布式锁时发生异常: TaskId={TaskId}", taskId);
            return false;
        }
    }

    /// <summary>
    /// 【优化后】原子性释放分布式锁
    /// </summary>
    private async Task ReleaseDistributedLockAtomic(string connectionString, Guid taskId)
    {
        const string sql = @"
            UPDATE TaskLocks
            SET 
                Status = 0,
                HoldCount = 0,
                UpdateTime = GETUTCDATE()
            WHERE 
                TaskId = @TaskId 
                AND OwnerNodeName = @OwnerNodeName;
        ";

        try
        {
            using var connection = new SqlConnection(connectionString);
            await connection.ExecuteAsync(sql, new { TaskId = taskId, OwnerNodeName = _hostName });
            _logger.LogInformation("成功释放分布式锁: TaskId={TaskId}", taskId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "释放分布式锁时发生异常: TaskId={TaskId}", taskId);
        }
    }

    #endregion

    #region 辅助方法

    private List<object> ParseParameters(string? taskParams)
    {
        var parameters = new List<object>();

        if (string.IsNullOrEmpty(taskParams))
            return parameters;

        try
        {
            var jsonParams = JsonConvert.DeserializeObject<List<object>>(taskParams);
            if (jsonParams != null)
            {
                parameters.AddRange(jsonParams);
            }
        }
        catch
        {
            parameters.Add(taskParams);
        }

        return parameters;
    }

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

    #endregion
}

internal class ExecutionResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? ExceptionDetail { get; set; }
    public int RetryCount { get; set; }
}
