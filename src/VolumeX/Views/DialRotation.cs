namespace VolumeX.Views;

/// <summary>
/// Turns a finger circling a dial into a position on its arc, so the handle goes where the finger goes.
/// </summary>
/// <remarks>
/// Positions are in degrees along the arc: 0 at its start, the sweep at its end, a little less or more in
/// the gap below. Touching the dial never moves the handle: it keeps its distance to the finger, and the two meet at
/// the first end of the arc they reach. Past an end the handle waits there for the finger to come back; going on
/// through the gap never throws it from one end to the other.
/// </remarks>
public sealed class DialRotation
{
    /// <summary>
    /// Closer to the centre than this, in device-independent pixels, the direction to the finger means nothing.
    /// </summary>
    private const double DeadRadius = 12;

    private readonly double _start;
    private readonly double _sweep;
    private readonly double _gap;

    /// <summary>
    /// The last known direction to the finger; null while it has been at the centre only.
    /// </summary>
    private double? _direction;

    private double _finger;
    private double _offset;

    /// <param name="start">
    /// Where the arc starts, in degrees clockwise from three o'clock.
    /// </param>
    /// <param name="sweep">
    /// Length of the arc in degrees.
    /// </param>
    public DialRotation(double start, double sweep)
    {
        _start = start;
        _sweep = sweep;
        _gap = (360 - sweep) / 2;
    }

    /// <summary>
    /// Takes hold of the dial at a point relative to its centre while the handle is at <paramref name="handle"/>.
    /// </summary>
    public void Grab(double x, double y, double handle)
    {
        _direction = DirectionOf(x, y);
        _finger = _direction is { } direction ? Wrap(direction + _gap) - _gap : handle;
        _offset = handle - _finger;
    }

    /// <summary>
    /// The handle after the finger moved to a point relative to the centre: from 0 to the end of the arc.
    /// </summary>
    public double Move(double x, double y)
    {
        if (DirectionOf(x, y) is { } direction)
        {
            // The shorter way round from where the finger was last.
            var turn = Wrap(direction - (_direction ?? direction) + 180) - 180;
            _finger = Math.Clamp(_finger + turn, -_gap, _sweep + _gap);
            _direction = direction;
        }

        // Pushed against an end, the handle lets the finger catch up.
        if (_finger + _offset > _sweep)
        {
            _offset = Math.Min(_offset, Math.Max(0, _sweep - _finger));
        }
        else if (_finger + _offset < 0)
        {
            _offset = Math.Max(_offset, Math.Min(0, -_finger));
        }

        return Math.Clamp(_finger + _offset, 0, _sweep);
    }

    private double? DirectionOf(double x, double y)
    {
        return x * x + y * y < DeadRadius * DeadRadius ? null : Math.Atan2(y, x) * 180 / Math.PI - _start;
    }

    /// <summary>
    /// The same angle from 0 to 360.
    /// </summary>
    private static double Wrap(double degrees)
    {
        return degrees - Math.Floor(degrees / 360) * 360;
    }
}
