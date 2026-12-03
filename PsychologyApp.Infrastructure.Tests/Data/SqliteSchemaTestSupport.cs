using Dapper;
using Microsoft.Data.Sqlite;

namespace PsychologyApp.Infrastructure.Tests.Data;

internal static class SqliteSchemaTestSupport
{
    /// <summary>
    /// Rewind the columns added by chat migrations when a fixture rewinds the stored schema version.
    /// </summary>
    public static async Task RevertChatColumnsAfterVersion15Async(SqliteConnection connection)
    {
        await RevertVersion19Async(connection);
        await connection.ExecuteAsync("DROP INDEX IF EXISTS UX_ChatSessions_BackupKey;");
        await connection.ExecuteAsync("ALTER TABLE ChatSessions DROP COLUMN BackupKey;");
        await connection.ExecuteAsync("ALTER TABLE ChatMessages DROP COLUMN OriginalCreatedAt;");
    }

    public static Task RevertVersion19Async(SqliteConnection connection) => connection.ExecuteAsync("""
        DROP INDEX IX_ChatMessages_Session_Time;
        DROP INDEX UX_MoodEntries_BackupKey;
        ALTER TABLE MoodEntries DROP COLUMN BackupKey;
        """);
}
