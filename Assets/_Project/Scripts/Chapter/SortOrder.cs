namespace SON.Chapter
{
    /// <summary>Thứ tự vẽ của chương chơi (mọi vật liệu đều trong suốt, không ghi depth).</summary>
    public static class SortOrder
    {
        public const int Sky = -200;
        public const int Backdrop = -190;
        public const int BackWall = -60;
        public const int BackProps = -40;
        public const int Glow = -35;
        public const int Props = -30;
        public const int Terrain = -20;
        public const int Hazard = -15;
        public const int Actors = -10;
        public const int Player = -5;
        public const int Foreground = 40;
    }
}
