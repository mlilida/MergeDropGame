using UnityEngine;

// 미러볼 이상 첫 발견 때만 생성한다. 정지된 물리 시간과 무관하게 재생한다.
internal sealed class DiscoveryBurst
{
    private readonly SpriteRenderer rays;
    private readonly SpriteRenderer[] stars = new SpriteRenderer[22];
    private readonly Sprite starSprite;
    private readonly float diameter;
    private float elapsed;

    public DiscoveryBurst(Transform parent, Material material, int order, float size)
    {
        diameter = size;
        rays = Renderer("DiscoveryRays", parent, material, order, MakeSprite(256, true));
        starSprite = MakeSprite(64, false);
        for (int i = 0; i < stars.Length; i++)
            stars[i] = Renderer("Sparkle", rays.transform, material, order + 9, starSprite);
        Hide();
    }

    public void Play(Vector3 center)
    {
        elapsed = 0;
        rays.transform.position = center;
        rays.gameObject.SetActive(true);
        Tick(0, 1);
    }

    public void Tick(float dt, float opacity)
    {
        if (!rays.gameObject.activeSelf) return;
        elapsed += dt;
        float t = Mathf.Clamp01(elapsed / .6f);
        float reach = 1f - Mathf.Pow(1f-t, 3);
        var root = rays.transform;
        root.localScale = Vector3.one * (diameter * (1.1f + reach * 1.35f));
        root.localRotation = Quaternion.Euler(0, 0, elapsed * 18);
        rays.color = new Color(1, .88f, .4f, opacity * reach * .78f);
        for (int i = 0; i < stars.Length; i++)
        {
            float angle = i * 2.39996f;
            float pulse = .5f + .5f * Mathf.Sin(elapsed * 9 + i * 1.7f);
            var star = stars[i];
            float distance = .26f + .036f * (i % 5) + .012f * pulse;
            star.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * distance;
            star.transform.localScale = Vector3.one * (.023f + .056f * pulse);
            var color = i % 3 == 0 ? Color.white : new Color(1f,.87f,.18f);
            color.a = reach * opacity;
            star.color = color;
        }
    }

    public void Hide() => rays.gameObject.SetActive(false);

    public void Dispose()
    {
        Object.Destroy(starSprite.texture);
        Object.Destroy(starSprite);
        if (!rays) return;
        Object.Destroy(rays.sprite.texture);
        Object.Destroy(rays.sprite);
        Object.Destroy(rays.gameObject);
    }

    private static SpriteRenderer Renderer(string name, Transform parent, Material material, int order, Sprite sprite)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.sprite = sprite;
        if (material) sr.sharedMaterial = material;
        sr.sortingOrder = order;
        return sr;
    }

    private static Sprite MakeSprite(int size, bool sun)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y=0; y<size; y++)
        for (int x=0; x<size; x++)
        {
            float u = (2*x+1f)/size-1, v = (2*y+1f)/size-1;
            float radius = Mathf.Sqrt(u*u + v*v);
            float alpha = sun
                ? Mathf.Clamp01((1-radius)*1.7f) * (.14f + .86f*Mathf.SmoothStep(0,1,Mathf.Cos(14*Mathf.Atan2(v,u))))
                : Mathf.Clamp01((1-Mathf.Sqrt(Mathf.Abs(u))-Mathf.Sqrt(Mathf.Abs(v))) * 12);
            pixels[y*size+x] = new Color(1,1,1,alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0,0,size,size), Vector2.one*.5f, size, 0, SpriteMeshType.FullRect);
    }
}
