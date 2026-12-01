namespace VascoRunner
{
    /// <summary>Lado de quem atira ou recebe dano. Um tiro só machuca o time oposto.</summary>
    public enum Team
    {
        Player,
        Enemy
    }

    /// <summary>
    /// Qualquer coisa que pode levar dano (o Vasco, os barcos inimigos...).
    /// O projétil não precisa saber QUEM acertou, só que é um IDamageable do outro time.
    /// </summary>
    public interface IDamageable
    {
        Team Team { get; }

        /// <summary>Aplica dano. Retorna true se o dano foi aceito.</summary>
        bool TakeHit(int amount);
    }
}
