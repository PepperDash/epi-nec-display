using System.Text;
using FluentAssertions;
using Xunit;

namespace PDT.NecDisplay.EPI.Tests;

public class PowerFeedbackTests
{
    // Builds a reply frame as the display sends it (monitor ID 1 = 'A'), without the CR delimiter.
    private static byte[] Reply(string message)
    {
        var body = $"\x01" + "00A" + "B" + (message.Length + 2).ToString("X2") + "\x02" + message + "\x03";
        var bcc = 0;
        for (var i = 1; i < body.Length; i++)
            bcc ^= body[i];
        return Encoding.Latin1.GetBytes(body + (char)bcc);
    }

    private static byte[] StatusReply(char mode) => Reply("0200D6000004000" + mode);
    private static byte[] ControlReply(char mode) => Reply("00C203D6000" + mode);

    [Theory]
    [InlineData('1', true)]
    [InlineData('2', false)]
    [InlineData('4', false)]
    public void Status_Reply_Reports_Power(char mode, bool expectedOn)
    {
        NecPowerFeedback.TryGetPowerIsOn(StatusReply(mode), out var isOn).Should().BeTrue();
        isOn.Should().Be(expectedOn);
    }

    [Fact]
    public void Status_Reply_Suspend_Is_Not_A_Power_State()
    {
        NecPowerFeedback.TryGetPowerIsOn(StatusReply('3'), out _).Should().BeFalse();
    }

    [Theory]
    [InlineData('1', true)]
    [InlineData('4', false)]
    public void Control_Reply_Reports_Power(char mode, bool expectedOn)
    {
        NecPowerFeedback.TryGetPowerIsOn(ControlReply(mode), out var isOn).Should().BeTrue();
        isOn.Should().Be(expectedOn);
    }

    [Fact]
    public void Input_Reply_Is_Not_A_Power_Reply()
    {
        var inputReply = Reply("00110600008800" + "11");
        NecPowerFeedback.TryGetPowerIsOn(inputReply, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(20)]
    public void Short_Reply_Is_Ignored(int length)
    {
        NecPowerFeedback.TryGetPowerIsOn(new byte[length], out _).Should().BeFalse();
    }

    [Theory]
    // Idle: every report applies
    [InlineData(true, false, false, true)]
    [InlineData(false, false, false, true)]
    // Warming up: on applies, standby/off is ignored
    [InlineData(true, true, false, true)]
    [InlineData(false, true, false, false)]
    // Cooling down: off applies, on is ignored
    [InlineData(false, false, true, true)]
    [InlineData(true, false, true, false)]
    public void Reports_During_Transitions(bool reportedOn, bool warming, bool cooling, bool expected)
    {
        NecPowerFeedback.ShouldApply(reportedOn, warming, cooling).Should().Be(expected);
    }

    [Fact]
    public void Power_On_Cycle_Does_Not_Flap()
    {
        var states = RunCycle(warming: true, StatusReply('2'), ControlReply('1'), StatusReply('2'), StatusReply('1'));
        states.Should().Equal(false, true, true, true);
    }

    [Fact]
    public void Power_Off_Cycle_Does_Not_Flap()
    {
        var states = RunCycle(warming: false, StatusReply('1'), ControlReply('4'), StatusReply('1'), StatusReply('4'));
        states.Should().Equal(true, false, false, false);
    }

    // Applies each reply in turn the way the driver does, with the transition active for all
    // but the last reply (the poll that runs when the warm-up or cool-down timer ends).
    private static List<bool> RunCycle(bool warming, params byte[][] replies)
    {
        var powerIsOn = !warming;
        var states = new List<bool>();
        for (var i = 0; i < replies.Length; i++)
        {
            var inTransition = i < replies.Length - 1;
            if (NecPowerFeedback.TryGetPowerIsOn(replies[i], out var reportedOn)
                && NecPowerFeedback.ShouldApply(reportedOn, warming && inTransition, !warming && inTransition))
                powerIsOn = reportedOn;
            states.Add(powerIsOn);
        }
        return states;
    }
}
