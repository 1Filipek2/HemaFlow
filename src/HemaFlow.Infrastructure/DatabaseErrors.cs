using System.Data.Common;

namespace HemaFlow.Infrastructure;

public static class DatabaseErrors
{
    public static bool IsUnavailable(Exception? exception) => exception switch
    {
        null => false,
        DbException { IsTransient: true } => true,
        _ => IsUnavailable(exception.InnerException),
    };
}