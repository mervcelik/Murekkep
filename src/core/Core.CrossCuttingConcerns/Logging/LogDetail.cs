namespace Core.CrossCuttingConcerns.Logging;

/// <summary>Bir isteğin yapılandırılmış log kaydı (pipeline'lar tarafından kullanılır).</summary>
public sealed record LogDetail(string RequestName, TimeSpan Elapsed, bool Succeeded);
