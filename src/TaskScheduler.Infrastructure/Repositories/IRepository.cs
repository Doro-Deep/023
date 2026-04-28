using System.Linq.Expressions;

namespace TaskScheduler.Infrastructure.Repositories;

/// <summary>
/// 泛型仓储接口
/// 
/// 【设计原则】
/// 1. 查询默认不跟踪（AsNoTracking = true），提高性能
/// 2. 分页查询强制排序，确保结果顺序稳定
/// 3. 提供"即发即忘"和"工作单元"两种模式
/// 4. 接口方法尽量简单，实现类提供更多重载
/// 
/// 【方法命名约定】
/// - xxxAsync：标准方法，只修改上下文状态，需手动 SaveChanges
/// - xxxAndSaveAsync：便捷方法，立即保存到数据库
/// </summary>
/// <typeparam name="T">实体类型</typeparam>
public interface IRepository<T> where T : class
{
    #region 基础查询（R - Read）

    /// <summary>
    /// 根据ID获取实体
    /// </summary>
    /// <param name="id">实体ID</param>
    /// <param name="asNoTracking">是否不跟踪（默认true，只读查询更高效）</param>
    /// <returns>实体对象</returns>
    Task<T?> GetByIdAsync(Guid id, bool asNoTracking = true);

    /// <summary>
    /// 获取所有实体
    /// </summary>
    /// <param name="asNoTracking">是否不跟踪（默认true）</param>
    /// <returns>实体列表</returns>
    Task<IEnumerable<T>> GetAllAsync(bool asNoTracking = true);

    /// <summary>
    /// 获取所有实体（带排序）
    /// </summary>
    /// <typeparam name="TKey">排序键类型</typeparam>
    /// <param name="orderBy">排序表达式</param>
    /// <param name="isAscending">是否升序</param>
    /// <param name="asNoTracking">是否不跟踪</param>
    /// <returns>排序后的实体列表</returns>
    Task<IEnumerable<T>> GetAllAsync<TKey>(
        Expression<Func<T, TKey>> orderBy,
        bool isAscending = true,
        bool asNoTracking = true);

    /// <summary>
    /// 根据条件查询实体
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <param name="asNoTracking">是否不跟踪</param>
    /// <returns>满足条件的实体列表</returns>
    Task<IEnumerable<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        bool asNoTracking = true);

    /// <summary>
    /// 根据条件查询实体（带排序）
    /// </summary>
    /// <typeparam name="TKey">排序键类型</typeparam>
    Task<IEnumerable<T>> FindAsync<TKey>(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, TKey>> orderBy,
        bool isAscending = true,
        bool asNoTracking = true);

    /// <summary>
    /// 获取单个实体（根据条件）
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <param name="asNoTracking">是否不跟踪</param>
    /// <returns>满足条件的单个实体</returns>
    Task<T?> GetFirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,
        bool asNoTracking = true);

    /// <summary>
    /// 获取单个实体（根据条件+排序）
    /// </summary>
    /// <typeparam name="TKey">排序键类型</typeparam>
    Task<T?> GetFirstOrDefaultAsync<TKey>(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, TKey>> orderBy,
        bool isAscending = true,
        bool asNoTracking = true);

    #endregion

    #region 分页查询

    /// <summary>
    /// 分页查询
    /// 
    /// 【重要】强制排序确保分页结果稳定
    /// 如果未指定排序字段，将自动使用主键排序
    /// </summary>
    /// <param name="pageIndex">页码（从1开始）</param>
    /// <param name="pageSize">每页数量</param>
    /// <param name="predicate">查询条件</param>
    /// <param name="orderBy">排序字段（可选，不指定则使用主键）</param>
    /// <param name="isAscending">是否升序</param>
    /// <param name="asNoTracking">是否不跟踪</param>
    /// <returns>分页结果</returns>
    Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync(
        int pageIndex,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Expression<Func<T, object>>? orderBy = null,
        bool isAscending = true,
        bool asNoTracking = true);

    /// <summary>
    /// 分页查询（泛型排序，避免装箱）
    /// </summary>
    /// <typeparam name="TKey">排序键类型</typeparam>
    Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync<TKey>(
        int pageIndex,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Expression<Func<T, TKey>>? orderBy = null,
        bool isAscending = true,
        bool asNoTracking = true);

    #endregion

    #region 新增（C - Create）

    /// <summary>
    /// 添加实体到上下文
    /// 【注意】需手动调用 SaveChangesAsync 才会持久化
    /// </summary>
    /// <param name="entity">要添加的实体</param>
    Task AddAsync(T entity);

    /// <summary>
    /// 添加实体并立即保存
    /// 【便捷方法】适用于单条插入场景
    /// </summary>
    /// <param name="entity">要添加的实体</param>
    /// <returns>受影响的行数</returns>
    Task<int> AddAndSaveAsync(T entity);

    /// <summary>
    /// 批量添加实体到上下文
    /// </summary>
    /// <param name="entities">实体列表</param>
    Task AddRangeAsync(IEnumerable<T> entities);

    /// <summary>
    /// 批量添加并立即保存
    /// </summary>
    /// <param name="entities">实体列表</param>
    /// <returns>受影响的行数</returns>
    Task<int> AddRangeAndSaveAsync(IEnumerable<T> entities);

    #endregion

    #region 更新（U - Update）

    /// <summary>
    /// 更新实体到上下文
    /// 【注意】需手动调用 SaveChangesAsync
    /// </summary>
    /// <param name="entity">要更新的实体</param>
    void Update(T entity);

    /// <summary>
    /// 更新实体并立即保存
    /// </summary>
    /// <param name="entity">要更新的实体</param>
    /// <returns>受影响的行数</returns>
    Task<int> UpdateAndSaveAsync(T entity);

    /// <summary>
    /// 批量更新实体
    /// </summary>
    /// <param name="entities">实体列表</param>
    void UpdateRange(IEnumerable<T> entities);

    /// <summary>
    /// 批量更新并保存
    /// </summary>
    /// <param name="entities">实体列表</param>
    /// <returns>受影响的行数</returns>
    Task<int> UpdateRangeAndSaveAsync(IEnumerable<T> entities);

    #endregion

    #region 删除（D - Delete）

    /// <summary>
    /// 删除实体
    /// 【注意】需手动调用 SaveChangesAsync
    /// </summary>
    /// <param name="entity">要删除的实体</param>
    void Delete(T entity);

    /// <summary>
    /// 删除实体并保存
    /// </summary>
    /// <param name="entity">要删除的实体</param>
    /// <returns>受影响的行数</returns>
    Task<int> DeleteAndSaveAsync(T entity);

    /// <summary>
    /// 批量删除
    /// </summary>
    /// <param name="entities">实体列表</param>
    void DeleteRange(IEnumerable<T> entities);

    /// <summary>
    /// 批量删除并保存
    /// </summary>
    /// <param name="entities">实体列表</param>
    /// <returns>受影响的行数</returns>
    Task<int> DeleteRangeAndSaveAsync(IEnumerable<T> entities);

    /// <summary>
    /// 根据ID删除
    /// 
    /// 【优化】使用 Attach 模式，避免先查询
    /// 【注意】不检查实体是否存在，SaveChanges 时不存在会抛异常
    /// </summary>
    /// <param name="id">实体ID</param>
    Task DeleteByIdAsync(Guid id);

    /// <summary>
    /// 根据ID删除并立即保存
    /// </summary>
    /// <param name="id">实体ID</param>
    /// <returns>受影响的行数</returns>
    Task<int> DeleteByIdAndSaveAsync(Guid id);

    /// <summary>
    /// 根据ID删除（先检查是否存在）
    /// 
    /// 【适用场景】需要知道实体是否存在时
    /// 【代价】多一次 SELECT 查询
    /// </summary>
    /// <param name="id">实体ID</param>
    /// <returns>true=已标记删除，false=不存在</returns>
    Task<bool> DeleteByIdWithCheckAsync(Guid id);

    #endregion

    #region 辅助方法

    /// <summary>
    /// 判断是否存在满足条件的实体
    /// </summary>
    /// <param name="predicate">查询条件</param>
    /// <returns>是否存在</returns>
    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);

    /// <summary>
    /// 统计满足条件的实体数量
    /// </summary>
    /// <param name="predicate">查询条件（可选）</param>
    /// <returns>数量</returns>
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null);

    /// <summary>
    /// 获取查询器（用于复杂查询）
    /// </summary>
    /// <param name="asNoTracking">是否不跟踪</param>
    /// <returns>IQueryable</returns>
    IQueryable<T> GetQueryable(bool asNoTracking = true);

    #endregion

    #region 工作单元

    /// <summary>
    /// 保存上下文所有更改到数据库
    /// 
    /// 【工作单元模式】
    /// 所有 CUD 操作先在内存中积累
    /// 调用此方法一次性提交（事务内）
    /// </summary>
    /// <returns>受影响的行数</returns>
    Task<int> SaveChangesAsync();

    #endregion
}
