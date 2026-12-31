#ifndef GROUND_HOLES_INCLUDED
#define GROUND_HOLES_INCLUDED

// Zeminde o an açık olan delikler. Listeyi her kare GroundHoles.cs gönderir.
// Başka bir zemin shader'ında da delik açılabilsin istersen: bu dosyayı include et, renk pass'inde
// ApplyGroundHoles, derinlik pass'lerinde CutGroundHoles çağır.

#define MAX_GROUND_HOLES 32 // GroundHoles.MaxCount ile aynı olmalı

float4 _GroundHoles[MAX_GROUND_HOLES];         // xy = merkez (dünya XZ), z = yarıçap, w = kenar çizgisinin kalınlığı
float4 _GroundHoleRimColors[MAX_GROUND_HOLES];
float _GroundHoleCount;

/// Deliğin içine düşen pikselleri çizmez.
void CutGroundHoles(float3 positionWS)
{
    for (int i = 0; i < (int)_GroundHoleCount; i++)
        clip(distance(positionWS.xz, _GroundHoles[i].xy) - _GroundHoles[i].z);
}

/// Deliğin içini keser ve çevresine kenar çizgisini çizer.
half4 ApplyGroundHoles(half4 color, float3 positionWS)
{
    float aa = max(length(fwidth(positionWS.xz)) * 0.7, 0.0005);

    for (int i = 0; i < (int)_GroundHoleCount; i++)
    {
        float4 hole = _GroundHoles[i];
        float outside = distance(positionWS.xz, hole.xy) - hole.z;
        clip(outside);

        float rim = 1 - smoothstep(hole.w - aa, hole.w + aa, outside);
        color.rgb = lerp(color.rgb, (half3)_GroundHoleRimColors[i].rgb, (half)rim);
    }

    return color;
}

#endif
