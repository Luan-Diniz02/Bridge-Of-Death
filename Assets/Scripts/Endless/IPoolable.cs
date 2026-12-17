/// <summary>
/// Interface opcional para entidades gerenciadas pelo ObjectPoolManager
/// resetarem seu estado ao sair ou retornar para o pool.
/// </summary>
public interface IPoolable
{
    void OnSpawnFromPool();
    void OnReturnToPool();
}
