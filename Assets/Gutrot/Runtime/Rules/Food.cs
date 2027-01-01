namespace Gutrot
{
    /// <summary>What a thing is. The same kind decides how it looks outside and which room it becomes.</summary>
    public enum FoodKind { Puffcap, Pebblet, Dewbead, Ribcurl, Thornbud, Glowgrub, OldTooth, Tidebell, Sneezel, Hushmoth }

    public readonly struct Morsel
    {
        public readonly FoodKind Kind;
        public readonly float Size;
        public Morsel(FoodKind kind, float size) { Kind = kind; Size = size; }
    }
}
