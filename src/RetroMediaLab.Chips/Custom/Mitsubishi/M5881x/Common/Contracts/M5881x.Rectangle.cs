namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;

/// <summary>Rectangle interne, exprimé dans les coordonnées de la simulation de référence.</summary>
internal readonly record struct M5881xRectangle(int X, int Y, int Width, int Height)
{
    internal int Right => X + Width;
    internal int Bottom => Y + Height;
    internal bool Intersects(M5881xRectangle other) =>
        X < other.Right && Right > other.X && Y < other.Bottom && Bottom > other.Y;
}
