namespace Chu2uDungeon.Persistence
{
    public interface ISaveMigrationStep
    {
        string FormatId { get; }
        int FromVersion { get; }
        int ToVersion { get; }
        string MigratePayloadJson(string fromPayloadJson, SaveDiagnosticLog log);
    }
}
