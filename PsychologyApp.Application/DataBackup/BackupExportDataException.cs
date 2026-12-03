using PsychologyApp.Application.Exceptions;

namespace PsychologyApp.Application.DataBackup;

/// <summary>Stored data could not be read, so the export cannot produce a complete backup.</summary>
public sealed class BackupExportDataException(string message, Exception innerException) : AppException(message, innerException);
