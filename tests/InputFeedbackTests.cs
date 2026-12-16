using System.Text;
using FluentAssertions;
using Xunit;

namespace PDT.NecDisplay.EPI.Tests;

public class InputFeedbackTests
{
    // Captured from a display on HDMI 1 (stream debug, 2026-12-16): reply to the 1106 input poll.
    // Type 01 and maximum 0089, where the driver's old keys expected 00 and 0088.
    private const string CapturedInputReply = "\x01" + "00AD12" + "\x02" + "0011060100890011" + "\x03" + "\x01";

    // Captured in the same poll cycle: power status reply, display on.
    private const string CapturedPowerReply = "\x01" + "00AB12" + "\x02" + "0200D60000040001" + "\x03" + "t";

    // Input commands as sent by the driver (NecDisplay.Hdmi1Cmd, Hdmi2Cmd, Dp1Cmd)
    private const string Hdmi1Cmd = "\x30\x45\x30\x41\x02\x31\x31\x30\x36\x30\x30\x31\x31\x03";
    private const string Hdmi2Cmd = "\x30\x45\x30\x41\x02\x31\x31\x30\x36\x30\x30\x31\x32\x03";
    private const string Dp1Cmd = "\x30\x45\x30\x41\x02\x30\x30\x36\x30\x30\x30\x30\x46\x03";

    private static byte[] Bytes(string s) => Encoding.Latin1.GetBytes(s);

    [Fact]
    public void Captured_Input_Reply_Reads_Operation_Code_And_Value()
    {
        NecInputFeedback.TryGetInput(Bytes(CapturedInputReply), out var opCode, out var value).Should().BeTrue();
        opCode.Should().Be("1106");
        value.Should().Be("0011");
    }

    [Fact]
    public void Captured_Input_Reply_Matches_Hdmi1_Only()
    {
        NecInputFeedback.TryGetInput(Bytes(CapturedInputReply), out var opCode, out var value);

        Target(Hdmi1Cmd).Should().Be((opCode, value));
        Target(Hdmi2Cmd).Should().NotBe((opCode, value));
        Target(Dp1Cmd).Should().NotBe((opCode, value));
    }

    [Fact]
    public void Captured_Power_Reply_Is_Not_An_Input_Reply()
    {
        NecInputFeedback.TryGetInput(Bytes(CapturedPowerReply), out _, out _).Should().BeFalse();
    }

    [Fact]
    public void Captured_Power_Reply_Reports_On()
    {
        NecPowerFeedback.TryGetPowerIsOn(Bytes(CapturedPowerReply), out var isOn).Should().BeTrue();
        isOn.Should().BeTrue();
    }

    [Fact]
    public void Captured_Input_Reply_Is_Not_A_Power_Reply()
    {
        NecPowerFeedback.TryGetPowerIsOn(Bytes(CapturedInputReply), out _).Should().BeFalse();
    }

    [Fact]
    public void Error_Result_Is_Ignored()
    {
        // Result 01: the display doesn't support the setting; the current value is meaningless
        var reply = "\x01" + "00AD12" + "\x02" + "0111060100890011" + "\x03" + "\x00";
        NecInputFeedback.TryGetInput(Bytes(reply), out _, out _).Should().BeFalse();
    }

    [Fact]
    public void Set_Reply_On_0060_Reads_Value()
    {
        // Reply to the DP1 command (0060 = 000F)
        var reply = "\x01" + "00AF12" + "\x02" + "000060000088000F" + "\x03" + "\x00";
        NecInputFeedback.TryGetInput(Bytes(reply), out var opCode, out var value).Should().BeTrue();
        (opCode, value).Should().Be(Target(Dp1Cmd));
    }

    [Fact]
    public void Other_Operation_Code_Is_Ignored()
    {
        // Volume (0062) reply in the same layout
        var reply = "\x01" + "00AD12" + "\x02" + "000062000064001E" + "\x03" + "\x00";
        NecInputFeedback.TryGetInput(Bytes(reply), out _, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(23)]
    public void Short_Reply_Is_Ignored(int length)
    {
        NecInputFeedback.TryGetInput(new byte[length], out _, out _).Should().BeFalse();
    }

    [Fact]
    public void Short_Command_Has_No_Target()
    {
        NecInputFeedback.TryGetCommandTarget("\x30\x45", out _, out _).Should().BeFalse();
    }

    private static (string opCode, string value) Target(string command)
    {
        NecInputFeedback.TryGetCommandTarget(command, out var opCode, out var value).Should().BeTrue();
        return (opCode, value);
    }
}
