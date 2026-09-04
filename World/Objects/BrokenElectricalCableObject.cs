using System.Numerics;
using Raylib_cs;

namespace RaylibHaloClone;

/// <summary>A lightweight, reusable intermittent electrical flash for severed cable ends.</summary>
public sealed class BrokenElectricalCableObject : IUpdatableLevelObject, IResettableLevelObject
{
    private const float MinInterval = 2f;
    private const float MaxInterval = 6f;
    private const float FlashDuration = 0.2f;
    private const float SparkLifetime = 0.42f;
    private const float Gravity = 2.4f;

    private readonly Vector3 emissionDirection;
    private readonly List<Spark> sparks = new(6);
    private float timeUntilFlash;
    private float flashRemaining;

    public BrokenElectricalCableObject(Vector3 position, Vector3 emissionDirection)
    {
        Position = position;
        this.emissionDirection = emissionDirection.LengthSquared() > 0.001f
            ? Vector3.Normalize(emissionDirection)
            : Vector3.UnitY;
        Interval = RandomRange(MinInterval, MaxInterval);
        SparkCount = Random.Shared.Next(3, 7);
        timeUntilFlash = RandomRange(0.5f, 1.5f);
    }

    public Vector3 Position { get; }
    public Vector3 Size { get; } = new(0.25f, 0.25f, 0.25f);
    public float Interval { get; private set; }
    public int SparkCount { get; private set; }
    public bool IsFlashing => flashRemaining > 0f;
    public int ActiveSparkCount => sparks.Count;

    public void Update(float deltaTime)
    {
        flashRemaining = MathF.Max(0f, flashRemaining - deltaTime);
        timeUntilFlash -= deltaTime;
        if (timeUntilFlash <= 0f)
        {
            EmitFlash();
            // Re-randomising every cycle prevents nearby cable ends from synchronising.
            Interval = RandomRange(MinInterval, MaxInterval);
            SparkCount = Random.Shared.Next(3, 7);
            timeUntilFlash = Interval;
        }

        for (int index = sparks.Count - 1; index >= 0; index--)
        {
            Spark spark = sparks[index];
            spark.Age += deltaTime;
            if (spark.Age >= spark.Lifetime)
            {
                sparks.RemoveAt(index);
                continue;
            }

            spark.Velocity += Vector3.UnitY * -Gravity * deltaTime;
            spark.Position += spark.Velocity * deltaTime;
            sparks[index] = spark;
        }
    }

    public void Render(bool lightsOn)
    {
        if (flashRemaining > 0f)
        {
            float intensity = flashRemaining / FlashDuration;
            int alpha = (int)(255f * intensity);
            Raylib.DrawSphere(Position, 0.12f + intensity * 0.18f, new Color(220, 245, 255, alpha));
            Raylib.DrawLine3D(Position - emissionDirection * 0.18f, Position + emissionDirection * 0.32f,
                new Color(235, 250, 255, alpha));
        }

        foreach (Spark spark in sparks)
        {
            float remaining = 1f - spark.Age / spark.Lifetime;
            Color color = new(175, 225, 255, (int)(255f * remaining));
            Vector3 tail = spark.Position - spark.Velocity * 0.08f;
            Raylib.DrawLine3D(tail, spark.Position, color);
            Raylib.DrawLine3D(Vector3.Lerp(tail, spark.Position, 0.35f), spark.Position,
                new Color(245, 252, 255, (int)(255f * remaining)));
        }
    }

    public void Reset()
    {
        sparks.Clear();
        flashRemaining = 0f;
        Interval = RandomRange(MinInterval, MaxInterval);
        SparkCount = Random.Shared.Next(3, 7);
        timeUntilFlash = RandomRange(0.5f, 1.5f);
    }

    private void EmitFlash()
    {
        flashRemaining = FlashDuration;
        sparks.Clear();
        for (int index = 0; index < SparkCount; index++)
        {
            Vector3 spread = new(RandomRange(-1f, 1f), RandomRange(-0.35f, 1f), RandomRange(-1f, 1f));
            Vector3 direction = Vector3.Normalize(emissionDirection * 1.4f + spread);
            sparks.Add(new Spark(Position, direction * RandomRange(1.7f, 3.6f),
                SparkLifetime * RandomRange(0.65f, 1f)));
        }
    }

    private static float RandomRange(float minimum, float maximum) =>
        minimum + Random.Shared.NextSingle() * (maximum - minimum);

    private struct Spark(Vector3 position, Vector3 velocity, float lifetime)
    {
        public Vector3 Position = position;
        public Vector3 Velocity = velocity;
        public float Lifetime = lifetime;
        public float Age;
    }
}
