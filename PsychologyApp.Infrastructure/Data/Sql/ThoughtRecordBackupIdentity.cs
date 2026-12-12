using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PsychologyApp.Application.Models;

namespace PsychologyApp.Infrastructure.Data.Sql;

internal static class ThoughtRecordBackupIdentity
{
    internal static string FromLegacySnapshot(SessionResultDTO result)
    {
        string snapshot = string.Concat(Field(result.ItemKey), Field(SqliteTime.ToIso(result.CompletedAt)),
            Field(result.DurationSeconds.ToString(CultureInfo.InvariantCulture)), Field(result.PayloadJson),
            Field(result.PreIntensity?.ToString(CultureInfo.InvariantCulture)), Field(result.ProgramType),
            Field(result.ProgramWeek?.ToString(CultureInfo.InvariantCulture)),
            Field(result.PostIntensity?.ToString(CultureInfo.InvariantCulture)), Field(result.Note));
        return Hash(snapshot);
    }

    internal static string MigrationFingerprint(SessionResultDTO result) =>
        Hash(string.Concat("journal-migration:", FromLegacySnapshot(result),
            Field(result.FollowUpEvent), Field(result.FollowUpConclusion), Field(SqliteTime.ToIso(result.FollowUpUpdatedAt))));

    internal static string DistinguishIdenticalRows(string fingerprint, int ordinal) =>
        ordinal == 0 ? fingerprint : Hash(string.Create(CultureInfo.InvariantCulture, $"{fingerprint}:{ordinal}"));

    private static string Field(string? value) =>
        value is null ? "-" : string.Create(CultureInfo.InvariantCulture, $"{value.Length}:{value}");

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
