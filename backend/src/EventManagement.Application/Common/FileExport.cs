namespace EventManagement.Application.Common;

/// <summary>A generated file (for example a CSV report) returned by a service.</summary>
public record FileExport(string FileName, string ContentType, byte[] Content);
