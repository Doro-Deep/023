using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using TaskScheduler.Infrastructure.Data;

namespace TaskScheduler.Infrastructure.Repositories;

/// <summary>
/// 泛型仓储实现类
/// 
/// 【设计原则】
/// 1. 查询默认不跟踪（AsNoTracking），提高性能，减少内存占用
/// 2. 分页查询强制排序，确保结果顺序稳定，避免重复/遗漏
/// 3. 删除ById使用Attach模式，减少一次数据库往返
/// 4. CUD操作不自动SaveChanges，遵循"工作单元"模式
/// 5. 提供显式 SaveChangesAsync，由调用方控制事务边界
/// 
/// 【关于 AsNoTracking 的说明】
/// - 对于只读查询，使用 AsNoTracking 可以：
///   1. 减少内存占用（不维护实体快照）
///   2. 提高查询速度（不进行身份解析）
///   3. 避免意外修改导致的脏数据
/// - 对于需要更新的实体，使用 tracking 查询（如 GetByIdAsync(true)）
/// 
/// 【关于 SaveChanges 的说明】
/// - AddAsync/Update/Delete 等方法只修改 DbContext 状态
/// - 需要显式调用 SaveChangesAsync 才会提交到数据库
/// - 这样做的好处：
///   1. 支持事务（多个操作在一个事务中）
///   2. 支持批量操作优化
///   3. 由业务层控制何时提交
/// </summary>
/// <typeparam name="T">实体类型</typeparam>
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly TaskSchedulerDbContext _dbContext;
    protected readonly DbSet<T> _dbSet;

    private static readonly ConcurrentDictionary<Type, PropertyInfo?> _primaryKeyCache = new();
    private static readonly ConcurrentDictionary<Type, LambdaExpression?> _defaultOrderByCache = new();

    public Repository(TaskSchedulerDbContext dbContext)
    {
        _dbContext = dbContext;
        _dbSet = _dbContext.Set<T>();
    }

    #region 基础查询方法

    /// <summary>
    /// 根据ID获取实体
    /// </summary>
    /// <param name="id">实体ID</param>
    /// <param name="asNoTracking">是否不跟踪实体（默认true，只读查询）</param>
    /// <returns>实体对象</returns>
    public virtual async Task<T?> GetByIdAsync(Guid id, bool asNoTracking = true)
    {
        if (asNoTracking)
        {
            return await _dbSet.AsNoTracking().FirstOrDefaultAsync(GenerateIdPredicate(id));
        }
        
        return await _dbSet.FindAsync(id);
    }

    /// <summary>
    /// 获取所有实体
    /// </summary>
    /// <param name="asNoTracking">是否不跟踪（默认true）</param>
    /// <returns>实体列表</returns>
    public virtual async Task<IEnumerable<T>> GetAllAsync(bool asNoTracking = true)
    {
        var query = asNoTracking ? _dbSet.AsNoTracking() : _dbSet;
        return await query.ToListAsync();
    }

    /// <summary>
    /// 获取所有实体（带排序）
    /// </summary>
    /// <param name="orderBy">排序表达式</param>
    /// <param name="isAscending">是否升序（默认true）</param>
    /// <param name="asNoTracking">是否不跟踪（默认true）</param>
    /// <returns>排序后的实体列表</returns>
    public virtual async Task<IEnumerable<T>> GetAllAsync<TKey>(
        Expression<Func<T, TKey>> orderBy,
        bool isAscending = true,
        bool asNoTracking = true)
    {
        var query = asNoTracking ? _dbSet.AsNoTracking() : _dbSet;
        query = isAscending ? query.OrderBy(orderBy) : query.OrderByDescending(orderBy);
        return await query.ToListAsync();
    }

    /// <summary>
    /// 根据条件查询实体
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <param name="asNoTracking">是否不跟踪（默认true）</param>
    /// <returns>满足条件的实体列表</returns>
    public virtual async Task<IEnumerable<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        bool asNoTracking = true)
    {
        var query = asNoTracking ? _dbSet.AsNoTracking() : _dbSet;
        return await query.Where(predicate).ToListAsync();
    }

    /// <summary>
    /// 根据条件查询实体（带排序）
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <param name="orderBy">排序表达式</param>
    /// <param name="isAscending">是否升序</param>
    /// <param name="asNoTracking">是否不跟踪</param>
    /// <returns>满足条件并排序的实体列表</returns>
    public virtual async Task<IEnumerable<T>> FindAsync<TKey>(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, TKey>> orderBy,
        bool isAscending = true,
        bool asNoTracking = true)
    {
        var query = asNoTracking ? _dbSet.AsNoTracking() : _dbSet;
        query = query.Where(predicate);
        query = isAscending ? query.OrderBy(orderBy) : query.OrderByDescending(orderBy);
        return await query.ToListAsync();
    }

    /// <summary>
    /// 获取单个实体（根据条件）
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <param name="asNoTracking">是否不跟踪（默认true）</param>
    /// <returns>满足条件的单个实体</returns>
    public virtual async Task<T?> GetFirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,
        bool asNoTracking = true)
    {
        var query = asNoTracking ? _dbSet.AsNoTracking() : _dbSet;
        return await query.FirstOrDefaultAsync(predicate);
    }

    /// <summary>
    /// 获取单个实体（根据条件+排序）
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <param name="orderBy">排序表达式</param>
    /// <param name="isAscending">是否升序（默认true，取第一条）</param>
    /// <param name="asNoTracking">是否不跟踪</param>
    /// <returns>满足条件的单个实体</returns>
    public virtual async Task<T?> GetFirstOrDefaultAsync<TKey>(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, TKey>> orderBy,
        bool isAscending = true,
        bool asNoTracking = true)
    {
        var query = asNoTracking ? _dbSet.AsNoTracking() : _dbSet;
        query = query.Where(predicate);
        query = isAscending ? query.OrderBy(orderBy) : query.OrderByDescending(orderBy);
        return await query.FirstOrDefaultAsync();
    }

    #endregion

    #region 分页查询方法

    /// <summary>
    /// 分页查询
    /// 
    /// 【重要】强制排序，确保分页结果稳定
    /// 如果未指定排序字段，将自动使用主键作为默认排序
    /// 避免分页时出现：
    /// 1. 同一行在不同页重复出现
    /// 2. 某些行被遗漏
    /// 3. 顺序不稳定导致用户体验差
    /// </summary>
    /// <param name="pageIndex">页码（从1开始）</param>
    /// <param name="pageSize">每页数量</param>
    /// <param name="predicate">查询条件（可选）</param>
    /// <param name="orderBy">排序字段（可选，不指定则使用主键）</param>
    /// <param name="isAscending">是否升序（默认true）</param>
    /// <param name="asNoTracking">是否不跟踪（默认true，分页查询通常只读）</param>
    /// <returns>分页结果（Items + TotalCount）</returns>
    public virtual async Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync(
        int pageIndex,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Expression<Func<T, object>>? orderBy = null,
        bool isAscending = true,
        bool asNoTracking = true)
    {
        if (pageIndex < 1) pageIndex = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 1000) pageSize = 1000;

        var query = asNoTracking ? _dbSet.AsNoTracking() : _dbSet;

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        var totalCount = await query.CountAsync();

        // =====================================================================
        // 【关键修复】强制排序
        // =====================================================================
        // 问题：SQL Server 中的 SELECT ... OFFSET ... FETCH 要求有 ORDER BY
        //       否则结果顺序是不确定的，依赖于数据存储位置和查询计划
        // 
        // 场景：
        // - 第1页：数据按物理顺序A,B,C返回
        // - 第2页：数据按不同的查询计划返回，可能D,E,F（正确）
        //          也可能B,C,D（错误，重复且遗漏）
        // 
        // 解决：
        // 1. 如果调用方指定了 orderBy，使用它
        // 2. 如果没有指定，自动查找主键并按主键排序
        // 3. 如果连主键都找不到（极端情况），按第一个属性排序
        // =====================================================================
        if (orderBy != null)
        {
            query = isAscending
                ? query.OrderBy(orderBy)
                : query.OrderByDescending(orderBy);
        }
        else
        {
            var defaultOrderBy = GetDefaultOrderByExpression();
            if (defaultOrderBy != null)
            {
                query = isAscending
                    ? query.OrderBy(defaultOrderBy)
                    : query.OrderByDescending(defaultOrderBy);
            }
            else
            {
                var firstProperty = typeof(T).GetProperties().FirstOrDefault();
                if (firstProperty != null)
                {
                    var fallbackOrderBy = CreateOrderByExpression(firstProperty.Name);
                    if (fallbackOrderBy != null)
                    {
                        query = isAscending
                            ? query.OrderBy(fallbackOrderBy)
                            : query.OrderByDescending(fallbackOrderBy);
                    }
                }
            }
        }

        var items = await query
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    /// <summary>
    /// 分页查询（泛型排序，避免装箱）
    /// </summary>
    /// <typeparam name="TKey">排序键类型</typeparam>
    public virtual async Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync<TKey>(
        int pageIndex,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Expression<Func<T, TKey>>? orderBy = null,
        bool isAscending = true,
        bool asNoTracking = true)
    {
        if (pageIndex < 1) pageIndex = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 1000) pageSize = 1000;

        var query = asNoTracking ? _dbSet.AsNoTracking() : _dbSet;

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        var totalCount = await query.CountAsync();

        if (orderBy != null)
        {
            query = isAscending
                ? query.OrderBy(orderBy)
                : query.OrderByDescending(orderBy);
        }
        else
        {
            var defaultOrderBy = GetDefaultOrderByExpression();
            if (defaultOrderBy != null)
            {
                query = isAscending
                    ? query.OrderBy(defaultOrderBy)
                    : query.OrderByDescending(defaultOrderBy);
            }
        }

        var items = await query
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    #endregion

    #region 新增操作（C - Create）

    /// <summary>
    /// 添加实体到上下文
    /// 
    /// 【注意】此方法只修改 DbContext 状态，不会立即提交到数据库
    /// 必须显式调用 SaveChangesAsync() 才会持久化
    /// 
    /// 【为什么不自动SaveChanges？】
    /// 1. 支持事务：多个操作可以在一个事务中提交或回滚
    /// 2. 支持批量：AddRange 后一次 SaveChanges 更高效
    /// 3. 业务控制：由业务层决定何时提交
    /// 
    /// 【如果需要立即保存？】
    /// 使用 AddAndSaveAsync() 方法
    /// </summary>
    /// <param name="entity">要添加的实体</param>
    public virtual async Task AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
    }

    /// <summary>
    /// 添加实体并立即保存到数据库
    /// 【便捷方法】适用于单条数据插入的简单场景
    /// </summary>
    /// <param name="entity">要添加的实体</param>
    /// <returns>受影响的行数</returns>
    public virtual async Task<int> AddAndSaveAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        return await SaveChangesAsync();
    }

    /// <summary>
    /// 批量添加实体到上下文
    /// </summary>
    /// <param name="entities">实体列表</param>
    public virtual async Task AddRangeAsync(IEnumerable<T> entities)
    {
        await _dbSet.AddRangeAsync(entities);
    }

    /// <summary>
    /// 批量添加并立即保存
    /// </summary>
    /// <param name="entities">实体列表</param>
    /// <returns>受影响的行数</returns>
    public virtual async Task<int> AddRangeAndSaveAsync(IEnumerable<T> entities)
    {
        await _dbSet.AddRangeAsync(entities);
        return await SaveChangesAsync();
    }

    #endregion

    #region 更新操作（U - Update）

    /// <summary>
    /// 更新实体到上下文
    /// 【注意】需要显式调用 SaveChangesAsync 才会提交
    /// </summary>
    /// <param name="entity">要更新的实体</param>
    public virtual void Update(T entity)
    {
        _dbSet.Update(entity);
    }

    /// <summary>
    /// 更新实体并立即保存
    /// </summary>
    /// <param name="entity">要更新的实体</param>
    /// <returns>受影响的行数</returns>
    public virtual async Task<int> UpdateAndSaveAsync(T entity)
    {
        _dbSet.Update(entity);
        return await SaveChangesAsync();
    }

    /// <summary>
    /// 批量更新实体
    /// </summary>
    /// <param name="entities">实体列表</param>
    public virtual void UpdateRange(IEnumerable<T> entities)
    {
        _dbSet.UpdateRange(entities);
    }

    /// <summary>
    /// 批量更新并保存
    /// </summary>
    /// <param name="entities">实体列表</param>
    /// <returns>受影响的行数</returns>
    public virtual async Task<int> UpdateRangeAndSaveAsync(IEnumerable<T> entities)
    {
        _dbSet.UpdateRange(entities);
        return await SaveChangesAsync();
    }

    #endregion

    #region 删除操作（D - Delete）

    /// <summary>
    /// 删除实体
    /// 【注意】需要显式调用 SaveChangesAsync
    /// </summary>
    /// <param name="entity">要删除的实体</param>
    public virtual void Delete(T entity)
    {
        _dbSet.Remove(entity);
    }

    /// <summary>
    /// 删除实体并保存
    /// </summary>
    /// <param name="entity">要删除的实体</param>
    /// <returns>受影响的行数</returns>
    public virtual async Task<int> DeleteAndSaveAsync(T entity)
    {
        _dbSet.Remove(entity);
        return await SaveChangesAsync();
    }

    /// <summary>
    /// 批量删除
    /// </summary>
    /// <param name="entities">实体列表</param>
    public virtual void DeleteRange(IEnumerable<T> entities)
    {
        _dbSet.RemoveRange(entities);
    }

    /// <summary>
    /// 批量删除并保存
    /// </summary>
    /// <param name="entities">实体列表</param>
    /// <returns>受影响的行数</returns>
    public virtual async Task<int> DeleteRangeAndSaveAsync(IEnumerable<T> entities)
    {
        _dbSet.RemoveRange(entities);
        return await SaveChangesAsync();
    }

    /// <summary>
    /// 根据ID删除实体
    /// 
    /// 【优化】使用 Attach 模式，避免先查询
    /// 
    /// 旧实现：
    /// var entity = await GetByIdAsync(id);  // 1次SELECT
    /// if (entity != null) Delete(entity);     // 标记删除
    /// // 需要额外一次往返
    /// 
    /// 新实现：
    /// 创建存根实体 → Attach → 标记删除
    /// 只需要一次 DELETE 语句（在 SaveChanges 时）
    /// 
    /// 【工作原理】
    /// 1. 创建一个只有主键的"存根"实体
    /// 2. Attach 到上下文（状态变为 Unchanged）
    /// 3. Remove 它（状态变为 Deleted）
    /// 4. SaveChanges 时生成 DELETE FROM Table WHERE Id = @id
    /// 
    /// 【注意】
    /// 1. 此方法不会验证实体是否存在
    /// 2. 如果实体不存在，SaveChanges 时会抛出 DbUpdateConcurrencyException
    /// 3. 如果需要先检查存在性，使用 DeleteByIdWithCheckAsync
    /// </summary>
    /// <param name="id">实体ID</param>
    public virtual void DeleteById(Guid id)
    {
        var entity = CreateStubEntity(id);
        if (entity != null)
        {
            _dbSet.Attach(entity);
            _dbSet.Remove(entity);
        }
    }

    /// <summary>
    /// 根据ID删除实体（异步版本）
    /// 【注意】此方法内部只是标记删除，不会立即提交
    /// </summary>
    /// <param name="id">实体ID</param>
    public virtual Task DeleteByIdAsync(Guid id)
    {
        DeleteById(id);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 根据ID删除并立即保存
    /// </summary>
    /// <param name="id">实体ID</param>
    /// <returns>受影响的行数</returns>
    public virtual async Task<int> DeleteByIdAndSaveAsync(Guid id)
    {
        DeleteById(id);
        return await SaveChangesAsync();
    }

    /// <summary>
    /// 根据ID删除（先检查是否存在）
    /// 
    /// 【适用场景】需要明确知道实体是否存在时
    /// 【代价】多一次 SELECT 查询
    /// </summary>
    /// <param name="id">实体ID</param>
    /// <returns>是否找到并删除（true=已标记删除，false=不存在）</returns>
    public virtual async Task<bool> DeleteByIdWithCheckAsync(Guid id)
    {
        var exists = await ExistsAsync(GenerateIdPredicate(id));
        if (!exists)
        {
            return false;
        }

        DeleteById(id);
        return true;
    }

    #endregion

    #region 辅助查询方法

    /// <summary>
    /// 判断是否存在满足条件的实体
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <returns>是否存在</returns>
    public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.AnyAsync(predicate);
    }

    /// <summary>
    /// 统计满足条件的实体数量
    /// </summary>
    /// <param name="predicate">查询条件（可选）</param>
    /// <returns>数量</returns>
    public virtual async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
    {
        return predicate == null
            ? await _dbSet.CountAsync()
            : await _dbSet.CountAsync(predicate);
    }

    /// <summary>
    /// 获取查询器（用于复杂查询）
    /// </summary>
    /// <param name="asNoTracking">是否不跟踪</param>
    /// <returns>IQueryable</returns>
    public virtual IQueryable<T> GetQueryable(bool asNoTracking = true)
    {
        return asNoTracking ? _dbSet.AsNoTracking() : _dbSet;
    }

    #endregion

    #region 保存更改（工作单元）

    /// <summary>
    /// 保存上下文所有更改到数据库
    /// 
    /// 【工作单元模式】
    /// 所有 CUD 操作只修改 DbContext 内存状态
    /// 调用此方法才会：
    /// 1. 开始数据库事务
    /// 2. 生成并执行 SQL 语句
    /// 3. 提交事务（成功）或回滚（失败）
    /// </summary>
    /// <returns>受影响的行数</returns>
    public virtual async Task<int> SaveChangesAsync()
    {
        return await _dbContext.SaveChangesAsync();
    }

    #endregion

    #region 私有辅助方法

    /// <summary>
    /// 创建 ID 过滤表达式
    /// 动态生成：e => e.Id == id
    /// </summary>
    private Expression<Func<T, bool>> GenerateIdPredicate(Guid id)
    {
        var parameter = Expression.Parameter(typeof(T), "e");
        var primaryKeyProperty = GetPrimaryKeyProperty();
        
        if (primaryKeyProperty == null)
        {
            var idProperty = typeof(T).GetProperty("Id");
            if (idProperty == null)
            {
                throw new InvalidOperationException($"类型 {typeof(T).Name} 没有找到主键属性");
            }
            primaryKeyProperty = idProperty;
        }

        var property = Expression.Property(parameter, primaryKeyProperty);
        var constant = Expression.Constant(id);
        var equal = Expression.Equal(property, constant);

        return Expression.Lambda<Func<T, bool>>(equal, parameter);
    }

    /// <summary>
    /// 创建存根实体（只有主键）
    /// 用于 Attach 模式的删除
    /// </summary>
    private T? CreateStubEntity(Guid id)
    {
        var entity = Activator.CreateInstance<T>();
        var primaryKeyProperty = GetPrimaryKeyProperty();
        
        if (primaryKeyProperty == null)
        {
            var idProperty = typeof(T).GetProperty("Id");
            if (idProperty == null || idProperty.PropertyType != typeof(Guid))
            {
                return null;
            }
            primaryKeyProperty = idProperty;
        }

        if (primaryKeyProperty.CanWrite)
        {
            primaryKeyProperty.SetValue(entity, id);
            return entity;
        }

        return null;
    }

    /// <summary>
    /// 获取主键属性（带缓存）
    /// </summary>
    private PropertyInfo? GetPrimaryKeyProperty()
    {
        return _primaryKeyCache.GetOrAdd(typeof(T), type =>
        {
            var entityType = _dbContext.Model.FindEntityType(typeof(T));
            if (entityType == null)
            {
                return type.GetProperty("Id");
            }

            var primaryKey = entityType.FindPrimaryKey();
            if (primaryKey == null || primaryKey.Properties.Count != 1)
            {
                return type.GetProperty("Id");
            }

            var keyProperty = primaryKey.Properties[0];
            return type.GetProperty(keyProperty.Name);
        });
    }

    /// <summary>
    /// 获取默认排序表达式（按主键）
    /// 带缓存，避免每次反射构建
    /// </summary>
    private Expression<Func<T, object>>? GetDefaultOrderByExpression()
    {
        return (Expression<Func<T, object>>?)_defaultOrderByCache.GetOrAdd(typeof(T), type =>
        {
            var primaryKeyProperty = GetPrimaryKeyProperty();
            if (primaryKeyProperty == null)
            {
                return null;
            }

            return CreateOrderByExpression(primaryKeyProperty.Name);
        });
    }

    /// <summary>
    /// 动态创建排序表达式
    /// 生成：e => (object)e.PropertyName
    /// </summary>
    private Expression<Func<T, object>>? CreateOrderByExpression(string propertyName)
    {
        var parameter = Expression.Parameter(typeof(T), "e");
        var property = Expression.Property(parameter, propertyName);
        var convert = Expression.Convert(property, typeof(object));
        return Expression.Lambda<Func<T, object>>(convert, parameter);
    }

    #endregion
}
