namespace EduApply.Admission.DAL;
// Preserved starter data, deliberately separate from the future SQL-backed campaign store.
public sealed class DemoCatalogReader
{
    public Task<IReadOnlyList<DemoCampaign>> ListAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<DemoCampaign>>([new("demo-2027", "Примерен прием 2027/2028", "2027/2028",
            [new("Приложно програмиране", 26), new("Компютърни мрежи", 26)])]);
    }
}
