using VolumeX.Views;

namespace VolumeX.Tests;

/// <summary>
/// A finger circling a dial whose arc runs 270° clockwise from the bottom left, as on the screen.
/// </summary>
public sealed class DialRotationTests
{
    private const double Sweep = 270;

    private DialRotation _rotation = null!;

    [SetUp]
    public void SetUp()
    {
        _rotation = new DialRotation(135, Sweep);
    }

    [Test]
    public void TheHandle_FollowsTheFingerAroundTheWholeArcAndBack()
    {
        Grab(0, handle: 0);

        for (var angle = 0; angle <= Sweep; angle += 10)
        {
            Assert.That(Move(angle), Is.EqualTo(angle).Within(1e-9));
        }

        for (var angle = (int)Sweep; angle >= 0; angle -= 10)
        {
            Assert.That(Move(angle), Is.EqualTo(angle).Within(1e-9));
        }
    }

    [Test]
    public void TouchingAwayFromTheHandle_DoesNotMoveIt()
    {
        Grab(200, handle: 50);

        Assert.That(Move(200), Is.EqualTo(50).Within(1e-9));
        Assert.That(Move(210), Is.EqualTo(60).Within(1e-9));
    }

    [Test]
    public void PastAnEnd_TheHandleWaitsForTheFinger()
    {
        Grab(250, handle: 250);

        Assert.That(Move(300), Is.EqualTo(Sweep));
        Assert.That(Move(280), Is.EqualTo(Sweep));
        Assert.That(Move(260), Is.EqualTo(260).Within(1e-9));
    }

    [TestCase(1)]
    [TestCase(-1)]
    public void CirclingThroughTheGap_NeverThrowsTheHandleToTheOtherEnd(int direction)
    {
        var end = direction > 0 ? Sweep : 0;
        Grab(end, handle: end);

        for (var turned = 0; turned <= 720; turned += 10)
        {
            Assert.That(Move(end + direction * turned), Is.EqualTo(end).Within(1e-9));
        }
    }

    [Test]
    public void AtAnEnd_TheHandleMeetsAFingerThatStartedAwayFromIt()
    {
        Grab(100, handle: 200);

        Assert.That(Move(190), Is.EqualTo(Sweep).Within(1e-9));
        Assert.That(Move(230), Is.EqualTo(Sweep).Within(1e-9));
        Assert.That(Move(220), Is.EqualTo(260).Within(1e-9));
        Assert.That(Move(270), Is.EqualTo(Sweep).Within(1e-9));
        Assert.That(Move(150), Is.EqualTo(150).Within(1e-9));
    }

    [Test]
    public void AcrossTheCentre_TheHandleKeepsUpWithTheFinger()
    {
        Grab(60, handle: 60);

        Assert.That(_rotation.Move(1, -1), Is.EqualTo(60).Within(1e-9));
        Assert.That(Move(200), Is.EqualTo(200).Within(1e-9));
    }

    [Test]
    public void GrabbedAtTheCentre_TheHandleStartsFromWhereItIs()
    {
        _rotation.Grab(0, 0, 100);

        Assert.That(Move(200), Is.EqualTo(100).Within(1e-9));
        Assert.That(Move(220), Is.EqualTo(120).Within(1e-9));
    }

    private void Grab(double angle, double handle)
    {
        var (x, y) = PointAt(angle);
        _rotation.Grab(x, y, handle);
    }

    private double Move(double angle)
    {
        var (x, y) = PointAt(angle);
        return _rotation.Move(x, y);
    }

    private static (double X, double Y) PointAt(double angle)
    {
        var radians = (135 + angle) * Math.PI / 180;
        return (60 * Math.Cos(radians), 60 * Math.Sin(radians));
    }
}
