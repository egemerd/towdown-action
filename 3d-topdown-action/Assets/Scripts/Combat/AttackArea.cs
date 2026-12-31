using System;
using UnityEngine;

public enum AttackShape
{
    Circle = 0,
    Ring = 1,
    Cone = 2,
    Strip = 3,
}

/// <summary>
/// Bir saldırının yerdeki alanı. İşareti çizen de hasarı veren de bu alanı kullanır, bu yüzden oyuncu
/// her zaman gerçekten vurulacak yeri görür.
/// </summary>
[Serializable]
public struct AttackArea
{
    public AttackShape shape;

    [Tooltip("Daire, halka, koni: yarıçap. Şerit: uzunluk.")]
    [Min(0.1f)] public float size;
    [Tooltip("Halka: ortadaki güvenli dairenin yarıçapı.")]
    [Min(0f)] public float innerSize;
    [Tooltip("Koni: açıklık (derece).")]
    [Range(10f, 360f)] public float angle;
    [Tooltip("Şerit: genişlik.")]
    [Min(0.05f)] public float width;

    public static AttackArea Circle(float radius) =>
        new AttackArea { shape = AttackShape.Circle, size = radius };

    public static AttackArea Ring(float innerRadius, float radius) =>
        new AttackArea { shape = AttackShape.Ring, size = radius, innerSize = innerRadius };

    public static AttackArea Cone(float radius, float angle) =>
        new AttackArea { shape = AttackShape.Cone, size = radius, angle = angle };

    public static AttackArea Strip(float length, float width) =>
        new AttackArea { shape = AttackShape.Strip, size = length, width = width };

    /// <param name="origin">Daire ve halkada merkez, koni ve şeritte saldıranın yeri.</param>
    /// <param name="direction">Koninin ve şeridin baktığı yön.</param>
    public bool Contains(Vector3 origin, Vector3 direction, Vector3 point)
    {
        Vector3 offset = point - origin;
        offset.y = 0f;
        direction.y = 0f;
        float distance = offset.magnitude;

        switch (shape)
        {
            case AttackShape.Ring:
                return distance >= innerSize && distance <= size;

            case AttackShape.Cone:
                return distance <= size && (distance < 0.01f || Vector3.Angle(direction, offset) <= angle * 0.5f);

            case AttackShape.Strip:
                direction.Normalize();
                float along = Vector3.Dot(offset, direction);
                float aside = Mathf.Abs(Vector3.Cross(direction, offset).y);
                return along >= 0f && along <= size && aside <= width * 0.5f;

            default:
                return distance <= size;
        }
    }
}
