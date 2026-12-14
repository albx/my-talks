using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Demo.Net10.Data;

public sealed class QueryCommandInterceptor : DbCommandInterceptor
{
    private readonly ConcurrentDictionary<DbContextId, ConcurrentQueue<string>> _captures = new();

    public QueryCommandCapture BeginCapture(DbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var contextId = context.ContextId;
        var commands = new ConcurrentQueue<string>();
        if (!_captures.TryAdd(contextId, commands))
        {
            throw new InvalidOperationException("A SQL command capture is already active for this DbContext.");
        }

        return new QueryCommandCapture(this, contextId, commands);
    }

    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        Capture(command, eventData);
        return result;
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        Capture(command, eventData);
        return ValueTask.FromResult(result);
    }

    private void Capture(DbCommand command, CommandEventData eventData)
    {
        if (eventData.Context is { } context
            && _captures.TryGetValue(context.ContextId, out var commands))
        {
            commands.Enqueue(command.CommandText);
        }
    }

    private void EndCapture(DbContextId contextId) => _captures.TryRemove(contextId, out _);

    public sealed class QueryCommandCapture : IDisposable
    {
        private readonly DbContextId _contextId;
        private readonly ConcurrentQueue<string> _commands;
        private QueryCommandInterceptor? _interceptor;

        internal QueryCommandCapture(
            QueryCommandInterceptor interceptor,
            DbContextId contextId,
            ConcurrentQueue<string> commands)
        {
            _interceptor = interceptor;
            _contextId = contextId;
            _commands = commands;
        }

        public IReadOnlyList<string> Complete()
        {
            Interlocked.Exchange(ref _interceptor, null)?.EndCapture(_contextId);
            return _commands.ToArray();
        }

        public void Dispose() => Complete();
    }
}
