namespace Chu2uDungeon.Persistence
{
    public interface ISaveValidator<in TDto>
    {
        bool ValidateAndSanitize(TDto dto, SaveDiagnosticLog log);
    }
}
