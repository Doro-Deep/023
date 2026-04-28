using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TaskScheduler.Application.DTOs;
using TaskScheduler.Domain.Entities;
using TaskScheduler.Infrastructure.Data;

namespace TaskScheduler.API.Controllers;

/// <summary>
/// 认证控制器
/// 提供用户登录、注册、获取用户信息等接口
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly TaskSchedulerDbContext _dbContext;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthController> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public AuthController(
        TaskSchedulerDbContext dbContext,
        IOptions<JwtSettings> jwtSettings,
        ILogger<AuthController> logger)
    {
        _dbContext = dbContext;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    /// <summary>
    /// 用户登录
    /// </summary>
    /// <param name="dto">登录DTO</param>
    /// <returns>登录结果（包含Token和用户信息）</returns>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] UserLoginDto dto)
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

            // 查找用户
            var user = await _dbContext.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                        .ThenInclude(r => r.RolePermissions)
                            .ThenInclude(rp => rp.Permission)
                .FirstOrDefaultAsync(u => u.UserName == dto.UserName);

            if (user == null)
            {
                return Unauthorized(new { Success = false, Message = "用户名或密码错误" });
            }

            // 验证密码（简单的MD5加密，实际项目建议使用更安全的BCrypt）
            var passwordHash = ComputeMd5(dto.Password);
            if (user.Password != passwordHash)
            {
                return Unauthorized(new { Success = false, Message = "用户名或密码错误" });
            }

            // 检查用户状态
            if (user.Status == 0)
            {
                return Forbid(new { Success = false, Message = "账号已被禁用，请联系管理员" });
            }

            // 更新登录信息
            user.LastLoginTime = DateTime.Now;
            user.LastLoginIp = GetClientIpAddress();
            _dbContext.Users.Update(user);
            await _dbContext.SaveChangesAsync();

            // 生成JWT Token
            var token = GenerateJwtToken(user);

            // 构建用户信息DTO
            var userInfo = new UserInfoDto
            {
                Id = user.Id,
                UserName = user.UserName,
                RealName = user.RealName,
                Email = user.Email,
                Phone = user.Phone,
                Status = user.Status,
                LastLoginTime = user.LastLoginTime,
                CreateTime = user.CreateTime,
                Roles = user.UserRoles
                    .Select(ur => ur.Role?.RoleCode ?? string.Empty)
                    .Where(r => !string.IsNullOrEmpty(r))
                    .ToList(),
                Permissions = user.UserRoles
                    .SelectMany(ur => ur.Role?.RolePermissions ?? new List<RolePermission>())
                    .Select(rp => rp.Permission?.PermissionCode ?? string.Empty)
                    .Where(p => !string.IsNullOrEmpty(p))
                    .Distinct()
                    .ToList()
            };

            _logger.LogInformation("用户登录成功: UserName={UserName}", user.UserName);

            return Ok(new
            {
                Success = true,
                Data = new LoginResponseDto
                {
                    Token = token,
                    ExpireTime = DateTime.Now.AddMinutes(_jwtSettings.ExpireMinutes),
                    UserInfo = userInfo
                },
                Message = "登录成功"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "用户登录失败");
            return StatusCode(500, new { Success = false, Message = "登录失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 用户注册
    /// </summary>
    /// <param name="dto">注册DTO</param>
    /// <returns>注册结果</returns>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] UserRegisterDto dto)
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

            // 检查用户名是否已存在
            var exists = await _dbContext.Users.AnyAsync(u => u.UserName == dto.UserName);
            if (exists)
            {
                return BadRequest(new { Success = false, Message = "用户名已存在" });
            }

            // 创建用户
            var user = new User
            {
                Id = Guid.NewGuid(),
                UserName = dto.UserName,
                Password = ComputeMd5(dto.Password),
                PasswordSalt = "",
                RealName = dto.RealName,
                Email = dto.Email,
                Phone = dto.Phone,
                Status = 1,
                CreateTime = DateTime.Now,
                UpdateTime = DateTime.Now
            };

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();

            // 默认分配"查看者"角色
            var viewerRole = await _dbContext.Roles.FirstOrDefaultAsync(r => r.RoleCode == "VIEWER");
            if (viewerRole != null)
            {
                _dbContext.UserRoles.Add(new UserRole
                {
                    UserId = user.Id,
                    RoleId = viewerRole.Id,
                    CreateTime = DateTime.Now
                });
                await _dbContext.SaveChangesAsync();
            }

            _logger.LogInformation("用户注册成功: UserName={UserName}", user.UserName);

            return Ok(new { Success = true, Message = "注册成功" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "用户注册失败");
            return StatusCode(500, new { Success = false, Message = "注册失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 获取当前登录用户信息
    /// </summary>
    /// <returns>用户信息</returns>
    [HttpGet("current")]
    [Authorize]
    public async Task<IActionResult> GetCurrentUser()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized(new { Success = false, Message = "未登录" });
            }

            var user = await _dbContext.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                        .ThenInclude(r => r.RolePermissions)
                            .ThenInclude(rp => rp.Permission)
                .FirstOrDefaultAsync(u => u.Id == userId.Value);

            if (user == null)
            {
                return NotFound(new { Success = false, Message = "用户不存在" });
            }

            var userInfo = new UserInfoDto
            {
                Id = user.Id,
                UserName = user.UserName,
                RealName = user.RealName,
                Email = user.Email,
                Phone = user.Phone,
                Status = user.Status,
                LastLoginTime = user.LastLoginTime,
                CreateTime = user.CreateTime,
                Roles = user.UserRoles
                    .Select(ur => ur.Role?.RoleCode ?? string.Empty)
                    .Where(r => !string.IsNullOrEmpty(r))
                    .ToList(),
                Permissions = user.UserRoles
                    .SelectMany(ur => ur.Role?.RolePermissions ?? new List<RolePermission>())
                    .Select(rp => rp.Permission?.PermissionCode ?? string.Empty)
                    .Where(p => !string.IsNullOrEmpty(p))
                    .Distinct()
                    .ToList()
            };

            return Ok(new { Success = true, Data = userInfo });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取用户信息失败");
            return StatusCode(500, new { Success = false, Message = "获取用户信息失败: " + ex.Message });
        }
    }

    /// <summary>
    /// 生成JWT Token
    /// </summary>
    private string GenerateJwtToken(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim("RealName", user.RealName ?? user.UserName)
        };

        // 添加角色声明
        var roles = user.UserRoles
            .Select(ur => ur.Role?.RoleCode)
            .Where(r => !string.IsNullOrEmpty(r))
            .ToList();

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role!));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.Now.AddMinutes(_jwtSettings.ExpireMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// 计算MD5哈希
    /// </summary>
    private static string ComputeMd5(string input)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        var inputBytes = Encoding.UTF8.GetBytes(input);
        var hashBytes = md5.ComputeHash(inputBytes);
        var sb = new StringBuilder();
        foreach (var t in hashBytes)
        {
            sb.Append(t.ToString("X2"));
        }
        return sb.ToString();
    }

    /// <summary>
    /// 获取当前用户ID
    /// </summary>
    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return userId;
        }
        return null;
    }

    /// <summary>
    /// 获取客户端IP地址
    /// </summary>
    private string GetClientIpAddress()
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (ip == "::1")
            ip = "127.0.0.1";
        return ip ?? "Unknown";
    }
}

/// <summary>
/// JWT配置选项
/// </summary>
public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpireMinutes { get; set; } = 1440;
}
