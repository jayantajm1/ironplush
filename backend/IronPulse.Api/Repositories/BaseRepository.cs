using System.Data;
using Dapper;
using IronPulse.Api.Data;

namespace IronPulse.Api.Repositories;

/// <summary>
/// Generic contract for basic CRUD operations on an entity.
/// </summary>
public interface IBaseRepository<TEntity> where TEntity : class
{
    Task<TEntity?> GetByIdAsync(int id);
    Task<List<TEntity>> GetAllAsync();
    Task<bool> DeleteByIdAsync(int id);
}

/// <summary>
/// Abstract base repository encapsulating Dapper connection lifecycle and query execution.
/// </summary>
public abstract class BaseRepository
{
    private readonly IDapperContext _context;

    protected BaseRepository(IDapperContext context)
    {
        _context = context;
    }

    protected IDbConnection CreateConnection() => _context.CreateConnection();

    protected async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? param = null)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<T>(sql, param);
    }

    protected async Task<T> QueryFirstAsync<T>(string sql, object? param = null)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstAsync<T>(sql, param);
    }

    protected async Task<List<T>> QueryListAsync<T>(string sql, object? param = null)
    {
        using var conn = CreateConnection();
        return (await conn.QueryAsync<T>(sql, param)).ToList();
    }

    protected async Task<int> ExecuteAsync(string sql, object? param = null)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteAsync(sql, param);
    }

    protected async Task<T> ExecuteScalarAsync<T>(string sql, object? param = null)
    {
        using var conn = CreateConnection();
        return (await conn.ExecuteScalarAsync<T>(sql, param))!;
    }
}

/// <summary>
/// Abstract generic CRUD repository leveraging inheritance and polymorphism for standard table operations.
/// </summary>
public abstract class CrudRepository<TEntity> : BaseRepository, IBaseRepository<TEntity>
    where TEntity : class
{
    protected CrudRepository(IDapperContext context) : base(context) { }

    protected abstract string TableName { get; }
    protected virtual string DefaultOrderBy => "id DESC";

    public virtual Task<TEntity?> GetByIdAsync(int id)
        => QueryFirstOrDefaultAsync<TEntity>($"SELECT * FROM {TableName} WHERE id = @Id", new { Id = id });

    public virtual Task<List<TEntity>> GetAllAsync()
        => QueryListAsync<TEntity>($"SELECT * FROM {TableName} ORDER BY {DefaultOrderBy}");

    public virtual async Task<bool> DeleteByIdAsync(int id)
    {
        var affected = await ExecuteAsync($"DELETE FROM {TableName} WHERE id = @Id", new { Id = id });
        return affected > 0;
    }
}
