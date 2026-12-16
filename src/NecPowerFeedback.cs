namespace PDT.NecDisplay.EPI
{
    /// <summary>
    /// Reads the power state from NEC replies and decides whether a reported state
    /// applies while a warm-up or cool-down is in progress.
    /// No Essentials or Crestron dependencies, so the test project compiles it directly.
    /// </summary>
    internal static class NecPowerFeedback
    {
        public const byte ModeOn = 0x31;
        public const byte ModeStandby = 0x32;
        public const byte ModeSuspend = 0x33;
        public const byte ModeOff = 0x34;

        private const int StatusModeIndex = 23;
        private const int ControlModeIndex = 19;

        /// <summary>
        /// Reads the power state from a power status read reply ("0200D6...") or a
        /// power control reply ("00C203D6..."). Returns false for any other reply, and
        /// for a mode that doesn't map to on or off (suspend).
        /// </summary>
        public static bool TryGetPowerIsOn(byte[] bytes, out bool isOn)
        {
            isOn = false;

            if (bytes == null || bytes.Length <= ControlModeIndex)
                return false;

            if (IsPowerStatusReply(bytes))
            {
                if (bytes.Length <= StatusModeIndex)
                    return false;

                switch (bytes[StatusModeIndex])
                {
                    case ModeOn:
                        isOn = true;
                        return true;
                    case ModeStandby:
                    case ModeOff:
                        return true;
                    default:
                        return false;
                }
            }

            if (IsPowerControlReply(bytes))
            {
                switch (bytes[ControlModeIndex])
                {
                    case ModeOn:
                        isOn = true;
                        return true;
                    case ModeOff:
                        return true;
                    default:
                        return false;
                }
            }

            return false;
        }

        /// <summary>
        /// During a warm-up the display can still report standby, and during a cool-down
        /// it can still report on. Those reports are ignored so the commanded state holds
        /// until the transition ends and the display is polled again.
        /// </summary>
        public static bool ShouldApply(bool reportedOn, bool isWarmingUp, bool isCoolingDown)
        {
            if (isWarmingUp && !reportedOn)
                return false;

            if (isCoolingDown && reportedOn)
                return false;

            return true;
        }

        private static bool IsPowerStatusReply(byte[] b) =>
            b[9] == 0x32 && b[10] == 0x30 && b[11] == 0x30 && b[12] == 0x44 && b[13] == 0x36;

        private static bool IsPowerControlReply(byte[] b) =>
            b[9] == 0x30 && b[10] == 0x43 && b[11] == 0x32 && b[12] == 0x30 && b[13] == 0x33;
    }
}
