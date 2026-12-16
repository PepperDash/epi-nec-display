#nullable disable

namespace PDT.NecDisplay.EPI
{
    /// <summary>
    /// Reads the selected input from NEC replies, and the operation code and value an
    /// input command sets. No Essentials or Crestron dependencies, so the test project
    /// compiles it directly.
    /// </summary>
    /// <remarks>
    /// A get or set parameter reply carries, from byte 8: result (2), operation code
    /// page and code (4), type (2), maximum (4), current value (4). Type and maximum
    /// vary by model (one display replies type 01, maximum 0089), so only the result,
    /// the operation code and the current value are used.
    /// </remarks>
    internal static class NecInputFeedback
    {
        public const string InputOpCode = "0060";
        public const string InputOpCodeAlt = "1106";

        private const int ResultIndex = 8;
        private const int OpCodeIndex = 10;
        private const int ValueIndex = 20;
        private const int MinReplyLength = ValueIndex + 4;

        // Input command layout: source, type, length (4) + STX, then operation code (4) and value (4)
        private const int CommandOpCodeIndex = 5;
        private const int CommandValueIndex = 9;

        /// <summary>
        /// Reads the operation code and current value from a successful input reply
        /// (operation code 0060 or 1106). Returns false for any other reply.
        /// </summary>
        public static bool TryGetInput(byte[] bytes, out string opCode, out string value)
        {
            opCode = null;
            value = null;

            if (bytes == null || bytes.Length < MinReplyLength)
                return false;

            if (bytes[ResultIndex] != 0x30 || bytes[ResultIndex + 1] != 0x30)
                return false;

            var code = Read(bytes, OpCodeIndex);
            if (code != InputOpCode && code != InputOpCodeAlt)
                return false;

            opCode = code;
            value = Read(bytes, ValueIndex);
            return true;
        }

        /// <summary>
        /// Reads the operation code and value an input command sets, so a reply can be
        /// matched to the input that sends that command.
        /// </summary>
        public static bool TryGetCommandTarget(string command, out string opCode, out string value)
        {
            opCode = null;
            value = null;

            if (command == null || command.Length < CommandValueIndex + 4)
                return false;

            opCode = command.Substring(CommandOpCodeIndex, 4);
            value = command.Substring(CommandValueIndex, 4);
            return true;
        }

        private static string Read(byte[] bytes, int index) =>
            new string(new[] { (char)bytes[index], (char)bytes[index + 1], (char)bytes[index + 2], (char)bytes[index + 3] });
    }
}
