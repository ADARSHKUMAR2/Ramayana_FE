namespace Source.Combat
{
    /// <summary>Contract for scene objects that can receive combat damage.</summary>
    public interface IDamageable
    {
        void TakeDamage(float damage);
    }
}