namespace Volleyball3D.Core
{
    /// <summary>
    /// Official indoor 6v6 volleyball court dimensions and physics defaults (meters / seconds).
    /// Coordinate convention:
    ///   X = court width (-4.5 to +4.5)
    ///   Y = height above floor (0 = floor)
    ///   Z = court length (-9.0 to +9.0), net sits at Z = 0
    ///   Home team defends Z < 0; Away team defends Z > 0.
    /// </summary>
    public static class VolleyballConstants
    {
        public const float CourtWidth = 9.0f;
        public const float HalfCourtWidth = CourtWidth * 0.5f;   // 4.5 m
        public const float CourtLength = 18.0f;
        public const float HalfCourtLength = CourtLength * 0.5f; // 9.0 m
        public const float AttackLineOffset = 3.0f;              // Z = ±3.0 m

        public const float MensNetHeight = 2.43f;
        public const float WomensNetHeight = 2.24f;
        public const float NetWidth = 9.5f;
        public const float NetBottomHeight = 1.43f;
        public const float AntennaHeightAboveNet = 0.80f;

        public const float BallRadius = 0.105f;                  // ~21 cm diameter
        public const float Gravity = -9.81f;
        public const float AirDrag = 0.18f;                      // Mild drag for arcade feel
        public const float MagnusCoefficient = 0.045f;           // Topspin dive effect

        public const int PlayersPerTeam = 6;
        public const int MaxTouchesPerSide = 3;
        public const int DefaultPointsToWinSet = 25;
        public const int DecidingSetPoints = 15;
        public const int SetsToWinBestOf3 = 2;
        public const int SetsToWinBestOf5 = 3;

        public static bool IsInsideCourt(float x, float z, float tolerance = 0f)
        {
            return System.Math.Abs(x) <= HalfCourtWidth + tolerance
                && System.Math.Abs(z) <= HalfCourtLength + tolerance;
        }
    }
}
