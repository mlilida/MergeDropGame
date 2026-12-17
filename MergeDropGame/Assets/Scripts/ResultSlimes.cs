using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 게임 물리와 분리된 결과창 전용 원형 충돌. 좌표는 캔버스 기준이다.
internal sealed class ResultSlimes
{
    private sealed class Ball
    {
        public RectTransform view;
        public Vector2 position, velocity;
        public float radius, tilt, squash;
    }

    private readonly System.Collections.Generic.Dictionary<Material, Material> faces = new();

    public void Release()
    {
        foreach (var face in faces.Values) Object.Destroy(face);
        faces.Clear();
    }

    public IEnumerator Fall(GameManager game, RectTransform panel)
    {
        var area = (RectTransform)panel.parent;
        var balls = new Ball[9];
        float halfWidth = area.rect.width / 2f;
        float halfHeight = area.rect.height / 2f;
        float edge = panel.rect.width / 2f;
        float bottom = -panel.rect.height / 2f;
        float gravity = 3.3f * halfHeight;
        for (int i = 0; i < balls.Length; i++)
        {
            var piece = i < game.Pieces.Count ? game.Pieces[i] : null;
            if (!piece) piece = game.Config.Get(i % Mathf.Min(4, game.Config.TierCount)).prefab;
            var source = piece.Visual.GetComponentInChildren<SpriteRenderer>();
            var image = new GameObject("ResultSlime", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.raycastTarget = false;
            image.sprite = source.sprite;
            image.color = source.color;
            // 공유 머티리얼을 바꾸면 플레이 중인 슬라임까지 표정이 바뀐다.
            var original = source.sharedMaterial;
            if (!faces.TryGetValue(original, out var face))
            {
                face = new Material(original);
                face.SetFloat("_KnockedOut", 1f);
                faces.Add(original, face);
            }
            image.material = face;
            var view = image.rectTransform;
            view.SetParent(area, false);
            float side = i % 2 == 0 ? -1f : 1f;
            float radius = 83f + (i * 17 % 38);
            view.sizeDelta = Vector2.one * (2f * radius);
            view.gameObject.SetActive(false);
            balls[i] = new Ball {
                view = view, radius = radius,
                position = new Vector2(side * (edge - 20f), halfHeight + radius),
                velocity = new Vector2(side * 125f, -100f),
                tilt = side * 10f
            };
        }

        const float step = 1f / 120f;
        float clock = 0f, pending = 0f;
        int count = 0;
        while (clock < 5f)
        {
            pending += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            while (pending >= step)
            {
                pending -= step;
                clock += step;
                if (count < balls.Length && clock >= 0.34f + count * 0.205f)
                    balls[count++].view.gameObject.SetActive(true);
                for (int i = 0; i < count; i++)
                {
                    var b = balls[i];
                    b.velocity.y -= gravity * step;
                    b.position += b.velocity * step;
                    b.tilt -= b.velocity.x * step * 0.36f;
                    b.squash = Mathf.MoveTowards(b.squash, 0f, step * 1.5f);
                }
                for (int pass = 0; pass < 4; pass++)
                for (int i = 0; i < count; i++)
                {
                    var b = balls[i];
                    for (int j = 0; j < i; j++) Separate(b, balls[j]);
                    float side = Mathf.Sign(b.position.x);
                    float limit = halfWidth - b.radius * 0.55f;
                    if (Mathf.Abs(b.position.x) > limit)
                    {
                        b.position.x = side * limit;
                        b.velocity.x = -side * Mathf.Abs(b.velocity.x) * 0.35f;
                    }
                    // 결과창 옆을 지나면 안쪽으로 굴러 들어간다.
                    if (b.position.y > bottom - b.radius && b.position.y < -bottom + b.radius)
                    {
                        b.position.x = side * Mathf.Max(Mathf.Abs(b.position.x), edge + b.radius * 0.52f);
                        b.velocity.x = -side * (310f + (i % 3) * 155f);
                    }
                    float floor = -halfHeight + b.radius * 0.86f;
                    if (b.position.y < floor)
                    {
                        b.position.y = floor;
                        if (b.velocity.y < -240f) b.squash = 0.19f;
                        b.velocity.y = Mathf.Max(0f, -b.velocity.y * 0.19f);
                        b.velocity.x *= 0.94f;
                    }
                }
            }
            for (int i = 0; i < count; i++)
            {
                var b = balls[i];
                b.view.anchoredPosition = b.position;
                b.view.localRotation = Quaternion.Euler(0, 0, b.tilt);
                b.view.localScale = new Vector3(1 + b.squash, 1 - b.squash, 1);
            }
            yield return null;
        }
    }

    private static void Separate(Ball a, Ball b)
    {
        Vector2 delta = a.position - b.position;
        float distance = delta.magnitude;
        float overlap = a.radius + b.radius - distance;
        if (overlap <= 0f) return;
        Vector2 normal = distance > 0.001f ? delta / distance : Vector2.up;
        a.position += normal * (overlap * 0.5f);
        b.position -= normal * (overlap * 0.5f);
        float speed = Vector2.Dot(a.velocity - b.velocity, normal);
        if (speed >= 0f) return;
        Vector2 impulse = normal * (speed * 0.58f);
        a.velocity -= impulse;
        b.velocity += impulse;
    }
}
