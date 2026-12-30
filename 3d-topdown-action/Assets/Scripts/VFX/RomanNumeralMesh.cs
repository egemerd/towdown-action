using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sayıyı Romen rakamı olarak düz çizgilerden kurulu bir mesh'e çevirir. Font gerekmez, her boyutta keskin kalır.
/// Rakamın yüksekliği 1 birimdir, merkezi orijindedir ve kameraya XY düzleminden bakar.
/// </summary>
public static class RomanNumeralMesh
{
    private const float Half = 0.5f;    // yüksekliğin yarısı
    private const float SerifHeight = 0.12f;
    private const float LetterWidth = 0.82f; // V ve X

    private static readonly (int value, string letters)[] Symbols =
        { (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") };

    public static string ToRoman(int number)
    {
        string text = "";
        foreach ((int value, string letters) in Symbols)
            for (; number >= value; number -= value)
                text += letters;
        return text;
    }

    /// <param name="thickness">Çizgi kalınlığı (yükseklik = 1).</param>
    /// <param name="outline">Kenar kalınlığı (yükseklik = 1). 0 ise kenar çizilmez.</param>
    public static void Build(Mesh mesh, int number, float thickness, float outline, Color color, Color outlineColor)
    {
        var strokes = new List<Vector2[]>();
        var gaps = new List<Vector2[]>();
        BuildStrokes(ToRoman(number), thickness, strokes, gaps);

        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var triangles = new List<int>();

        // Önce kenarlar: rakamın çizgileri hepsinin üstüne gelir, harfler arasında kenar izi kalmaz
        if (outline > 0f)
        {
            foreach (Vector2[] gap in gaps)
                AddConvex(gap, outlineColor, vertices, colors, triangles);
            foreach (Vector2[] stroke in strokes)
                AddConvex(Expand(stroke, outline), outlineColor, vertices, colors, triangles);
        }
        foreach (Vector2[] stroke in strokes)
            AddConvex(stroke, color, vertices, colors, triangles);

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }

    /// <param name="gaps">I'ların ayakları arasında kalan boşluk. Kenar rengiyle dolar ki arkadan geçen
    /// beyaz savuruş çizgilerin arasından görünüp rakamı bozmasın.</param>
    private static void BuildStrokes(string text, float t, List<Vector2[]> strokes, List<Vector2[]> gaps)
    {
        float serif = t * 0.62f; // çizginin iki yanına taşan ayak
        float x = 0f;

        foreach (char letter in text)
        {
            if (letter == 'I')
            {
                float width = t + serif * 2f;
                strokes.Add(Slanted(x + width * 0.5f, x + width * 0.5f, t));
                strokes.Add(Bar(x, x + width, true));
                strokes.Add(Bar(x, x + width, false));
                gaps.Add(Slanted(x + width * 0.5f, x + width * 0.5f, width));
                x += width; // yan yana I'ların ayakları birleşir
                continue;
            }

            // Eğik çizgi aynı kalınlıkta görünsün diye yatayda biraz geniş
            float w = t * 1.15f;
            float left = x + serif + w * 0.5f, right = x + LetterWidth + serif - w * 0.5f, middle = (left + right) * 0.5f;
            bool isX = letter == 'X';
            strokes.Add(Slanted(left, isX ? right : middle, w));
            strokes.Add(Slanted(right, isX ? left : middle, w));
            AddFeet(strokes, left, right, w, serif, true);
            if (isX) AddFeet(strokes, left, right, w, serif, false);
            x += LetterWidth + serif * 2f;
        }

        // Ortala
        foreach (Vector2[] stroke in strokes) Shift(stroke, -x * 0.5f);
        foreach (Vector2[] gap in gaps) Shift(gap, -x * 0.5f);
    }

    private static void Shift(Vector2[] shape, float x)
    {
        for (int i = 0; i < shape.Length; i++) shape[i].x += x;
    }

    private static void AddFeet(List<Vector2[]> strokes, float left, float right, float width, float serif, bool top)
    {
        float reach = width * 0.5f + serif;
        strokes.Add(Bar(left - reach, left + reach, top));
        strokes.Add(Bar(right - reach, right + reach, top));
    }

    /// <summary>Üstten alta inen çizgi; üst ve alt uçları yatay kesilir.</summary>
    private static Vector2[] Slanted(float topX, float bottomX, float width) => new[]
    {
        new Vector2(topX - width * 0.5f, Half), new Vector2(topX + width * 0.5f, Half),
        new Vector2(bottomX + width * 0.5f, -Half), new Vector2(bottomX - width * 0.5f, -Half)
    };

    private static Vector2[] Bar(float fromX, float toX, bool top)
    {
        float high = top ? Half : -Half + SerifHeight;
        return new[]
        {
            new Vector2(fromX, high), new Vector2(toX, high),
            new Vector2(toX, high - SerifHeight), new Vector2(fromX, high - SerifHeight)
        };
    }

    /// <summary>Dışbükey, saat yönünde verilen şekli her kenarından eşit miktarda büyütür.</summary>
    private static Vector2[] Expand(Vector2[] shape, float amount)
    {
        var result = new Vector2[shape.Length];
        for (int i = 0; i < shape.Length; i++)
        {
            Vector2 before = OutwardNormal(shape[(i + shape.Length - 1) % shape.Length], shape[i]);
            Vector2 after = OutwardNormal(shape[i], shape[(i + 1) % shape.Length]);
            Vector2 corner = (before + after).normalized;
            result[i] = shape[i] + corner * (amount / Mathf.Max(0.5f, Vector2.Dot(corner, after)));
        }
        return result;
    }

    private static Vector2 OutwardNormal(Vector2 from, Vector2 to)
    {
        Vector2 edge = (to - from).normalized;
        return new Vector2(-edge.y, edge.x);
    }

    private static void AddConvex(Vector2[] shape, Color color, List<Vector3> vertices, List<Color> colors, List<int> triangles)
    {
        int first = vertices.Count;
        foreach (Vector2 point in shape)
        {
            vertices.Add(point);
            colors.Add(color);
        }

        for (int i = 1; i < shape.Length - 1; i++)
        {
            triangles.Add(first);
            triangles.Add(first + i);
            triangles.Add(first + i + 1);
        }
    }
}
