/// <summary>
/// Doğru anda vurulursa ağır knockback yiyen hedefler. Saldıran taraf düşmanın türünü bilmek zorunda kalmaz.
/// </summary>
public interface ICounterable
{
    bool IsCounterable { get; }
}
