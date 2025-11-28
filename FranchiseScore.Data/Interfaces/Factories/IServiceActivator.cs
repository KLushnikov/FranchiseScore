namespace FranchiseScore.Data.Interfaces.Factories
{
    public interface IServiceActivator
    {
        T Create<T>(params object[] args);
    }
}
