namespace SON.Chapter
{
    /// <summary>Thứ tự vẽ của chương chơi (mọi vật liệu đều trong suốt, không ghi depth).</summary>
    public static class SortOrder
    {
        public const int Sky = -200;
        /// <summary>Nền ngoài trời: xa -200, giữa -195, gần -190, sát -185; nội thất cộng thêm 20.</summary>
        public const int Backdrop = -200;
        public const int FarGround = -72;
        public const int DeepGround = -66;
        public const int BackWall = -60;
        public const int Ledge = -50;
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
