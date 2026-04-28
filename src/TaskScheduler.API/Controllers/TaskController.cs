using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskScheduler.Application.DTOs;
using TaskScheduler.Application.Interfaces;

namespace TaskScheduler.API.Controllers;

/// <summary>
/// 任务管理控制器
/// 提供任务的增删改查、启停、暂停/恢复等接口
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TaskController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly ILogger<TaskController> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public TaskController(
        ITaskService taskService,
        ILogger<TaskController> logger)
    {
        _taskService = taskService;
        _logger = logger;
    }

    /// <summary>
    /// 分页查询任务列表
    /// </summary>
    /// <param name="param">查询参数</param>
    /// <returns>任务列表</returns>
    [HttpGet("list")]
    public async Task<IActionResult> GetList([FromQuery] TaskQueryParamDto param)
    {
        try
        {
            var (items, totalCount) = await _taskService.GetTaskListAsync(param);
            return Ok(new
            {
                Success = true,
                Data = items,
                Total = totalCount,
                PageIndex = param.PageIndex,
                PageSize = param.PageSize
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询任务列表失败");
            return BadRequest(new { Success = false, Message = ex.Message });
        }
    }

    /// <summary>
    /// 根据ID获取任务详情
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <returns>任务详情</returns>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var task = await _taskService.GetTaskByIdAsync(id);
            if (task == null)
            {
                return NotFound(new { Success = false, Message = "任务不存在" });
            }
            return Ok(new { Success = true, Data = task });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取任务详情失败: TaskId={TaskId}", id);
            return BadRequest(new { Success = false, Message = ex.Message });
        }
    }

    /// <summary>
    /// 创建新任务
    /// </summary>
    /// <param name="dto">创建任务DTO</param>
    /// <returns>创建的任务</returns>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTaskInfoDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "参数验证失败",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                });
            }

            var task = await _taskService.CreateTaskAsync(dto);
            _logger.LogInformation("任务创建成功: TaskId={TaskId}, TaskName={TaskName}", task.Id, task.TaskName);

            return Ok(new { Success = true, Data = task, Message = "任务创建成功" });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "创建任务失败");
            return StatusCode(500, new { Success = false, Message = "创建任务失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 更新任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <param name="dto">更新任务DTO</param>
    /// <returns>更新后的任务</returns>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskInfoDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "参数验证失败",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                });
            }

            var task = await _taskService.UpdateTaskAsync(id, dto);
            _logger.LogInformation("任务更新成功: TaskId={TaskId}", id);

            return Ok(new { Success = true, Data = task, Message = "任务更新成功" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "更新任务失败: TaskId={TaskId}", id);
            return StatusCode(500, new { Success = false, Message = "更新任务失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 删除任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <returns>操作结果</returns>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await _taskService.DeleteTaskAsync(id);
            _logger.LogInformation("任务删除成功: TaskId={TaskId}", id);

            return Ok(new { Success = true, Message = "任务删除成功" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "删除任务失败: TaskId={TaskId}", id);
            return StatusCode(500, new { Success = false, Message = "删除任务失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 启动任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <returns>操作结果</returns>
    [HttpPost("{id}/start")]
    public async Task<IActionResult> Start(Guid id)
    {
        try
        {
            await _taskService.StartTaskAsync(id);
            _logger.LogInformation("任务启动成功: TaskId={TaskId}", id);

            return Ok(new { Success = true, Message = "任务启动成功" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "启动任务失败: TaskId={TaskId}", id);
            return StatusCode(500, new { Success = false, Message = "启动任务失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 停止任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <returns>操作结果</returns>
    [HttpPost("{id}/stop")]
    public async Task<IActionResult> Stop(Guid id)
    {
        try
        {
            await _taskService.StopTaskAsync(id);
            _logger.LogInformation("任务停止成功: TaskId={TaskId}", id);

            return Ok(new { Success = true, Message = "任务停止成功" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "停止任务失败: TaskId={TaskId}", id);
            return StatusCode(500, new { Success = false, Message = "停止任务失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 暂停任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <returns>操作结果</returns>
    [HttpPost("{id}/pause")]
    public async Task<IActionResult> Pause(Guid id)
    {
        try
        {
            await _taskService.PauseTaskAsync(id);
            _logger.LogInformation("任务暂停成功: TaskId={TaskId}", id);

            return Ok(new { Success = true, Message = "任务暂停成功" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "暂停任务失败: TaskId={TaskId}", id);
            return StatusCode(500, new { Success = false, Message = "暂停任务失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 恢复任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <returns>操作结果</returns>
    [HttpPost("{id}/resume")]
    public async Task<IActionResult> Resume(Guid id)
    {
        try
        {
            await _taskService.ResumeTaskAsync(id);
            _logger.LogInformation("任务恢复成功: TaskId={TaskId}", id);

            return Ok(new { Success = true, Message = "任务恢复成功" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "恢复任务失败: TaskId={TaskId}", id);
            return StatusCode(500, new { Success = false, Message = "恢复任务失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 立即执行一次任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <returns>操作结果</returns>
    [HttpPost("{id}/trigger")]
    public async Task<IActionResult> Trigger(Guid id)
    {
        try
        {
            await _taskService.TriggerTaskAsync(id);
            _logger.LogInformation("任务已触发立即执行: TaskId={TaskId}", id);

            return Ok(new { Success = true, Message = "任务已触发立即执行" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "触发任务失败: TaskId={TaskId}", id);
            return StatusCode(500, new { Success = false, Message = "触发任务失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 获取所有任务组
    /// </summary>
    /// <returns>任务组列表</returns>
    [HttpGet("groups")]
    public async Task<IActionResult> GetAllGroups()
    {
        try
        {
            var groups = await _taskService.GetAllTaskGroupsAsync();
            return Ok(new { Success = true, Data = groups });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取任务组列表失败");
            return StatusCode(500, new { Success = false, Message = "获取任务组列表失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 获取任务统计信息
    /// </summary>
    /// <returns>统计信息</returns>
    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatistics()
    {
        try
        {
            var stats = await _taskService.GetStatisticsAsync();
            return Ok(new { Success = true, Data = stats });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取统计信息失败");
            return StatusCode(500, new { Success = false, Message = "获取统计信息失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 验证Cron表达式
    /// </summary>
    /// <param name="expression">Cron表达式</param>
    /// <returns>验证结果和下次执行时间</returns>
    [HttpGet("validate-cron")]
    public IActionResult ValidateCron([FromQuery] string expression)
    {
        try
        {
            if (string.IsNullOrEmpty(expression))
            {
                return BadRequest(new { Success = false, Message = "Cron表达式不能为空" });
            }

            var isValid = _taskService.ValidateCronExpression(expression);

            if (!isValid)
            {
                return Ok(new { Success = true, IsValid = false, Message = "无效的Cron表达式" });
            }

            var nextFireTimes = _taskService.GetNextFireTimes(expression, 5);

            return Ok(new
            {
                Success = true,
                IsValid = true,
                Message = "Cron表达式有效",
                NextFireTimes = nextFireTimes
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { Success = false, Message = "验证Cron表达式失败: " + ex.Message });
        }
    }
}
