/// <summary>Canı ekranda gösterilebilen her şey: player, düşman, boss. Göstergeler sadece bunu okur.</summary>
public interface IHealthSource
{
    float CurrentHealth { get; }
    float MaxHealth { get; }
}
