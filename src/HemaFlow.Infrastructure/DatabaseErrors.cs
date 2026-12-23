using System.Data.Common;
using Npgsql;

namespace HemaFlow.Infrastructure;

public static class DatabaseErrors
{
    public static bool IsUnavailable(Exception? exception) => exception switch
    {
        null => false,
        DbException { IsTransient: true } => true,
        _ => IsUnavailable(exception.InnerException),
    };

    public static bool IsInvalidText(Exception? exception) => exception switch
    {
        null => false,
        PostgresException { SqlState: PostgresErrorCodes.CharacterNotInRepertoire } => true,
        _ => IsInvalidText(exception.InnerException),
    };
}