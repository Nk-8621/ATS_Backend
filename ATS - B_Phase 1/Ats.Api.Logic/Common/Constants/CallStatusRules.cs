namespace Ats.Api.Logic.Common.Constants
{
    /// <summary>
    /// Call status order and the moves a recruiter may make (ids as in dbo.CallStatuses).
    /// Order on screen: Not called → Not reachable → Call back → Connected → Interested / Not interested.
    /// A call never goes back to Not called; once the candidate was reached it does not go back to Not reachable;
    /// Interested and Not interested can swap (the candidate changed their mind). The HR Manager can correct any status.
    /// </summary>
    public static class CallStatusRules
    {
        public const byte NotCalled = 1;
        public const byte Connected = 2;
        public const byte NotReachable = 3;
        public const byte CallBack = 4;
        public const byte Interested = 5;
        public const byte NotInterested = 6;

        private static readonly Dictionary<byte, byte[]> Allowed = new()
        {
            [NotCalled] = [NotReachable, CallBack, Connected, Interested, NotInterested],
            [NotReachable] = [CallBack, Connected, Interested, NotInterested],
            [CallBack] = [NotReachable, Connected, Interested, NotInterested],
            [Connected] = [CallBack, Interested, NotInterested],
            [Interested] = [NotInterested],
            [NotInterested] = [Interested],
        };

        public static bool CanMove(byte from, byte to, bool isHrManager) =>
            from == to || isHrManager || (Allowed.TryGetValue(from, out var next) && next.Contains(to));
    }
}
