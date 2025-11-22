namespace FranchiseScore.Data.Interfaces.Factories
{
    public interface IKeyedServiceResolver
    {
        T? Resolver<T>(object? serviceKey);
    }
}
