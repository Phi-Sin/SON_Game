namespace SON.Player
{
    /// <summary>Số layer dùng chung (khai báo trong TagManager).</summary>
    public static class WorldLayers
    {
        public const int Player = 6;
        public const int World = 7;
        /// <summary>Bệ mỏng một chiều.</summary>
        public const int OneWay = 8;
        public const int WorldMask = 1 << World;
        public const int OneWayMask = 1 << OneWay;
    }
}
